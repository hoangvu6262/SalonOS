using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SalonOS.Api.Contracts.Appointments;
using SalonOS.Api.Contracts.Common;
using SalonOS.Api.Errors;
using SalonOS.Application.Abstractions.Appointments;
using SalonOS.Application.Appointments;
using SalonOS.Application.Appointments.AssignAppointment;
using SalonOS.Application.Appointments.CancelAppointment;
using SalonOS.Application.Appointments.CheckAppointment;
using SalonOS.Application.Appointments.ConfirmAppointment;
using SalonOS.Application.Appointments.CreateAppointment;
using SalonOS.Application.Appointments.GetAppointment;
using SalonOS.Application.Appointments.MoveAppointment;

namespace SalonOS.Api.Controllers.V1;

[ApiController]
[Route("api/v1/organizations/{organizationId:guid}/branches/{branchId:guid}/appointments")]
public sealed class AppointmentsController(
    CheckAppointmentHandler check,
    CreateAppointmentHandler create,
    GetAppointmentHandler get,
    MoveAppointmentHandler move,
    AssignAppointmentHandler assign,
    ConfirmAppointmentHandler confirm,
    CancelAppointmentHandler cancel) : ControllerBase
{
    private Guid Account => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost("check")]
    public async Task<ActionResult<ApiResponseDto<CheckAppointmentResult>>> Check(
        Guid organizationId,
        Guid branchId,
        CheckAppointmentDto request,
        CancellationToken ct) =>
        this.ToActionResult(await check.HandleAsync(
            Account,
            new CheckAppointmentInput(
                organizationId,
                branchId,
                request.LocalStart,
                request.LocalEnd,
                request.ServiceIds,
                request.EmployeeId,
                request.ExcludeAppointmentId),
            ct));

    [HttpPost]
    public async Task<ActionResult<ApiResponseDto<AppointmentView>>> Create(
        Guid organizationId,
        Guid branchId,
        CreateAppointmentDto request,
        CancellationToken ct) =>
        this.ToActionResult(await create.HandleAsync(Account, request.ToInput(organizationId, branchId), ct));

    [HttpGet("{appointmentId:guid}")]
    public async Task<ActionResult<ApiResponseDto<AppointmentView>>> Get(
        Guid organizationId,
        Guid branchId,
        Guid appointmentId,
        CancellationToken ct) =>
        this.ToActionResult(await get.HandleAsync(Account, organizationId, branchId, appointmentId, ct));

    [HttpPost("{appointmentId:guid}/move")]
    public async Task<ActionResult<ApiResponseDto<AppointmentView>>> Move(
        Guid organizationId,
        Guid branchId,
        Guid appointmentId,
        MoveAppointmentDto request,
        CancellationToken ct) =>
        this.ToActionResult(await move.HandleAsync(
            Account,
            new MoveAppointmentInput(
                organizationId,
                branchId,
                appointmentId,
                request.ExpectedVersion,
                request.LocalStart,
                request.LocalEnd,
                request.ServiceIds),
            ct));

    [HttpPost("{appointmentId:guid}/assign")]
    public async Task<ActionResult<ApiResponseDto<AppointmentView>>> Assign(
        Guid organizationId,
        Guid branchId,
        Guid appointmentId,
        AssignAppointmentDto request,
        CancellationToken ct) =>
        this.ToActionResult(await assign.HandleAsync(
            Account,
            new AssignAppointmentInput(
                organizationId,
                branchId,
                appointmentId,
                request.ExpectedVersion,
                request.EmployeeId,
                request.Confirm),
            ct));

    [HttpPost("{appointmentId:guid}/confirm")]
    public async Task<ActionResult<ApiResponseDto<AppointmentView>>> Confirm(
        Guid organizationId,
        Guid branchId,
        Guid appointmentId,
        ConfirmAppointmentDto request,
        CancellationToken ct) =>
        this.ToActionResult(await confirm.HandleAsync(
            Account,
            new ConfirmAppointmentInput(organizationId, branchId, appointmentId, request.ExpectedVersion),
            ct));

    [HttpPost("{appointmentId:guid}/cancel")]
    public async Task<ActionResult<ApiResponseDto<AppointmentView>>> Cancel(
        Guid organizationId,
        Guid branchId,
        Guid appointmentId,
        CancelAppointmentDto request,
        CancellationToken ct) =>
        this.ToActionResult(await cancel.HandleAsync(
            Account,
            new CancelAppointmentInput(organizationId, branchId, appointmentId, request.ExpectedVersion, request.Reason),
            ct));
}
