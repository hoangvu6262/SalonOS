using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using SalonOS.Application.Authentication.EndSession;
using SalonOS.Application.Authentication.RestoreSession;
using SalonOS.Application.Authentication.SignIn;
using SalonOS.Api.Errors;

namespace SalonOS.Api.Authentication;

internal static class SessionExtensions
{
    private const int LoginAttemptsPerMinute = 30;

    internal static void AddSalonSessions(this IServiceCollection services)
    {
        services.AddScoped<SignInHandler>();
        services.AddScoped<RestoreSessionHandler>();
        services.AddScoped<EndSessionHandler>();
        services.AddAuthentication(SessionAuthentication.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, SessionAuthentication>(SessionAuthentication.SchemeName, null);
        services.AddAuthorization(options => options.FallbackPolicy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser().Build());
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = (context, cancellationToken) => new ValueTask(ApiErrorWriter.WriteAsync(
                context.HttpContext,
                StatusCodes.Status429TooManyRequests,
                "rate_limit.exceeded",
                "Too many requests.",
                null,
                cancellationToken));
            options.AddPolicy(SessionAuthentication.LoginPolicy, context =>
                RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "local",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = LoginAttemptsPerMinute,
                        Window = TimeSpan.FromMinutes(1)
                    }));
        });
    }

    internal static void UseSalonSessions(this WebApplication app)
    {
        app.UseRouting();
        app.UseRateLimiter();
        app.Use(async (context, next) =>
        {
            var request = context.Request;
            // A cross-origin form cannot set this header. Keep the API same-origin without permissive CORS.
            if (!HttpMethods.IsGet(request.Method) && !HttpMethods.IsHead(request.Method) &&
                !HttpMethods.IsOptions(request.Method) &&
                request.Headers[SessionAuthentication.RequestHeader] != SessionAuthentication.RequestMarker &&
                !string.Equals(request.Path.Value, "/" + Controllers.V1.GmailPushController.Path, StringComparison.OrdinalIgnoreCase))
            {
                await ApiErrorWriter.WriteAsync(context, StatusCodes.Status403Forbidden,
                    "request.marker_required", "The request marker is required.", null,
                    context.RequestAborted);
                return;
            }

            if (request.Path.StartsWithSegments(SalonOS.Api.Notifications.NotificationHub.Path) &&
                request.Headers.TryGetValue("Origin", out var origin) &&
                (!Uri.TryCreate(origin.ToString(), UriKind.Absolute, out var originUri) ||
                 !string.Equals(originUri.Authority, request.Host.Value, StringComparison.OrdinalIgnoreCase)))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }

            await next();
        });
        app.UseAuthentication();
        app.UseAuthorization();
    }
}
