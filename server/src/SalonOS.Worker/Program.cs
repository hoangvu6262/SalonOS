using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SalonOS.Infrastructure;
using SalonOS.Worker;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddGmailProtection(builder.Configuration);
builder.Services.AddInfrastructure(builder.Configuration.GetConnectionString("SalonOS")
    ?? throw new InvalidOperationException("Missing SalonOS database configuration."));
builder.Services.AddHostedService<GmailWorker>();
using var host = builder.Build();
await host.RunAsync();
