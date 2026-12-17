using SalonOS.Application.Abstractions.PayrollCodes;
using SalonOS.Application.Common;
using SalonOS.Domain.PayrollCodes;

namespace SalonOS.Application.PayrollCodes.AddPayrollRateRevision;

public sealed class AddPayrollRateRevisionHandler(PayrollCodeAccess access, IPayrollCodeStore store)
{
    public async Task<OperationResult<PayrollCodeView>> HandleAsync(
        Guid accountId,
        Guid organizationId,
        Guid id,
        long expectedVersion,
        PayrollRateTerms rate,
        CancellationToken ct)
    {
        var authorized = await access.EvaluateAsync(accountId, organizationId, ct);
        if (!authorized.IsSuccess)
            return OperationResult<PayrollCodeView>.Failure(authorized.Error!);

        if (expectedVersion <= 0)
            return OperationResult<PayrollCodeView>.Failure(PayrollCodeErrors.Field("expectedVersion", PayrollCodeErrors.InvalidExpectedVersion));
        var employmentType = await store.FindEmploymentTypeAsync(organizationId, id, ct);
        if (employmentType is null)
            return OperationResult<PayrollCodeView>.Failure(PayrollCodeErrors.NotFound);
        var errors = rate.Validate(employmentType.Value);
        if (errors.Count != 0)
            return OperationResult<PayrollCodeView>.Failure(PayrollCodeErrors.Validation(errors));

        return await store.AppendAsync(organizationId, id, expectedVersion, rate, ct);
    }
}
