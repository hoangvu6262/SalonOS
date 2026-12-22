using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using SalonOS.Application.Authentication.RestoreSession;
using SalonOS.Api.Errors;

namespace SalonOS.Api.Authentication;

internal sealed class SessionAuthentication(IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger, UrlEncoder encoder, RestoreSessionHandler restore)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    internal const string SchemeName = "SalonSession";
    internal const string CookieName = "salonos.session";
    internal const string RequestHeader = "X-SalonOS-Request";
    internal const string RequestMarker = "1";
    internal const string LoginPolicy = "login";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (Context.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() is not null ||
            Request.Cookies[CookieName] is not { } token)
            return AuthenticateResult.NoResult();

        var session = await restore.HandleAsync(token, Context.RequestAborted);
        if (session is null)
            return AuthenticateResult.Fail("Session is no longer valid.");

        Context.Features.Set(session);
        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, session.AccountId.ToString())], Scheme.Name);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), new AuthenticationProperties { ExpiresUtc = session.ExpiresAt }, Scheme.Name));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties) =>
        ApiErrorWriter.WriteAsync(Context, StatusCodes.Status401Unauthorized,
            "authentication.required", "Authentication is required.", null, Context.RequestAborted);

    protected override Task HandleForbiddenAsync(AuthenticationProperties properties) =>
        ApiErrorWriter.WriteAsync(Context, StatusCodes.Status403Forbidden,
            "authorization.forbidden", "The operation is not permitted.", null, Context.RequestAborted);
}
