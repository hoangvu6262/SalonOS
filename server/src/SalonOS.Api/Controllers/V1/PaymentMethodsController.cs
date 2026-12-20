using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SalonOS.Api.Contracts.Catalogs;
using SalonOS.Api.Contracts.Common;
using SalonOS.Api.Errors;
using SalonOS.Application.Catalogs.PaymentMethods.ListPaymentMethods;
using SalonOS.Application.Catalogs.PaymentMethods.GetPaymentMethod;
using SalonOS.Application.Catalogs.PaymentMethods.CreatePaymentMethod;
using SalonOS.Application.Catalogs.PaymentMethods.UpdatePaymentMethod;
using SalonOS.Application.Catalogs.PaymentMethods.DeactivatePaymentMethod;
using SalonOS.Application.Catalogs.PaymentMethods.ReactivatePaymentMethod;

namespace SalonOS.Api.Controllers.V1;

[ApiController]
[Route("api/v1/organizations/{organizationId:guid}/payment-methods")]
public sealed class PaymentMethodsController(
    ListPaymentMethodsHandler list,
    GetPaymentMethodHandler get,
    CreatePaymentMethodHandler create,
    UpdatePaymentMethodHandler update,
    DeactivatePaymentMethodHandler deactivate,
    ReactivatePaymentMethodHandler reactivate) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponseDto<IReadOnlyList<PaymentMethodResponseDto>>>> List(
        Guid organizationId, [FromQuery] Guid? branchId, [FromQuery] string? search,
        [FromQuery] bool includeInactive, CancellationToken ct)
    {
        var result = await list.HandleAsync(AccountId(), organizationId, branchId, search, includeInactive, ct);
        return this.ToActionResult(result.Map<IReadOnlyList<PaymentMethodResponseDto>>(items =>
            items.Select(PaymentMethodResponseDto.From).ToArray()));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponseDto<PaymentMethodResponseDto>>> Get(
        Guid organizationId, Guid id, [FromQuery] Guid? branchId, CancellationToken ct)
    {
        var result = await get.HandleAsync(AccountId(), organizationId, id, branchId, ct);
        return this.ToActionResult(result.Map(PaymentMethodResponseDto.From));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponseDto<PaymentMethodResponseDto>>> Create(
        Guid organizationId, PaymentMethodRequestDto request, CancellationToken ct)
    {
        var result = await create.HandleAsync(AccountId(), organizationId, request.Terms(), ct);
        return this.ToActionResult(result.Map(PaymentMethodResponseDto.From));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ApiResponseDto<PaymentMethodResponseDto>>> Update(
        Guid organizationId, Guid id, PaymentMethodRequestDto request, CancellationToken ct)
    {
        var result = await update.HandleAsync(AccountId(), organizationId, id, request.ExpectedVersion, request.Terms(), ct);
        return this.ToActionResult(result.Map(PaymentMethodResponseDto.From));
    }

    [HttpPost("{id:guid}/deactivate")]
    public async Task<ActionResult<ApiResponseDto<PaymentMethodResponseDto>>> Deactivate(
        Guid organizationId, Guid id, CatalogVersionRequestDto request, CancellationToken ct)
    {
        var result = await deactivate.HandleAsync(AccountId(), organizationId, id, request.ExpectedVersion, ct);
        return this.ToActionResult(result.Map(PaymentMethodResponseDto.From));
    }

    [HttpPost("{id:guid}/reactivate")]
    public async Task<ActionResult<ApiResponseDto<PaymentMethodResponseDto>>> Reactivate(
        Guid organizationId, Guid id, CatalogVersionRequestDto request, CancellationToken ct)
    {
        var result = await reactivate.HandleAsync(AccountId(), organizationId, id, request.ExpectedVersion, ct);
        return this.ToActionResult(result.Map(PaymentMethodResponseDto.From));
    }

    private Guid AccountId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
