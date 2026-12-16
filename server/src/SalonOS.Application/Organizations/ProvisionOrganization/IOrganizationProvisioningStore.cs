using SalonOS.Domain.Organizations;

namespace SalonOS.Application.Organizations.ProvisionOrganization;

public interface IOrganizationProvisioningStore
{
    Task<ProvisionOrganizationResult> CreateAsync(
        OrganizationRegistration registration, CancellationToken cancellationToken);
}
