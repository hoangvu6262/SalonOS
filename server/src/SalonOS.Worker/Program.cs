using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SalonOS.Infrastructure;

namespace SalonOS.Worker;

internal static class EntryPoint
{
    public static async Task Main(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);
        builder.Services.AddGmailProtection(builder.Configuration);
        builder.Services.AddInfrastructure(builder.Configuration.GetConnectionString("SalonOS")
            ?? throw new InvalidOperationException("Missing SalonOS database configuration."));
        builder.Services.AddHostedService<GmailWorker>();
        builder.Services.AddSingleton<GmailDelivery>();
        builder.Services.AddHostedService<GmailSubscriber>();
        using var host = builder.Build();
        await host.RunAsync();
    }
}
