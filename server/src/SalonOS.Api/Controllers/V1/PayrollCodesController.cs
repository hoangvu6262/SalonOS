using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SalonOS.Api.Contracts.Common;
using SalonOS.Api.Contracts.PayrollCodes;
using SalonOS.Api.Errors;
using SalonOS.Application.Common;
using SalonOS.Application.PayrollCodes;
using SalonOS.Application.PayrollCodes.AddPayrollRateRevision;
using SalonOS.Application.PayrollCodes.CreatePayrollCode;
using SalonOS.Application.PayrollCodes.ListPayrollCodes;
using SalonOS.Application.PayrollCodes.ReadPayrollRateHistory;
using SalonOS.Application.PayrollCodes.RetirePayrollCode;
using SalonOS.Application.PayrollCodes.UpdatePayrollCode;
using SalonOS.Domain.PayrollCodes;

namespace SalonOS.Api.Controllers.V1;

[ApiController]
[Route("api/v1/organizations/{organizationId:guid}/payroll-codes")]
public sealed class PayrollCodesController(
    ListPayrollCodesHandler list,
    ReadPayrollRateHistoryHandler history,
    CreatePayrollCodeHandler create,
    UpdatePayrollCodeHandler update,
    AddPayrollRateRevisionHandler addRevision,
    RetirePayrollCodeHandler retire) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PayrollCodeResponse>>>> List(
        Guid organizationId, [FromQuery] string? search, CancellationToken ct)
    {
        var result = await list.HandleAsync(AccountId(), organizationId, search, ct);
        return this.ToActionResult(result.Map<IReadOnlyList<PayrollCodeResponse>>(items =>
            items.Select(PayrollCodeResponse.From).ToArray()));
    }

    [HttpGet("{id:guid}/revisions")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PayrollRateResponse>>>> History(
        Guid organizationId, Guid id, CancellationToken ct)
    {
        var result = await history.HandleAsync(AccountId(), organizationId, id, ct);
        return this.ToActionResult(result.Map<IReadOnlyList<PayrollRateResponse>>(items =>
            items.Select(PayrollRateResponse.From).ToArray()));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<PayrollCodeResponse>>> Create(
        Guid organizationId, CreatePayrollCodeRequest request, CancellationToken ct)
    {
        var employmentType = PayrollCodeValues.ParseEmploymentType(request.EmploymentType);
        if (employmentType is null)
            return Invalid(PayrollCodeErrors.Field("employmentType", PayrollCodeErrors.InvalidEmploymentType));
        var rate = ParseRate(request.Rate);
        if (!rate.IsSuccess) return Invalid(rate.Error!);

        var result = await create.HandleAsync(AccountId(), organizationId,
            request.Code ?? string.Empty, request.Description ?? string.Empty, employmentType.Value, rate.Value!, ct);
        return this.ToActionResult(result.Map(PayrollCodeResponse.From));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ApiResponse<PayrollCodeResponse>>> Update(
        Guid organizationId, Guid id, UpdatePayrollCodeRequest request, CancellationToken ct)
    {
        if (request.Description is null)
            return Invalid(PayrollCodeErrors.Field("description", PayrollCodeErrors.DescriptionRequired));
        var result = await update.HandleAsync(AccountId(), organizationId, id, request.ExpectedVersion, request.Description, ct);
        return this.ToActionResult(result.Map(PayrollCodeResponse.From));
    }

    [HttpPost("{id:guid}/revisions")]
    public async Task<ActionResult<ApiResponse<PayrollCodeResponse>>> AddRevision(
        Guid organizationId, Guid id, AddPayrollRateRequest request, CancellationToken ct)
    {
        var rate = ParseRate(request.Rate);
        if (!rate.IsSuccess) return Invalid(rate.Error!);
        var result = await addRevision.HandleAsync(AccountId(), organizationId, id, request.ExpectedVersion, rate.Value!, ct);
        return this.ToActionResult(result.Map(PayrollCodeResponse.From));
    }

    [HttpPost("{id:guid}/retire")]
    public async Task<ActionResult<ApiResponse<PayrollCodeResponse>>> Retire(
        Guid organizationId, Guid id, RetirePayrollCodeRequest request, CancellationToken ct)
    {
        var result = await retire.HandleAsync(AccountId(), organizationId, id, request.ExpectedVersion, ct);
        return this.ToActionResult(result.Map(PayrollCodeResponse.From));
    }

    private static OperationResult<PayrollRateTerms> ParseRate(PayrollRateInput? rate) =>
        rate?.Parse() ?? OperationResult<PayrollRateTerms>.Failure(PayrollCodeErrors.Field("rate", PayrollCodeErrors.RateRequired));

    private ActionResult<ApiResponse<PayrollCodeResponse>> Invalid(ApplicationError error) =>
        this.ToActionResult(OperationResult<PayrollCodeResponse>.Failure(error));

    private Guid AccountId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
