using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SalonOS.Api.Contracts.Appointments;
using SalonOS.Api.Contracts.Common;
using SalonOS.Api.Errors;
using SalonOS.Application.CompletedWork;
using SalonOS.Application.CompletedWork.GetWork;
using SalonOS.Application.CompletedWork.SaveWork;

namespace SalonOS.Api.Controllers.V1;

[ApiController]
[Route("api/v1/organizations/{organizationId:guid}/branches/{branchId:guid}/appointments/{appointmentId:guid}/work")]
public sealed class AppointmentWorkController(GetWorkHandler read, SaveWorkHandler save) : ControllerBase
{
    private Guid Account => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<ActionResult<ApiResponseDto<WorkResult>>> Get(
        Guid organizationId, Guid branchId, Guid appointmentId, CancellationToken ct) =>
        this.ToActionResult(await read.HandleAsync(Account,
            new(organizationId, branchId, appointmentId), false, ct));

    [HttpGet("history")]
    public async Task<ActionResult<ApiResponseDto<WorkResult>>> History(
        Guid organizationId, Guid branchId, Guid appointmentId, CancellationToken ct) =>
        this.ToActionResult(await read.HandleAsync(Account,
            new(organizationId, branchId, appointmentId), true, ct));

    [HttpPost]
    public async Task<ActionResult<ApiResponseDto<WorkReceipt>>> Submit(
        Guid organizationId, Guid branchId, Guid appointmentId, WorkDto body, CancellationToken ct) =>
        this.ToActionResult(await save.HandleAsync(Account,
            new(organizationId, branchId, appointmentId), body.ToInput(), false, ct));

    [HttpPost("revisions")]
    public async Task<ActionResult<ApiResponseDto<WorkReceipt>>> Correct(
        Guid organizationId, Guid branchId, Guid appointmentId, WorkDto body, CancellationToken ct) =>
        this.ToActionResult(await save.HandleAsync(Account,
            new(organizationId, branchId, appointmentId), body.ToInput(), true, ct));
}
