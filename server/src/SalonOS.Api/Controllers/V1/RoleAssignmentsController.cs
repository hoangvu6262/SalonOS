using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SalonOS.Api.Contracts.Authorization;
using SalonOS.Api.Contracts.Common;
using SalonOS.Api.Errors;
using SalonOS.Application.RoleAssignments.AssignRole;
using SalonOS.Application.RoleAssignments.ListAssignments;
using SalonOS.Application.RoleAssignments.RemoveAssignment;

namespace SalonOS.Api.Controllers.V1;

[ApiController]
[Route("api/v1/organizations/{organizationId:guid}")]
public sealed class RoleAssignmentsController(
    ListAssignmentsHandler listAssignments,
    AssignRoleHandler assignRole,
    RemoveAssignmentHandler removeAssignment) : ControllerBase
{
    [HttpGet("role-assignments")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<RoleAssignmentResponse>>>> List(
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        var result = await listAssignments.HandleAsync(AccountId(), organizationId, cancellationToken);
        return this.ToActionResult(result.Map<IReadOnlyList<RoleAssignmentResponse>>(items =>
            items.Select(RoleAssignmentResponse.From).ToArray()));
    }

    [HttpPut("members/{memberId:guid}/role-assignment")]
    public async Task<ActionResult<ApiResponse<RoleAssignmentResponse>>> Assign(
        Guid organizationId,
        Guid memberId,
        AssignRoleRequest request,
        CancellationToken cancellationToken)
    {
        var result = await assignRole.HandleAsync(new(
            AccountId(), organizationId, memberId, request.RoleId, request.BranchId,
            request.ExpectedVersion, HttpContext.TraceIdentifier), cancellationToken);
        return this.ToActionResult(result.Map(RoleAssignmentResponse.From));
    }

    [HttpDelete("role-assignments/{assignmentId:guid}")]
    public async Task<ActionResult<ApiResponse<RoleAssignmentResponse>>> Remove(
        Guid organizationId,
        Guid assignmentId,
        [FromQuery] long expectedVersion,
        CancellationToken cancellationToken)
    {
        var result = await removeAssignment.HandleAsync(new(
            AccountId(), organizationId, assignmentId, expectedVersion,
            HttpContext.TraceIdentifier), cancellationToken);
        return this.ToActionResult(result.Map(RoleAssignmentResponse.From));
    }

    private Guid AccountId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
