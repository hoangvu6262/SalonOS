using SalonOS.Application.Abstractions.Employees;
using SalonOS.Application.Common;

namespace SalonOS.Application.Employees.ListEmployees;

public sealed class ListEmployeesHandler(EmployeeAccess access, IEmployeeStore store)
{
    public async Task<OperationResult<IReadOnlyList<EmployeeDirectoryItem>>> HandleAsync(Guid accountId,
        Guid organizationId, Guid? branchId, DateOnly effectiveOn, string? search, bool? active, CancellationToken ct)
    {
        var authorized = await access.DirectoryAsync(accountId, organizationId, branchId, ct);
        if (!authorized.IsSuccess)
            return OperationResult<IReadOnlyList<EmployeeDirectoryItem>>.Failure(authorized.Error!);
        return OperationResult<IReadOnlyList<EmployeeDirectoryItem>>.Success(
            await store.ListAsync(organizationId, branchId, effectiveOn, search?.Trim() ?? string.Empty, active, ct));
    }
}
