using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using SalonOS.Application.Gmail;

namespace SalonOS.Infrastructure.Gmail;

public sealed class GoogleOAuthClient(IConfiguration config, GmailProtection protection, TimeProvider clock, HttpClient? transport = null)
    : IGoogleAuthorization
{
    private const string TokenUrl = "https://oauth2.googleapis.com/token";
    private const string RevokeUrl = "https://oauth2.googleapis.com/revoke";
    private const string ConsentUrl = "https://accounts.google.com/o/oauth2/v2/auth";
    private const string Scope = "https://www.googleapis.com/auth/gmail.readonly";
    private const string Gmail = "https://gmail.googleapis.com/gmail/v1/users/me/";
    private readonly HttpClient client = transport ?? SharedClient;
    private static readonly HttpClient SharedClient = new(new SocketsHttpHandler
    {
        AllowAutoRedirect = false, PooledConnectionLifetime = TimeSpan.FromMinutes(5)
    }) { Timeout = TimeSpan.FromSeconds(30), MaxResponseContentBufferSize = 8 * 1024 * 1024 };
    private string? ClientId => config["Gmail:ClientId"];
    private string? Secret => config["Gmail:ClientSecret"];
    private string? Redirect => config["Gmail:RedirectUri"];
    public bool Configured => !string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(Secret) &&
        Uri.TryCreate(Redirect, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.IsLoopback);

    public string Url(Challenge challenge) => QueryHelpers.AddQueryString(ConsentUrl, new Dictionary<string, string?>
    {
        ["client_id"] = ClientId, ["redirect_uri"] = Redirect, ["scope"] = Scope,
        ["response_type"] = "code", ["access_type"] = "offline", ["prompt"] = "consent select_account",
        ["state"] = protection.Write(challenge), ["code_challenge_method"] = "S256",
        ["code_challenge"] = WebEncoders.Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(challenge.Verifier)))
    });
    public Challenge? Read(string state) => protection.Read(state);

    private async Task<JsonElement> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        try
        {
            using var response = await client.SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.NotFound) throw new GoogleFailure(GoogleFailure.Missing);
            if (response.StatusCode == HttpStatusCode.Unauthorized) throw new GoogleFailure(GoogleFailure.Revoked);
            if (!response.IsSuccessStatusCode)
            {
                var reason = await response.Content.ReadAsStringAsync(ct);
                throw new GoogleFailure(reason.Contains("invalid_grant", StringComparison.Ordinal)
                    ? GoogleFailure.Revoked : GoogleFailure.Temporary, response.Headers.RetryAfter?.Delta);
            }
            return JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStreamAsync(ct));
        }
        catch (Exception e) when (e is HttpRequestException or JsonException || e is TaskCanceledException && !ct.IsCancellationRequested)
        { throw new GoogleFailure(GoogleFailure.Temporary); }
    }

    internal async Task<JsonElement> GetAsync(string path, string token, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, Gmail + path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await SendAsync(request, ct);
    }

    internal async Task<DateTimeOffset> WatchAsync(string token, string topic, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Gmail + "watch")
        {
            Content = System.Net.Http.Json.JsonContent.Create(new { topicName = topic, labelIds = new[] { "INBOX" }, labelFilterBehavior = "INCLUDE" })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var data = await SendAsync(request, ct);
        if (!long.TryParse(Required(data, "expiration"), out var expiration)) throw new GoogleFailure(GoogleFailure.Temporary);
        return DateTimeOffset.FromUnixTimeMilliseconds(expiration);
    }

    private async Task<JsonElement> TokensAsync(Dictionary<string, string> fields, CancellationToken ct)
    {
        if (!Configured) throw new GoogleFailure(GoogleFailure.Temporary);
        fields["client_id"] = ClientId!;
        fields["client_secret"] = Secret!;
        using var request = new HttpRequestMessage(HttpMethod.Post, TokenUrl) { Content = new FormUrlEncodedContent(fields) };
        return await SendAsync(request, ct);
    }

    private static string Required(JsonElement data, string field) =>
        data.TryGetProperty(field, out var value) && value.GetString() is { Length: > 0 } text
            ? text : throw new GoogleFailure(GoogleFailure.Temporary);

    public async Task<Grant> ExchangeAsync(string code, string verifier, CancellationToken ct)
    {
        var data = await TokensAsync(new() { ["code"] = code, ["code_verifier"] = verifier,
            ["redirect_uri"] = Redirect!, ["grant_type"] = "authorization_code" }, ct);
        var profile = await GetAsync("profile", Required(data, "access_token"), ct);
        return new(Required(profile, "emailAddress"), Required(data, "refresh_token"),
            data.TryGetProperty("refresh_token_expires_in", out var expiry) ? clock.GetUtcNow().AddSeconds(expiry.GetInt64()) : null);
    }

    public async Task<string> RefreshAsync(string token, CancellationToken ct) =>
        Required(await TokensAsync(new() { ["grant_type"] = "refresh_token", ["refresh_token"] = token }, ct), "access_token");

    public async Task<bool> RevokeAsync(string token, CancellationToken ct)
    {
        try
        {
            using var body = new FormUrlEncodedContent(new Dictionary<string, string> { ["token"] = token });
            using var response = await client.PostAsync(RevokeUrl, body, ct);
            return response.IsSuccessStatusCode;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { return false; }
    }
}
