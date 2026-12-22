using System.Globalization;
using System.Text.Json;
using Google.Apis.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalonOS.Application.Gmail.ReceivePush;

namespace SalonOS.Api.Controllers.V1;

[ApiController]
[AllowAnonymous]
[Route(Path)]
public sealed class GmailPushController(ReceivePushHandler handler, IConfiguration config) : ControllerBase
{
    public const string Path = "api/v1/gmail/push";

    [HttpPost]
    [RequestSizeLimit(16384)]
    public async Task<IActionResult> Receive(JsonElement envelope, CancellationToken ct)
    {
        var audience = config["Gmail:PushAudience"];
        var account = config["Gmail:PushServiceAccount"];
        var subscription = config["Gmail:PushSubscription"];
        if (string.IsNullOrWhiteSpace(audience) || string.IsNullOrWhiteSpace(account) ||
            string.IsNullOrWhiteSpace(subscription)) return StatusCode(StatusCodes.Status503ServiceUnavailable);
        var authorization = Request.Headers.Authorization.ToString();
        const string prefix = "Bearer ";
        if (!authorization.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return Unauthorized();
        GoogleJsonWebSignature.Payload claims;
        try
        {
            claims = await GoogleJsonWebSignature.ValidateAsync(authorization[prefix.Length..],
                new GoogleJsonWebSignature.ValidationSettings { Audience = [audience] });
        }
        catch (InvalidJwtException) { return Unauthorized(); }
        if (!claims.EmailVerified || claims.Email != account) return Unauthorized();

        if (envelope.ValueKind != JsonValueKind.Object || !envelope.TryGetProperty("subscription", out var source) || source.ValueKind != JsonValueKind.String ||
            source.GetString() != subscription || !envelope.TryGetProperty("message", out var message) ||
            message.ValueKind != JsonValueKind.Object || !message.TryGetProperty("data", out var data) ||
            data.ValueKind != JsonValueKind.String) return BadRequest();
        string? email;
        ulong cursor;
        try
        {
            using var payload = JsonDocument.Parse(Convert.FromBase64String(data.GetString()!));
            email = payload.RootElement.GetProperty("emailAddress").GetString();
            var history = payload.RootElement.GetProperty("historyId");
            var historyText = history.ValueKind == JsonValueKind.String ? history.GetString() : history.GetRawText();
            if (string.IsNullOrWhiteSpace(email) || email.Length > 320 ||
                !ulong.TryParse(historyText, NumberStyles.None, CultureInfo.InvariantCulture, out cursor) ||
                cursor == 0) return BadRequest();
        }
        catch (Exception ex) when (ex is FormatException or JsonException or KeyNotFoundException or InvalidOperationException)
        {
            return BadRequest();
        }
        await handler.HandleAsync(email, cursor, ct);
        return NoContent();
    }
}
