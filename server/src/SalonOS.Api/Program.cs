using SalonOS.Api.Authentication;
using SalonOS.Api.Configuration;
using SalonOS.Application.SystemHealth.GetReadiness;
using SalonOS.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString(ApiConstants.DatabaseConnectionName)
    ?? throw new InvalidOperationException(ApiConstants.DatabaseConnectionRequired);

builder.Services.AddProblemDetails();
builder.Services.AddControllers();
builder.Services.AddSalonSessions();
builder.Services.AddScoped<GetReadinessHandler>();
builder.Services.AddInfrastructure(connectionString);

var app = builder.Build();
app.UseExceptionHandler();
app.UseSalonSessions();
app.MapControllers();
app.Run();

public partial class Program;
