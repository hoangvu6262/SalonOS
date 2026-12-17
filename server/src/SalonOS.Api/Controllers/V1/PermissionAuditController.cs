using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SalonOS.Api.Contracts.Authorization;
using SalonOS.Api.Contracts.Common;
using SalonOS.Api.Errors;
using SalonOS.Application.PermissionAudit.ListAuditEvents;

namespace SalonOS.Api.Controllers.V1;

[ApiController]
[Route("api/v1/organizations/{organizationId:guid}/permission-audit")]
public sealed class PermissionAuditController(ListAuditEventsHandler listAudit) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PermissionAuditResponse>>>> List(
        Guid organizationId,
        [FromQuery] string? cursor,
        [FromQuery] int? pageSize,
        CancellationToken cancellationToken)
    {
        var result = await listAudit.HandleAsync(
            Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!),
            organizationId,
            cursor,
            pageSize,
            cancellationToken);
        if (!result.IsSuccess)
            return this.ToActionResult(result.Map<IReadOnlyList<PermissionAuditResponse>>(_ => []));

        var data = result.Value!.Items.Select(PermissionAuditResponse.From).ToArray();
        return Ok(ApiResponse<IReadOnlyList<PermissionAuditResponse>>.From(
            data, new ApiResponseMeta(result.Value.NextCursor)));
    }
}
