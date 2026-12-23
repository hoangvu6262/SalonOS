using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SalonOS.Api.Contracts.Common;
using SalonOS.Api.Contracts.Services;
using SalonOS.Api.Errors;
using SalonOS.Application.Services;
using SalonOS.Application.Services.ReadServices;
using SalonOS.Application.Services.SaveService;
using SalonOS.Application.Services.SaveOffering;
using SalonOS.Application.Services.SaveBuffer;

namespace SalonOS.Api.Controllers.V1;

[ApiController]
[Route("api/v1/organizations/{organizationId:guid}/services")]
public sealed class ServicesController(ReadServicesHandler read, SaveServiceHandler save,
    SaveOfferingHandler offering, SaveBufferHandler buffer) : ControllerBase
{
    private Guid Account => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<ActionResult<ApiResponseDto<ServiceList>>> List(Guid organizationId, Guid? branchId, CancellationToken ct) =>
        this.ToActionResult(await read.HandleAsync(Account, organizationId, branchId, ct));

    [HttpPost]
    [HttpPut("{serviceId:guid}")]
    public async Task<ActionResult<ApiResponseDto<ServiceRow>>> Save(Guid organizationId, ServiceDto input,
        CancellationToken ct, [FromRoute] Guid? serviceId = null) =>
        this.ToActionResult(await save.HandleAsync(Account, organizationId, serviceId,
            new(input.Code, input.Name, input.DefaultMinutes, input.IsActive, input.ExpectedVersion), ct));

    [HttpPut("{serviceId:guid}/branches/{branchId:guid}")]
    public async Task<ActionResult<ApiResponseDto<long>>> Offer(Guid organizationId, Guid serviceId, Guid branchId,
        OfferingDto input, CancellationToken ct) =>
        this.ToActionResult(await offering.HandleAsync(Account, organizationId, branchId, serviceId,
            new(input.Enabled, input.DurationMinutes, input.BufferMinutes, input.EmployeeIds, input.ExpectedVersion), ct));

    [HttpPut("buffer")]
    public async Task<ActionResult<ApiResponseDto<long>>> Buffer(Guid organizationId, Guid? branchId,
        BufferDto input, CancellationToken ct) =>
        this.ToActionResult(await buffer.HandleAsync(Account, organizationId, branchId,
            new(input.BufferMinutes, input.ExpectedVersion), ct));
}
