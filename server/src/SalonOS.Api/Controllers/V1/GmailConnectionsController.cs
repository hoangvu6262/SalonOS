using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using SalonOS.Api.Contracts.Common;
using SalonOS.Api.Contracts.Gmail;
using SalonOS.Api.Authentication;
using SalonOS.Api.Errors;
using SalonOS.Application.Gmail;
using SalonOS.Domain.Gmail;
using SalonOS.Application.Gmail.ListBookings;
using SalonOS.Application.Gmail.ReadRouting;
using SalonOS.Application.Gmail.SaveRouting;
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
    ListBookingsHandler bookings, ReadRoutingHandler readRouting, SaveRoutingHandler saveRouting,
    AuthorizeHandler authorize, CompleteAuthorizationHandler complete, ChangeConnectionHandler change) : ControllerBase
{
    private Guid Account => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private string Session => Request.Cookies[SessionAuthentication.CookieName]!;

    [HttpGet]
    public async Task<ActionResult<ApiResponseDto<IReadOnlyList<Inbox>>>> List(Guid organizationId, Guid? branchId, CancellationToken ct) =>
        this.ToActionResult(await list.HandleAsync(Account, new(organizationId, branchId), ct));

    [HttpGet("booking-inboxes")]
    public async Task<ActionResult<ApiResponseDto<BookingMailbox[]>>> BookingInboxes(Guid organizationId,
        Guid? branchId, CancellationToken ct) =>
        this.ToActionResult(await bookings.MailboxesAsync(Account, new(organizationId, branchId), ct));

    [HttpGet("{id:guid}/bookings")]
    public async Task<ActionResult<ApiResponseDto<BookingPage>>> Bookings(Guid organizationId, Guid? branchId,
        Guid id, string? search, string? status, CancellationToken ct, int page = 1) =>
        this.ToActionResult(await bookings.HandleAsync(Account, new(organizationId, branchId), id, search, status, page, ct));

    [HttpGet("routing")]
    public async Task<ActionResult<ApiResponseDto<RoutingMailbox[]>>> RoutingInboxes(Guid organizationId,
        Guid? branchId, CancellationToken ct) =>
        this.ToActionResult(await readRouting.ListAsync(Account, new(organizationId, branchId), ct));

    [HttpGet("{id:guid}/routing")]
    public async Task<ActionResult<ApiResponseDto<RoutingView>>> Routing(Guid organizationId, Guid? branchId,
        Guid id, CancellationToken ct) =>
        this.ToActionResult(await readRouting.HandleAsync(Account, new(organizationId, branchId), id, ct));

    [HttpPut("{id:guid}/routing")]
    public async Task<ActionResult<ApiResponseDto<long>>> SaveRouting(Guid organizationId, Guid? branchId,
        Guid id, RoutingDto input, CancellationToken ct)
    {
        if (input.Sources.Any(s => s == null || s.Branches.Any(b => b == null) || s.Staff.Any(a => a == null) ||
            s.Services?.Any(m => m == null || m.ServiceIds == null) == true))
            return BadRequest();
        var edit = new RoutingEdit(input.Version, input.Sources.Select(s => new SourceRule(s.Provider,
            s.CustomerSourceId, s.Enabled, s.Branches.Select(b => new BranchRule(b.BranchId, b.StoreId,
                b.SalonName, b.Address)).ToArray(), s.Staff.Select(a => new StaffRule(a.EmployeeId, a.Alias)).ToArray(),
            s.Services?.Select(m => new ServiceRule(m.BranchId, m.Label, m.ServiceIds)).ToArray())).ToArray());
        return this.ToActionResult(await saveRouting.HandleAsync(Account, new(organizationId, branchId), id, edit, ct));
    }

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
