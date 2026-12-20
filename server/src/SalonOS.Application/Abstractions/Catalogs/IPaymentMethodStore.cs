using SalonOS.Application.Common;
using SalonOS.Domain.Catalogs;

namespace SalonOS.Application.Abstractions.Catalogs;

public sealed record PaymentMethodView(
    Guid Id, string Name, string Note, decimal Percentage, bool IsActive, long Version);

public interface IPaymentMethodStore
{
    Task<IReadOnlyList<PaymentMethodView>> ListAsync(Guid organizationId, string search, bool includeInactive, CancellationToken ct);
    Task<OperationResult<PaymentMethodView>> GetAsync(Guid organizationId, Guid id, CancellationToken ct);
    Task<OperationResult<PaymentMethodView>> CreateAsync(Guid organizationId, PaymentMethodTerms terms, CancellationToken ct);
    Task<OperationResult<PaymentMethodView>> UpdateAsync(
        Guid organizationId, Guid id, long expectedVersion, PaymentMethodTerms terms, CancellationToken ct);
    Task<OperationResult<PaymentMethodView>> SetActiveAsync(
        Guid organizationId, Guid id, long expectedVersion, bool active, CancellationToken ct);
}
