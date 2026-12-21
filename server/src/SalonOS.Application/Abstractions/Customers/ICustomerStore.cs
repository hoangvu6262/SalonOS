using SalonOS.Application.Common;
using SalonOS.Domain.Customers;

namespace SalonOS.Application.Abstractions.Customers;

public sealed record CustomerScope(Guid OrganizationId, Guid BranchId, bool Sources, bool Employees);
public sealed record EmployeeOption(Guid Id, string Code, string FullName);
public sealed record CustomerView(Guid Id, string Code, string FullName, string? Phone, string? Email,
    Guid? AcquisitionSourceId, IReadOnlyList<EmployeeOption> ResponsibleEmployees);
public sealed record NewCustomer(string FullName, CustomerContact Contact, Guid? AcquisitionSourceId,
    Guid[] ResponsibleEmployeeIds);
public sealed record CustomerMatch(string Outcome, IReadOnlyList<CustomerView> Matches);

public interface ICustomerStore
{
    Task<IReadOnlyList<CustomerView>> ListAsync(CustomerScope scope, string search, CancellationToken ct);
    Task<CustomerView?> GetAsync(CustomerScope scope, Guid id, CancellationToken ct);
    Task<CustomerMatch> MatchAsync(CustomerScope scope, CustomerContact contact, CancellationToken ct);
    Task<IReadOnlyList<EmployeeOption>> EmployeesAsync(CustomerScope scope, CancellationToken ct);
    Task<OperationResult<Guid>> CreateAsync(CustomerScope scope, NewCustomer input, CancellationToken ct);
}
