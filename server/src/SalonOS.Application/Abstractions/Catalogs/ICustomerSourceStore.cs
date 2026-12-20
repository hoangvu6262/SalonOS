using SalonOS.Application.Common;
using SalonOS.Domain.Catalogs;

namespace SalonOS.Application.Abstractions.Catalogs;

public sealed record CustomerSourceView(
    Guid Id, string Name, string Note, decimal Percentage, decimal FixedFee, string? Currency, bool IsActive, long Version);

public interface ICustomerSourceStore
{
    Task<IReadOnlyList<CustomerSourceView>> ListAsync(Guid organizationId, string search, bool includeInactive, CancellationToken ct);
    Task<OperationResult<CustomerSourceView>> GetAsync(Guid organizationId, Guid id, CancellationToken ct);
    Task<OperationResult<CustomerSourceView>> CreateAsync(Guid organizationId, CustomerSourceTerms terms, CancellationToken ct);
    Task<OperationResult<CustomerSourceView>> UpdateAsync(
        Guid organizationId, Guid id, long expectedVersion, CustomerSourceTerms terms, CancellationToken ct);
    Task<OperationResult<CustomerSourceView>> SetActiveAsync(
        Guid organizationId, Guid id, long expectedVersion, bool active, CancellationToken ct);
}
