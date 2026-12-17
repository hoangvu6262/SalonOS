using SalonOS.Application.Common;
using SalonOS.Domain.PayrollCodes;

namespace SalonOS.Application.Abstractions.PayrollCodes;

public sealed record PayrollRateView(Guid Id, PayrollRateTerms Terms);
public sealed record PayrollCodeView(
    Guid Id, string Code, string Description, EmploymentType EmploymentType, bool IsActive, long Version,
    PayrollRateView LatestRate);

public interface IPayrollCodeStore
{
    Task<EmploymentType?> FindEmploymentTypeAsync(Guid organizationId, Guid id, CancellationToken ct);
    Task<IReadOnlyList<PayrollCodeView>> ListAsync(Guid organizationId, string search, CancellationToken ct);
    Task<OperationResult<IReadOnlyList<PayrollRateView>>> HistoryAsync(Guid organizationId, Guid id, CancellationToken ct);
    Task<OperationResult<PayrollCodeView>> CreateAsync(
        Guid organizationId, string code, string description, EmploymentType employmentType, PayrollRateTerms rate, CancellationToken ct);
    Task<OperationResult<PayrollCodeView>> UpdateDescriptionAsync(
        Guid organizationId, Guid id, long expectedVersion, string description, CancellationToken ct);
    Task<OperationResult<PayrollCodeView>> AppendAsync(
        Guid organizationId, Guid id, long expectedVersion, PayrollRateTerms rate, CancellationToken ct);
    Task<OperationResult<PayrollCodeView>> RetireAsync(Guid organizationId, Guid id, long expectedVersion, CancellationToken ct);
}
