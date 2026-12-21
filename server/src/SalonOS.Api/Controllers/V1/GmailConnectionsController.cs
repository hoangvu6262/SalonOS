using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using SalonOS.Api.Contracts.Common;
using SalonOS.Api.Contracts.Gmail;
using SalonOS.Api.Authentication;
using SalonOS.Api.Errors;
using SalonOS.Application.Gmail;
using SalonOS.Domain.Gmail;
using SalonOS.Application.Gmail.Authorize;
using SalonOS.Application.Gmail.CompleteAuthorization;
using SalonOS.Application.Gmail.ListConnections;
using SalonOS.Application.Gmail.ListRuns;
using SalonOS.Application.Gmail.ChangeConnection;
using SalonOS.Application.Gmail.QueueSync;

namespace SalonOS.Api.Controllers.V1;

[ApiController]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/v1/organizations/{organizationId:guid}/gmail-connections")]
public sealed class GmailConnectionsController(ListConnectionsHandler list, ListRunsHandler runs, QueueSyncHandler queue,
    AuthorizeHandler authorize, CompleteAuthorizationHandler complete, ChangeConnectionHandler change) : ControllerBase
{
    private Guid Account => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private string Session => Request.Cookies[SessionAuthentication.CookieName]!;

    [HttpGet]
    public async Task<ActionResult<ApiResponseDto<IReadOnlyList<Inbox>>>> List(Guid organizationId, Guid? branchId, CancellationToken ct) =>
        this.ToActionResult(await list.HandleAsync(Account, new(organizationId, branchId), ct));

    [HttpGet("{id:guid}/sync-runs")]
    public async Task<ActionResult<ApiResponseDto<IReadOnlyList<RunSummary>>>> History(Guid organizationId, Guid? branchId,
        Guid id, CancellationToken ct) => this.ToActionResult(await runs.HandleAsync(Account, new(organizationId, branchId), id, ct));

    [HttpPost("authorize")]
    public async Task<ActionResult<ApiResponseDto<string>>> Start(Guid organizationId, Guid? branchId, StartConsentDto input,
        CancellationToken ct) => this.ToActionResult(await authorize.HandleAsync(Account, Session,
            new(organizationId, branchId), null, 1, input.StartDate, ct));

    [HttpPost("{id:guid}/reconnect")]
    public async Task<ActionResult<ApiResponseDto<string>>> Reconnect(Guid organizationId, Guid? branchId, Guid id,
        ConnectionVersionDto input, CancellationToken ct) => this.ToActionResult(await authorize.HandleAsync(Account, Session,
            new(organizationId, branchId), id, input.Version, null, ct));

    [HttpPost("{id:guid}/sync")]
    public async Task<ActionResult<ApiResponseDto<Guid>>> Sync(Guid organizationId, Guid? branchId, Guid id,
        ConnectionVersionDto input, CancellationToken ct) =>
        this.ToActionResult(await queue.HandleAsync(Account, new(organizationId, branchId), id, input.Version, ct));

    [HttpPost("{id:guid}/enable")]
    public async Task<ActionResult<ApiResponseDto<bool>>> Enable(Guid organizationId, Guid? branchId, Guid id,
        ConnectionVersionDto input, CancellationToken ct) => this.ToActionResult(await change.HandleAsync(Account,
            new(organizationId, branchId), id, input.Version, ConnectionAction.Enable, ct));

    [HttpPost("{id:guid}/disable")]
    public async Task<ActionResult<ApiResponseDto<bool>>> Disable(Guid organizationId, Guid? branchId, Guid id,
        ConnectionVersionDto input, CancellationToken ct) => this.ToActionResult(await change.HandleAsync(Account,
            new(organizationId, branchId), id, input.Version, ConnectionAction.Disable, ct));

    [HttpPost("{id:guid}/disconnect")]
    public async Task<ActionResult<ApiResponseDto<bool>>> Disconnect(Guid organizationId, Guid? branchId, Guid id,
        ConnectionVersionDto input, CancellationToken ct) => this.ToActionResult(await change.HandleAsync(Account,
            new(organizationId, branchId), id, input.Version, ConnectionAction.Disconnect, ct));

    [HttpPost("/api/v1/gmail/oauth/complete")]
    public async Task<ActionResult<ApiResponseDto<Guid>>> Complete(CompleteConsentDto input, CancellationToken ct) =>
        this.ToActionResult(await complete.HandleAsync(Account, Session, input.State, input.Code, ct));

    // The initial cross-site navigation does not carry our Strict session cookie.
    [AllowAnonymous]
    [HttpGet("/api/v1/gmail/oauth/callback")]
    public ContentResult Callback()
    {
        Response.Headers["Referrer-Policy"] = "no-referrer";
        Response.Headers.ContentSecurityPolicy = "default-src 'none'; script-src 'unsafe-inline'; connect-src 'self'; frame-ancestors 'none'";
        return Content("""
            <!doctype html><meta charset="utf-8"><title>SalonOS</title><script>
            const query = new URLSearchParams(location.search);
            history.replaceState(null, '', location.pathname);
            fetch('/api/v1/gmail/oauth/complete', {
              method: 'POST', headers: {'Content-Type':'application/json','X-SalonOS-Request':'1'},
              body: JSON.stringify({state:query.get('state'), code:query.get('code')})
            }).then(response => response.ok, () => false).then(ok => {
              sessionStorage.setItem('salonos.gmail.result', ok ? 'connected' : 'failed');
              location.replace('/#gmail');
            });
            </script>
            """, "text/html");
    }
}
