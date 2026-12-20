using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SalonOS.Api.Authentication;
using SalonOS.Api.Contracts.Authentication;
using SalonOS.Api.Contracts.Common;
using SalonOS.Application.Authentication.EndSession;
using SalonOS.Application.Authentication.RestoreSession;
using SalonOS.Application.Authentication.SignIn;

namespace SalonOS.Api.Controllers;

[ApiController]
[Route("api/auth")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuthenticationController(SignInHandler signIn, EndSessionHandler endSession,
    IWebHostEnvironment environment) : ControllerBase
{
    private const int MaxLoginBytes = 8192;

    private CookieOptions CookieOptions => new()
    {
        HttpOnly = true,
        Secure = !environment.IsDevelopment() || Request.IsHttps,
        SameSite = SameSiteMode.Strict,
        Path = "/"
    };

    [AllowAnonymous]
    [EnableRateLimiting(SessionAuthentication.LoginPolicy)]
    [RequestSizeLimit(MaxLoginBytes)]
    [HttpPost("login")]
    public async Task<ActionResult<ApiResponseDto<SessionSnapshot>>> Login(
        SignInRequestDto request, CancellationToken cancellationToken)
    {
        var result = await signIn.HandleAsync(request.Email, request.Password,
            Request.Cookies[SessionAuthentication.CookieName], cancellationToken);
        if (result is null)
            return Unauthorized(ApiErrorResponseDto.From("authentication.invalid_credentials",
                "The email or password is invalid.", HttpContext.TraceIdentifier));

        var options = CookieOptions;
        options.Expires = result.Session.ExpiresAt;
        Response.Cookies.Append(SessionAuthentication.CookieName, result.Token, options);
        return Ok(ApiResponseDto<SessionSnapshot>.From(result.Session));
    }

    [Authorize]
    [HttpGet("session")]
    public ActionResult<ApiResponseDto<SessionSnapshot>> Session() =>
        Ok(ApiResponseDto<SessionSnapshot>.From(
            HttpContext.Features.GetRequiredFeature<SessionSnapshot>()));

    [AllowAnonymous]
    [HttpPost("logout")]
    public async Task<ActionResult<ApiResponseDto<object?>>> Logout(CancellationToken cancellationToken)
    {
        await endSession.HandleAsync(Request.Cookies[SessionAuthentication.CookieName], cancellationToken);
        Response.Cookies.Delete(SessionAuthentication.CookieName, CookieOptions);
        return Ok(ApiResponseDto<object?>.From(null));
    }
}
