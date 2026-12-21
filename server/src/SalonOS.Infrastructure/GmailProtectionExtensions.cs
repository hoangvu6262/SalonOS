using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace SalonOS.Infrastructure;

public static class GmailProtectionExtensions
{
    public static void AddGmailProtection(this IServiceCollection services, IConfiguration config)
    {
        var keys = services.AddDataProtection().SetApplicationName("SalonOS.Gmail");
        if (config["Gmail:KeyDirectory"] is { Length: > 0 } path)
            keys.PersistKeysToFileSystem(new DirectoryInfo(path));
    }
}
