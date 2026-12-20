using System.Security.Claims;
using SalonOS.Application.Authorization.ListMyBranches;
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
    [HttpGet("~/api/v1/organizations/{organizationId:guid}/my-branches")]
    public async Task<ActionResult<ApiResponseDto<IReadOnlyList<MemberBranchResponseDto>>>> MyBranches(
        Guid organizationId, [FromServices] ListMyBranchesHandler handler, CancellationToken ct)
    {
        var actor = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await handler.HandleAsync(actor, organizationId, ct);
        return this.ToActionResult(result.Map<IReadOnlyList<MemberBranchResponseDto>>(items =>
            items.Select(x => new MemberBranchResponseDto(x.Id, x.Name, x.TimeZone)).ToArray()));
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponseDto<AccessContextResponseDto>>> Get(
        Guid organizationId,
        [FromQuery] Guid? branchId,
        CancellationToken cancellationToken)
    {
        var accountId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await getMyAccess.HandleAsync(
            accountId, organizationId, branchId, cancellationToken);
        return result.IsSuccess
            ? Ok(ApiResponseDto<AccessContextResponseDto>.From(AccessContextResponseDto.From(result.Value!)))
            : this.ToActionResult(result.Map(AccessContextResponseDto.From));
    }
}
