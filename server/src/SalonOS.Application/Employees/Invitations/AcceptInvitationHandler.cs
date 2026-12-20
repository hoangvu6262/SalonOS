using SalonOS.Application.Abstractions.Authentication;
using SalonOS.Application.Abstractions.Employees;
using SalonOS.Application.Common;
using SalonOS.Domain.Authentication;

namespace SalonOS.Application.Employees.Invitations;

public sealed class AcceptInvitationHandler(IEmployeeInvitationStore store, IPasswordService passwords,
    TimeProvider clock)
{
    public Task<OperationResult<bool>> HandleAsync(string token, string password, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token))
            return Task.FromResult(OperationResult<bool>.Failure(EmployeeInvitationErrors.Invalid));
        if (!PasswordPolicy.IsValid(password))
            return Task.FromResult(OperationResult<bool>.Failure(EmployeeInvitationErrors.PasswordInvalid));
        return store.AcceptAsync(EmployeeInvitationToken.Digest(token), passwords.Hash(password),
            clock.GetUtcNow(), ct);
    }
}
