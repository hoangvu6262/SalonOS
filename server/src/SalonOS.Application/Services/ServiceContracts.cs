using SalonOS.Application.Common;

namespace SalonOS.Application.Services;

public sealed record ServiceEdit(string Code, string Name, int? DefaultMinutes, bool IsActive, long ExpectedVersion = 0);
public sealed record OfferingEdit(bool Enabled, int? DurationMinutes, int? BufferMinutes,
    Guid[]? EmployeeIds, long ExpectedVersion);
public sealed record BufferEdit(int? BufferMinutes, long ExpectedVersion);
public sealed record ServiceRow(Guid Id, string Code, string Name, int? DefaultMinutes, bool IsActive,
    long Version, OfferingEdit? Offering);
public sealed record ServiceList(ServiceRow[] Items, int OrganizationBuffer, int? BranchBuffer, long BufferVersion);
public interface IServiceStore
{
    Task<ServiceList> ReadAsync(Guid org, Guid? branch, bool includeEmployees, CancellationToken ct);
    Task<OperationResult<ServiceRow>> SaveAsync(Guid org, Guid? id, ServiceEdit edit, CancellationToken ct);
    Task<OperationResult<long>> OfferAsync(Guid org, Guid branch, Guid id, OfferingEdit edit, CancellationToken ct);
    Task<OperationResult<long>> BufferAsync(Guid org, Guid? branch, BufferEdit edit, CancellationToken ct);
}

public static class ServiceErrors
{
    public static readonly ApplicationError Stale = new("services.stale_version", "Reload the service configuration.", ErrorKind.Conflict);
    public static ApplicationError Invalid(string field) => new("services.invalid", "Check the service configuration.",
        ErrorKind.Validation, new Dictionary<string, string[]> { [field] = ["services.invalid"] });
}
