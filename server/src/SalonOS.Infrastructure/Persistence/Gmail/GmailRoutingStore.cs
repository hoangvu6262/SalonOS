using Microsoft.EntityFrameworkCore;
using SalonOS.Application.Authorization;
using SalonOS.Application.Common;
using SalonOS.Application.Gmail;
using SalonOS.Domain.Authorization;
using SalonOS.Domain.Gmail;
using SalonOS.Infrastructure.Gmail;
using SalonOS.Infrastructure.Persistence.Entities.Gmail;

namespace SalonOS.Infrastructure.Persistence.Gmail;

public sealed class GmailRoutingStore(SalonOSDbContext db, TimeProvider clock) : IGmailRoutingStore
{
    private static readonly ProviderOption[] Providers =
    [
        new(SalonBoardMailPolicy.Code, SalonBoardMailPolicy.Name, true, false),
        new("nailie", "Nailie", false, false),
        new("minimo", "MINIMO", false, false),
        new("nailbook", "Nailbook", false, false)
    ];

    public Task<RoutingMailbox[]> ListAsync(InboxScope scope, CancellationToken ct) =>
        GmailStore.Mailboxes(db, scope).OrderBy(x => x.Email).Select(x => new RoutingMailbox(x.Id, x.BranchId, x.Email!,
            db.GmailBookingSources.Any(s => s.OrganizationId == x.OrganizationId && s.ConnectionId == x.Id &&
                s.Enabled && s.Provider == SalonBoardMailPolicy.Code &&
                db.OrganizationFeatures.Any(f => f.OrganizationId == x.OrganizationId &&
                    f.FeatureCode == FeatureCodes.Catalogs && f.IsEnabled) && db.CustomerSources.Any(c => c.OrganizationId == s.OrganizationId &&
                    c.Id == s.CustomerSourceId && c.IsActive)))).ToArrayAsync(ct);

    public async Task<RoutingView?> ReadAsync(GmailLookupScope scope, Guid id, CancellationToken ct)
    {
        var org = scope.Inbox.OrganizationId;
        var branch = scope.Inbox.BranchId;
        var version = await GmailStore.Mailboxes(db, scope.Inbox).Where(x => x.Id == id && x.BranchId == branch)
            .Select(x => (long?)x.Version).SingleOrDefaultAsync(ct);
        if (version == null) return null;
        if (!scope.Sources) return new(new(version.Value, []), Providers, [], [], [], false, false);
        var catalog = await db.CustomerSources.Where(c => c.OrganizationId == org && c.IsActive)
            .OrderBy(c => c.Name).Select(c => new RoutingOption(c.Id, c.Name)).ToArrayAsync(ct);
        var branches = await db.Branches.Where(b => b.OrganizationId == org && (branch == null || b.Id == branch))
            .OrderBy(b => b.Name).Select(b => new RoutingOption(b.Id, b.Name)).ToArrayAsync(ct);
        var day = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        RoutingOption[] employees = scope.Employees ? await db.Employees.Where(e => e.OrganizationId == org &&
                e.StartDate <= day && (e.TerminationDate == null || e.TerminationDate >= day) &&
                db.EmployeeBranchAssignments.Any(a => a.OrganizationId == org && a.EmployeeId == e.Id &&
                    (branch == null || a.BranchId == branch) && a.EffectiveFrom <= day &&
                    (a.EffectiveTo == null || a.EffectiveTo >= day)))
            .OrderBy(e => e.FullName).Select(e => new RoutingOption(e.Id, e.FullName + " · " + e.EmployeeCode))
            .ToArrayAsync(ct) : [];
        var sources = await db.GmailBookingSources.AsNoTracking().Where(s => s.OrganizationId == org && s.ConnectionId == id)
            .Select(s => new SourceRule(s.Provider, s.CustomerSourceId, s.Enabled,
                db.GmailBranchMappings.Where(m => m.OrganizationId == org && m.ConnectionId == id && m.Provider == s.Provider)
                    .Select(m => new BranchRule(m.BranchId, m.StoreId, m.SalonName, m.Address)).ToArray(),
                db.GmailStaffAliases.Where(a => scope.Employees && a.OrganizationId == org &&
                        a.ConnectionId == id && a.Provider == s.Provider)
                    .Select(a => new StaffRule(a.EmployeeId, a.Alias)).ToArray()))
            .AsSplitQuery().ToArrayAsync(ct);
        return new(new(version.Value, sources), Providers, catalog, branches, employees, true, scope.Employees);
    }

