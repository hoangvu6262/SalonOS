using SalonOS.Application.Abstractions.Employees;
using SalonOS.Application.Common;

namespace SalonOS.Application.Employees.Invitations;

public sealed class ResendInvitationHandler(EmployeeAccess access, IEmployeeInvitationStore store,
    TimeProvider clock)
{
    private static readonly TimeSpan InvitationLifetime = TimeSpan.FromHours(72);

    public async Task<OperationResult<string>> HandleAsync(Guid accountId, Guid organizationId,
        Guid employeeId, CancellationToken ct)
    {
        var authorized = await access.EditAsync(accountId, organizationId, ct);
        if (!authorized.IsSuccess) return OperationResult<string>.Failure(authorized.Error!);
        var token = EmployeeInvitationToken.Generate();
        var now = clock.GetUtcNow();
        var result = await store.ResendAsync(organizationId, employeeId, EmployeeInvitationToken.Digest(token),
            now, now.Add(InvitationLifetime), ct);
        return result.Map(_ => token);
    }
}
