using System.Text.Json.Serialization;
using SalonOS.Application.Abstractions.PayrollCodes;
using SalonOS.Application.Common;
using SalonOS.Application.PayrollCodes;
using SalonOS.Domain.PayrollCodes;

namespace SalonOS.Api.Contracts.PayrollCodes;

internal static class PayrollJson
{
    public const JsonNumberHandling Decimal = JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString;
}

public sealed record PayrollRateInput(
    DateOnly EffectiveFrom,
    string? Currency,
    [property: JsonNumberHandling(PayrollJson.Decimal)] decimal? MonthlyAmount,
    [property: JsonNumberHandling(PayrollJson.Decimal)] decimal? HourlyAmount,
    [property: JsonNumberHandling(PayrollJson.Decimal)] decimal? OvertimeAmountPerHour,
    string? CommissionMode,
    [property: JsonNumberHandling(PayrollJson.Decimal)] decimal? CommissionValue)
{
    internal OperationResult<PayrollRateTerms> Parse()
    {
        var commission = PayrollCodeValues.ParseCommissionMode(CommissionMode);
        if (commission is null)
            return OperationResult<PayrollRateTerms>.Failure(
                PayrollCodeErrors.Field("commissionMode", PayrollCodeErrors.InvalidCommissionMode));
        return OperationResult<PayrollRateTerms>.Success(new(
            EffectiveFrom, Currency?.Trim().ToUpperInvariant() ?? string.Empty, MonthlyAmount, HourlyAmount,
            OvertimeAmountPerHour, commission.Value, CommissionValue));
    }
}

public sealed record CreatePayrollCodeRequest(
    string? Code, string? Description, string? EmploymentType, PayrollRateInput? Rate);
public sealed record UpdatePayrollCodeRequest(string? Description, long ExpectedVersion);
public sealed record AddPayrollRateRequest(PayrollRateInput? Rate, long ExpectedVersion);
public sealed record RetirePayrollCodeRequest(long ExpectedVersion);

public sealed record PayrollRateResponse(
    Guid Id,
    DateOnly EffectiveFrom,
    string Currency,
    [property: JsonNumberHandling(PayrollJson.Decimal)] decimal? MonthlyAmount,
    [property: JsonNumberHandling(PayrollJson.Decimal)] decimal? HourlyAmount,
    [property: JsonNumberHandling(PayrollJson.Decimal)] decimal? OvertimeAmountPerHour,
    string CommissionMode,
    [property: JsonNumberHandling(PayrollJson.Decimal)] decimal? CommissionValue)
{
    internal static PayrollRateResponse From(PayrollRateView value) => new(
        value.Id, value.Terms.EffectiveFrom, value.Terms.Currency, value.Terms.MonthlyAmount, value.Terms.HourlyAmount,
        value.Terms.OvertimeAmountPerHour, PayrollCodeValues.Format(value.Terms.CommissionMode), value.Terms.CommissionValue);
}

public sealed record PayrollCodeResponse(
    Guid Id, string Code, string Description, string EmploymentType, bool IsActive, long Version, PayrollRateResponse LatestRate)
{
    internal static PayrollCodeResponse From(PayrollCodeView value) => new(
        value.Id, value.Code, value.Description, PayrollCodeValues.Format(value.EmploymentType),
        value.IsActive, value.Version, PayrollRateResponse.From(value.LatestRate));
}
