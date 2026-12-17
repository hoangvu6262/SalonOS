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
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PermissionCatalogResponse>>>> PermissionCatalog(
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        var result = await getCatalog.HandleAsync(AccountId(), organizationId, cancellationToken);
        return this.ToActionResult(result.Map<IReadOnlyList<PermissionCatalogResponse>>(items =>
            items.Select(PermissionCatalogResponse.From).ToArray()));
    }

    [HttpGet("roles")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<RoleResponse>>>> List(
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        var result = await listRoles.HandleAsync(AccountId(), organizationId, cancellationToken);
        return this.ToActionResult(result.Map<IReadOnlyList<RoleResponse>>(roles =>
            roles.Select(RoleResponse.From).ToArray()));
    }

    [HttpPost("roles")]
    public async Task<ActionResult<ApiResponse<RoleResponse>>> Create(
        Guid organizationId,
        CreateRoleRequest request,
        CancellationToken cancellationToken)
    {
        var result = await createRole.HandleAsync(new(
            AccountId(), organizationId, request.Name, request.Permissions,
            HttpContext.TraceIdentifier), cancellationToken);
        return this.ToActionResult(result.Map(RoleResponse.From));
    }

    [HttpPut("roles/{roleId:guid}")]
    public async Task<ActionResult<ApiResponse<RoleResponse>>> Update(
        Guid organizationId,
        Guid roleId,
        UpdateRoleRequest request,
        CancellationToken cancellationToken)
    {
        var result = await updateRole.HandleAsync(new(
            AccountId(), organizationId, roleId, request.Name, request.Permissions,
            request.ExpectedVersion, HttpContext.TraceIdentifier), cancellationToken);
        return this.ToActionResult(result.Map(RoleResponse.From));
    }

    [HttpPost("roles/{roleId:guid}/disable")]
    public async Task<ActionResult<ApiResponse<RoleResponse>>> Disable(
        Guid organizationId,
        Guid roleId,
        DisableRoleRequest request,
        CancellationToken cancellationToken)
    {
        var result = await disableRole.HandleAsync(new(
            AccountId(), organizationId, roleId, request.ExpectedVersion,
            HttpContext.TraceIdentifier), cancellationToken);
        return this.ToActionResult(result.Map(RoleResponse.From));
    }

    private Guid AccountId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
