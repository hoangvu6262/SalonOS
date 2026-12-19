using SalonOS.Application.Abstractions.Employees;
using SalonOS.Application.Common;

namespace SalonOS.Application.Employees.Invitations;

public sealed class ReadInvitationHandler(IEmployeeInvitationStore store, TimeProvider clock)
{
    public Task<OperationResult<InvitationContext>> HandleAsync(string token, CancellationToken ct) =>
        string.IsNullOrWhiteSpace(token)
            ? Task.FromResult(OperationResult<InvitationContext>.Failure(EmployeeInvitationErrors.Invalid))
            : store.ReadAsync(EmployeeInvitationToken.Digest(token), clock.GetUtcNow(), ct);
}
