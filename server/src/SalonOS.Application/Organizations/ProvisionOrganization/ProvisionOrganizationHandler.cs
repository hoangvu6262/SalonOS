using SalonOS.Domain.Organizations;

namespace SalonOS.Application.Organizations.ProvisionOrganization;

public sealed record ProvisionOrganizationCommand(
    Guid OrganizationId, string Name, string BranchName, string TimeZone, string AdministratorEmail);

public sealed record ProvisionOrganizationResult(
    Guid OrganizationId, Guid BranchId, Guid AccountId, Guid MemberId);

public sealed class OrganizationAlreadyExistsException(Guid organizationId)
    : InvalidOperationException($"Organization {organizationId} already exists.");

public sealed class ProvisionOrganizationHandler(IOrganizationProvisioningStore store)
{
    public Task<ProvisionOrganizationResult> HandleAsync(
        ProvisionOrganizationCommand command, CancellationToken cancellationToken)
    {
        var registration = new OrganizationRegistration(command.OrganizationId, command.Name,
            command.BranchName, command.TimeZone, command.AdministratorEmail);

        return store.CreateAsync(registration, cancellationToken);
    }
}
