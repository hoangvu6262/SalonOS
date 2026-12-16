using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SalonOS.Application.Abstractions.Authentication;
using SalonOS.Infrastructure.Authentication;
using SalonOS.Infrastructure.Persistence.Authentication;
using SalonOS.Application.Abstractions.Health;
using SalonOS.Application.Organizations.ProvisionOrganization;
using SalonOS.Infrastructure.Persistence;
using SalonOS.Infrastructure.Persistence.Organizations;
using SalonOS.Application.Abstractions.Authorization;
using SalonOS.Application.Authorization;
using SalonOS.Infrastructure.Persistence.Authorization;
using SalonOS.Application.Abstractions.Roles;
using SalonOS.Infrastructure.Persistence.Roles;
using SalonOS.Application.Abstractions.RoleAssignments;
using SalonOS.Infrastructure.Persistence.RoleAssignments;

namespace SalonOS.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<SalonOSDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IDatabaseReadiness, DatabaseReadiness>();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPasswordService, PasswordService>();
        services.AddScoped<ICredentialStore, CredentialStore>();
        services.AddScoped<ISessionStore, SessionStore>();
        services.AddScoped<IOrganizationProvisioningStore, OrganizationProvisioningStore>();
        services.AddScoped<IAccessSnapshotReader, AccessSnapshotReader>();
        services.AddScoped<IAccessEvaluator, AccessEvaluator>();
        services.AddScoped<AuthorizationMutationGuard>();
        services.AddScoped<IRoleQueryStore, RoleQueryStore>();
        services.AddScoped<IRoleMutationStore, RoleMutationStore>();
        services.AddScoped<IRoleAssignmentStore, RoleAssignmentStore>();
        return services;
    }
}
