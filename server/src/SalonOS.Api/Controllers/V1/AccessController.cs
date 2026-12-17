using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SalonOS.Api.Contracts.Authorization;
using SalonOS.Api.Contracts.Common;
using SalonOS.Api.Errors;
using SalonOS.Application.Authorization.GetMyAccess;

namespace SalonOS.Api.Controllers.V1;

[ApiController]
[Route("api/v1/organizations/{organizationId:guid}/access")]
public sealed class AccessController(GetMyAccessHandler getMyAccess) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<AccessContextResponse>>> Get(
        Guid organizationId,
        [FromQuery] Guid? branchId,
        CancellationToken cancellationToken)
    {
        var accountId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await getMyAccess.HandleAsync(
            accountId, organizationId, branchId, cancellationToken);
        return result.IsSuccess
            ? Ok(ApiResponse<AccessContextResponse>.From(AccessContextResponse.From(result.Value!)))
            : this.ToActionResult(result.Map(AccessContextResponse.From));
    }
}
