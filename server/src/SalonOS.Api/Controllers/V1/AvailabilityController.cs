using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SalonOS.Api.Contracts.Common;
using SalonOS.Api.Contracts.Availability;
using SalonOS.Api.Errors;
using SalonOS.Application.Availability;
using SalonOS.Application.Availability.ReadSchedule;
using SalonOS.Application.Availability.SaveSchedule;
using SalonOS.Application.Availability.CheckVisit;

namespace SalonOS.Api.Controllers.V1;

[ApiController]
[Route("api/v1/organizations/{organizationId:guid}/branches/{branchId:guid}/availability")]
public sealed class AvailabilityController(ReadScheduleHandler read, SaveScheduleHandler save, CheckVisitHandler visit) : ControllerBase
{
    private Guid Account => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("schedule")]
    public async Task<ActionResult<ApiResponseDto<ScheduleView>>> Read(Guid organizationId, Guid branchId, DateOnly weekOf,
        CancellationToken ct) => this.ToActionResult(await read.HandleAsync(Account, organizationId, branchId, weekOf, ct));

    [HttpPut("schedule/{employeeId:guid}")]
    public async Task<ActionResult<ApiResponseDto<long>>> Save(Guid organizationId, Guid branchId, Guid employeeId,
        ScheduleDto request, CancellationToken ct) => this.ToActionResult(await save.HandleAsync(Account, organizationId,
            branchId, employeeId, new(request.ExpectedVersion, request.Week, request.Exception), ct));

    [HttpPost("check")]
    public async Task<ActionResult<ApiResponseDto<VisitResult>>> Check(Guid organizationId, Guid branchId,
        VisitDto request, CancellationToken ct) => this.ToActionResult(await visit.HandleAsync(Account,
            new(organizationId, branchId, request.LocalStart, request.ServiceIds, request.EmployeeId), ct));
}
