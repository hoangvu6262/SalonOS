using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SalonOS.Api.Contracts.Common;
using SalonOS.Api.Errors;
using SalonOS.Application.Notifications;
using SalonOS.Application.Notifications.ListNotifications;
using SalonOS.Application.Notifications.MarkRead;

namespace SalonOS.Api.Controllers.V1;

[ApiController]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/v1/organizations/{organizationId:guid}/notifications")]
public sealed class NotificationsController(ListNotificationsHandler list, MarkReadHandler read) : ControllerBase
{
    private Guid Account => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<ActionResult<ApiResponseDto<NotificationPage>>> List(Guid organizationId, Guid? branchId, CancellationToken ct) =>
        this.ToActionResult(await list.HandleAsync(Account, organizationId, branchId, ct));

    [HttpPost("{id:guid}/read")]
    public async Task<ActionResult<ApiResponseDto<bool>>> Read(Guid organizationId, Guid? branchId, Guid id, CancellationToken ct) =>
        this.ToActionResult(await read.HandleAsync(Account, organizationId, branchId, id, ct));

    [HttpPost("read-all")]
    public async Task<ActionResult<ApiResponseDto<bool>>> ReadAll(Guid organizationId, Guid? branchId, CancellationToken ct) =>
        this.ToActionResult(await read.HandleAsync(Account, organizationId, branchId, null, ct));
}
