using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SalonOS.Application.Abstractions.Health;
using SalonOS.Application.Organizations.ProvisionOrganization;
using SalonOS.Infrastructure.Persistence;
using SalonOS.Infrastructure.Persistence.Organizations;

namespace SalonOS.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<SalonOSDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IDatabaseReadiness, DatabaseReadiness>();
        services.AddScoped<IOrganizationProvisioningStore, OrganizationProvisioningStore>();
        return services;
    }
}
