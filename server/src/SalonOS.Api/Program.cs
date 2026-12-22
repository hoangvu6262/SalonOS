using SalonOS.Api.Authentication;
using SalonOS.Api;
using SalonOS.Api.Configuration;
using SalonOS.Api.Contracts.Common;
using SalonOS.Api.Errors;
using SalonOS.Infrastructure;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString(ApiConstants.DatabaseConnectionName)
    ?? throw new InvalidOperationException(ApiConstants.DatabaseConnectionRequired);

builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddControllers();
builder.Services.AddSignalR();
builder.Services.AddHostedService<SalonOS.Api.Notifications.NotificationRelay>();
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var fieldErrors = context.ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .ToDictionary(
                entry => entry.Key,
                entry => entry.Value!.Errors.Select(error =>
                    string.IsNullOrWhiteSpace(error.ErrorMessage) ? "The value is invalid." : error.ErrorMessage)
                    .ToArray(),
                StringComparer.Ordinal);
        return new BadRequestObjectResult(ApiErrorResponseDto.From(
            "validation.invalid_request",
            "The request is invalid.",
            context.HttpContext.TraceIdentifier,
            fieldErrors));
    };
});
builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);
builder.Services.AddGmailProtection(builder.Configuration);
builder.Services.AddSalonSessions();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString);

var app = builder.Build();
app.UseExceptionHandler();
app.UseSalonSessions();
app.MapControllers();
app.MapHub<SalonOS.Api.Notifications.NotificationHub>(SalonOS.Api.Notifications.NotificationHub.Path,
    options => options.CloseOnAuthenticationExpiration = true);
app.Run();

public partial class Program;
