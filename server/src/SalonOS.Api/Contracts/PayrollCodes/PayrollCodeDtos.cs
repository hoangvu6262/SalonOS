using System.Text.Json.Serialization;
using SalonOS.Application.Abstractions.PayrollCodes;
using SalonOS.Application.Common;
using SalonOS.Application.PayrollCodes;
using SalonOS.Application.PayrollCodes.CreatePayrollCode;
using SalonOS.Domain.PayrollCodes;

namespace SalonOS.Api.Contracts.PayrollCodes;

internal static class PayrollJson
{
    public const JsonNumberHandling Decimal = JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString;
}

public sealed record PayrollRateInputDto(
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

public sealed record CreatePayrollCodeRequestDto(
    string? Code, string? Description, string? EmploymentType, PayrollRateInputDto? Rate)
{
    internal OperationResult<CreatePayrollCodeCommand> Parse()
    {
        var employmentType = PayrollCodeValues.ParseEmploymentType(EmploymentType);
        if (employmentType is null)
            return OperationResult<CreatePayrollCodeCommand>.Failure(
                PayrollCodeErrors.Field("employmentType", PayrollCodeErrors.InvalidEmploymentType));

        var rate = Rate?.Parse() ?? OperationResult<PayrollRateTerms>.Failure(
            PayrollCodeErrors.Field("rate", PayrollCodeErrors.RateRequired));
        return rate.IsSuccess
            ? OperationResult<CreatePayrollCodeCommand>.Success(new(
                Code ?? string.Empty,
                Description ?? string.Empty,
                employmentType.Value,
                rate.Value!))
            : OperationResult<CreatePayrollCodeCommand>.Failure(rate.Error!);
    }
}
public sealed record UpdatePayrollCodeRequestDto(string? Description, long ExpectedVersion);
public sealed record AddPayrollRateRequestDto(PayrollRateInputDto? Rate, long ExpectedVersion);
public sealed record RetirePayrollCodeRequestDto(long ExpectedVersion);

public sealed record PayrollRateResponseDto(
    Guid Id,
    DateOnly EffectiveFrom,
    string Currency,
    [property: JsonNumberHandling(PayrollJson.Decimal)] decimal? MonthlyAmount,
    [property: JsonNumberHandling(PayrollJson.Decimal)] decimal? HourlyAmount,
    [property: JsonNumberHandling(PayrollJson.Decimal)] decimal? OvertimeAmountPerHour,
    string CommissionMode,
    [property: JsonNumberHandling(PayrollJson.Decimal)] decimal? CommissionValue)
{
    internal static PayrollRateResponseDto From(PayrollRateView value) => new(
        value.Id, value.Terms.EffectiveFrom, value.Terms.Currency, value.Terms.MonthlyAmount, value.Terms.HourlyAmount,
        value.Terms.OvertimeAmountPerHour, PayrollCodeValues.Format(value.Terms.CommissionMode), value.Terms.CommissionValue);
}

public sealed record PayrollCodeResponseDto(
    Guid Id, string Code, string Description, string EmploymentType, bool IsActive, long Version, PayrollRateResponseDto LatestRate)
{
    internal static PayrollCodeResponseDto From(PayrollCodeView value) => new(
        value.Id, value.Code, value.Description, PayrollCodeValues.Format(value.EmploymentType),
        value.IsActive, value.Version, PayrollRateResponseDto.From(value.LatestRate));
}
