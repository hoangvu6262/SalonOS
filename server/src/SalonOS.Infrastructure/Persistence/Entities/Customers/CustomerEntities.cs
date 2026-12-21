namespace SalonOS.Infrastructure.Persistence.Entities.Customers;

public sealed class CustomerEntity
{
    public Guid OrganizationId { get; init; }
    public Guid BranchId { get; init; }
    public Guid Id { get; init; }
    public long Code { get; init; }
    public required string FullName { get; init; }
    public string? Phone { get; init; }
    public string? Email { get; init; }
    public string? NormalizedPhone { get; init; }
    public string? NormalizedEmail { get; init; }
    public Guid? AcquisitionSourceId { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
    public List<CustomerEmployeeEntity> Assignments { get; init; } = [];
}

public sealed record CustomerEmployeeEntity(Guid OrganizationId, Guid BranchId, Guid CustomerId, Guid EmployeeId);
