using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SalonOS.Api.Contracts.Authorization;
using SalonOS.Api.Contracts.Common;
using SalonOS.Api.Errors;
using SalonOS.Application.Authorization.GetPermissionCatalog;
using SalonOS.Application.Roles.CreateRole;
using SalonOS.Application.Roles.DisableRole;
using SalonOS.Application.Roles.ListRoles;
using SalonOS.Application.Roles.UpdateRole;

namespace SalonOS.Api.Controllers.V1;

[ApiController]
[Route("api/v1/organizations/{organizationId:guid}")]
public sealed class RolesController(
    GetPermissionCatalogHandler getCatalog,
    ListRolesHandler listRoles,
    CreateRoleHandler createRole,
    UpdateRoleHandler updateRole,
    DisableRoleHandler disableRole) : ControllerBase
{
    [HttpGet("permission-catalog")]
    public async Task<ActionResult<ApiResponseDto<IReadOnlyList<PermissionCatalogResponseDto>>>> PermissionCatalog(
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        var result = await getCatalog.HandleAsync(AccountId(), organizationId, cancellationToken);
        return this.ToActionResult(result.Map<IReadOnlyList<PermissionCatalogResponseDto>>(items =>
            items.Select(PermissionCatalogResponseDto.From).ToArray()));
    }

    [HttpGet("roles")]
    public async Task<ActionResult<ApiResponseDto<IReadOnlyList<RoleResponseDto>>>> List(
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        var result = await listRoles.HandleAsync(AccountId(), organizationId, cancellationToken);
        return this.ToActionResult(result.Map<IReadOnlyList<RoleResponseDto>>(roles =>
            roles.Select(RoleResponseDto.From).ToArray()));
    }

    [HttpPost("roles")]
    public async Task<ActionResult<ApiResponseDto<RoleResponseDto>>> Create(
        Guid organizationId,
        CreateRoleRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await createRole.HandleAsync(new(
            AccountId(), organizationId, request.Name, request.Permissions,
            HttpContext.TraceIdentifier), cancellationToken);
        return this.ToActionResult(result.Map(RoleResponseDto.From));
    }

    [HttpPut("roles/{roleId:guid}")]
    public async Task<ActionResult<ApiResponseDto<RoleResponseDto>>> Update(
        Guid organizationId,
        Guid roleId,
        UpdateRoleRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await updateRole.HandleAsync(new(
            AccountId(), organizationId, roleId, request.Name, request.Permissions,
            request.ExpectedVersion, HttpContext.TraceIdentifier), cancellationToken);
        return this.ToActionResult(result.Map(RoleResponseDto.From));
    }

    [HttpPost("roles/{roleId:guid}/disable")]
    public async Task<ActionResult<ApiResponseDto<RoleResponseDto>>> Disable(
        Guid organizationId,
        Guid roleId,
        DisableRoleRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await disableRole.HandleAsync(new(
            AccountId(), organizationId, roleId, request.ExpectedVersion,
            HttpContext.TraceIdentifier), cancellationToken);
        return this.ToActionResult(result.Map(RoleResponseDto.From));
    }

    private Guid AccountId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
