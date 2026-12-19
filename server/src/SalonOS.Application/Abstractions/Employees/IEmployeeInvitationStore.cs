using SalonOS.Application.Common;

namespace SalonOS.Application.Abstractions.Employees;

public sealed record InvitationContext(string MaskedEmail, string EmployeeName,
    string OrganizationName, DateTimeOffset ExpiresAt);

public interface IEmployeeInvitationStore
{
    Task<OperationResult<InvitationContext>> ReadAsync(string tokenHash, DateTimeOffset now, CancellationToken ct);
    Task<OperationResult<bool>> AcceptAsync(string tokenHash, string passwordHash,
        DateTimeOffset now, CancellationToken ct);
    Task<OperationResult<bool>> ResendAsync(Guid organizationId, Guid employeeId, string tokenHash,
        DateTimeOffset createdAt, DateTimeOffset expiresAt, CancellationToken ct);
}
