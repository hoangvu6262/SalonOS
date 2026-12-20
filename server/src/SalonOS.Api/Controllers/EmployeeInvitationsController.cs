using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalonOS.Api.Contracts.Common;
using SalonOS.Api.Contracts.Employees;
using SalonOS.Api.Errors;
using SalonOS.Application.Employees.Invitations;

namespace SalonOS.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/employee-invitations")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class EmployeeInvitationsController(ReadInvitationHandler read, AcceptInvitationHandler accept)
    : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponseDto<InvitationContextResponseDto>>> Read(
        [FromQuery] string token, CancellationToken ct) => this.ToActionResult(
            (await read.HandleAsync(token, ct)).Map(InvitationContextResponseDto.From));

    [HttpPost("accept")]
    public async Task<ActionResult<ApiResponseDto<AcceptEmployeeInvitationResponseDto>>> Accept(
        AcceptEmployeeInvitationRequestDto request, CancellationToken ct) => this.ToActionResult(
            (await accept.HandleAsync(request.Token ?? string.Empty, request.Password ?? string.Empty, ct))
            .Map(x => new AcceptEmployeeInvitationResponseDto(x)));
}