    private static bool Valid(SourceRule rule, RoutingView view)
    {
        if (!Providers.Any(p => p.Code == rule.Provider && p.Available)) return false;
        var disabling = !rule.Enabled && view.Edit.Sources.Any(x => x.Provider == rule.Provider &&
            x.CustomerSourceId == rule.CustomerSourceId);
        var storeIds = rule.Branches.Select(b => b.StoreId?.Trim()).Where(x => !string.IsNullOrEmpty(x)).ToArray();
        var aliases = rule.Staff.Select(a => (a.EmployeeId, BookingRouting.Key(a.Alias))).ToArray();
        return (disabling || view.CustomerSources.Any(x => x.Id == rule.CustomerSourceId)) &&
            rule.Branches.All(m => view.Branches.Any(x => x.Id == m.BranchId)) &&
            rule.Staff.All(a => view.Employees.Any(x => x.Id == a.EmployeeId) ||
                view.Edit.Sources.Any(s => s.Provider == rule.Provider && s.Staff.Contains(a))) &&
            storeIds.Distinct().Count() == storeIds.Length && aliases.Distinct().Count() == aliases.Length;
    }

    private static string? Trim(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    public async Task<OperationResult<long>> ReplaceAsync(GmailLookupScope scope, Guid id, RoutingEdit edit, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var org = scope.Inbox.OrganizationId;
        var inbox = db.GmailConnections.Where(x => x.OrganizationId == org && x.Id == id &&
            x.BranchId == scope.Inbox.BranchId && x.Status != ConnectionState.Authorizing);
        if (!await inbox.AnyAsync(ct)) return OperationResult<long>.Failure(AuthorizationErrors.ResourceNotFound);
        if (await inbox.Where(x => x.Version == edit.Version).ExecuteUpdateAsync(u => u
            .SetProperty(x => x.Version, x => x.Version + 1)
            .SetProperty(x => x.NextPoll, clock.GetUtcNow()), ct) != 1)
            return OperationResult<long>.Failure(GmailErrors.Conflict);
        var view = await ReadAsync(scope, id, ct);
        if (view == null || edit.Sources.Any(s => !Valid(s, view)))
            return OperationResult<long>.Failure(GmailErrors.Invalid);

        var aliases = db.GmailStaffAliases.Where(x => x.OrganizationId == org && x.ConnectionId == id);
        var codes = edit.Sources.Select(s => s.Provider).ToArray();
        if (!scope.Employees && await aliases.AnyAsync(x => !codes.Contains(x.Provider), ct))
            return OperationResult<long>.Failure(AuthorizationErrors.PermissionDenied);
        if (scope.Employees) await aliases.ExecuteDeleteAsync(ct);
        await db.GmailBranchMappings.Where(x => x.OrganizationId == org && x.ConnectionId == id).ExecuteDeleteAsync(ct);
        var links = await db.GmailBookingSources.Where(x => x.OrganizationId == org && x.ConnectionId == id).ToListAsync(ct);
        db.GmailBookingSources.RemoveRange(links.Where(x => !codes.Contains(x.Provider)));
        foreach (var rule in edit.Sources)
        {
            var link = links.SingleOrDefault(x => x.Provider == rule.Provider);
            if (link == null)
            {
                link = new() { OrganizationId = org, ConnectionId = id, Provider = rule.Provider };
                db.GmailBookingSources.Add(link);
            }
            link.CustomerSourceId = rule.CustomerSourceId;
            link.Enabled = rule.Enabled;
            db.GmailBranchMappings.AddRange(rule.Branches.Select(b => new GmailBranchMapping
            {
                OrganizationId = org, ConnectionId = id, Provider = rule.Provider, Id = Guid.NewGuid(),
                BranchId = b.BranchId, StoreId = Trim(b.StoreId), SalonName = Trim(b.SalonName), Address = Trim(b.Address)
            }));
            db.GmailStaffAliases.AddRange(rule.Staff.Select(a => new GmailStaffAlias
            {
                OrganizationId = org, ConnectionId = id, Provider = rule.Provider, EmployeeId = a.EmployeeId,
                Alias = a.Alias.Trim(), NormalizedAlias = BookingRouting.Key(a.Alias)
            }));
        }
        await db.SaveChangesAsync(ct);
        await GmailStore.StopRunsAsync(db, org, id, clock.GetUtcNow(), ct);
        await GmailConnectionChanges.PublishAsync(db, scope.Inbox, ct);
        await tx.CommitAsync(ct);
        return OperationResult<long>.Success(edit.Version + 1);
    }
}
