using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SalonOS.Api.Contracts.Catalogs;
using SalonOS.Api.Contracts.Common;
using SalonOS.Api.Errors;
using SalonOS.Application.Catalogs.CustomerSources.ListCustomerSources;
using SalonOS.Application.Catalogs.CustomerSources.GetCustomerSource;
using SalonOS.Application.Catalogs.CustomerSources.CreateCustomerSource;
using SalonOS.Application.Catalogs.CustomerSources.UpdateCustomerSource;
using SalonOS.Application.Catalogs.CustomerSources.DeactivateCustomerSource;
using SalonOS.Application.Catalogs.CustomerSources.ReactivateCustomerSource;

namespace SalonOS.Api.Controllers.V1;

[ApiController]
[Route("api/v1/organizations/{organizationId:guid}/customer-sources")]
public sealed class CustomerSourcesController(
    ListCustomerSourcesHandler list,
    GetCustomerSourceHandler get,
    CreateCustomerSourceHandler create,
    UpdateCustomerSourceHandler update,
    DeactivateCustomerSourceHandler deactivate,
    ReactivateCustomerSourceHandler reactivate) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponseDto<IReadOnlyList<CustomerSourceResponseDto>>>> List(
        Guid organizationId, [FromQuery] Guid? branchId, [FromQuery] string? search,
        [FromQuery] bool includeInactive, CancellationToken ct)
    {
        var result = await list.HandleAsync(AccountId(), organizationId, branchId, search, includeInactive, ct);
        return this.ToActionResult(result.Map<IReadOnlyList<CustomerSourceResponseDto>>(items =>
            items.Select(CustomerSourceResponseDto.From).ToArray()));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponseDto<CustomerSourceResponseDto>>> Get(
        Guid organizationId, Guid id, [FromQuery] Guid? branchId, CancellationToken ct)
    {
        var result = await get.HandleAsync(AccountId(), organizationId, id, branchId, ct);
        return this.ToActionResult(result.Map(CustomerSourceResponseDto.From));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponseDto<CustomerSourceResponseDto>>> Create(
        Guid organizationId, CustomerSourceRequestDto request, CancellationToken ct)
    {
        var result = await create.HandleAsync(AccountId(), organizationId, request.Terms(), ct);
        return this.ToActionResult(result.Map(CustomerSourceResponseDto.From));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ApiResponseDto<CustomerSourceResponseDto>>> Update(
        Guid organizationId, Guid id, CustomerSourceRequestDto request, CancellationToken ct)
    {
        var result = await update.HandleAsync(AccountId(), organizationId, id, request.ExpectedVersion, request.Terms(), ct);
        return this.ToActionResult(result.Map(CustomerSourceResponseDto.From));
    }

    [HttpPost("{id:guid}/deactivate")]
    public async Task<ActionResult<ApiResponseDto<CustomerSourceResponseDto>>> Deactivate(
        Guid organizationId, Guid id, CatalogVersionRequestDto request, CancellationToken ct)
    {
        var result = await deactivate.HandleAsync(AccountId(), organizationId, id, request.ExpectedVersion, ct);
        return this.ToActionResult(result.Map(CustomerSourceResponseDto.From));
    }

    [HttpPost("{id:guid}/reactivate")]
    public async Task<ActionResult<ApiResponseDto<CustomerSourceResponseDto>>> Reactivate(
        Guid organizationId, Guid id, CatalogVersionRequestDto request, CancellationToken ct)
    {
        var result = await reactivate.HandleAsync(AccountId(), organizationId, id, request.ExpectedVersion, ct);
        return this.ToActionResult(result.Map(CustomerSourceResponseDto.From));
    }

    private Guid AccountId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
