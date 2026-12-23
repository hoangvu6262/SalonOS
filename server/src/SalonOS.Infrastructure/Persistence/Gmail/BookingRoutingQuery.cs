using Microsoft.EntityFrameworkCore;
using SalonOS.Application.Gmail.ProcessInbox;
using SalonOS.Application.Availability.CheckVisit;
using SalonOS.Domain.Authorization;
using SalonOS.Domain.Gmail;
using SalonOS.Infrastructure.Gmail;

namespace SalonOS.Infrastructure.Persistence.Gmail;

internal sealed class BookingRoutingQuery(SalonOSDbContext db, VisitQuery visits)
{
    public Task<Guid?> SourceAsync(Guid org, Guid inbox, CancellationToken ct) =>
        (from link in db.GmailBookingSources.AsNoTracking()
         join source in db.CustomerSources on new { link.OrganizationId, Id = link.CustomerSourceId }
             equals new { source.OrganizationId, source.Id }
         where link.OrganizationId == org && link.ConnectionId == inbox && link.Enabled &&
             link.Provider == SalonBoardMailPolicy.Code && source.IsActive &&
             db.OrganizationFeatures.Any(f => f.OrganizationId == org &&
                 f.FeatureCode == FeatureCodes.Catalogs && f.IsEnabled)
         select (Guid?)source.Id).SingleOrDefaultAsync(ct);

    // Serialize a final eligibility check with catalog deactivation until the candidate commits.
    public async Task<bool> EligibleAsync(SyncJob job, CancellationToken ct)
    {
        if (job.SalonBoardSourceId is not Guid source) return false;
        var locked = await db.Database.SqlQuery<Guid>($"""
            SELECT id AS "Value" FROM public.customer_sources
            WHERE organization_id = {job.Org} AND id = {source} AND is_active FOR SHARE
            """).ToListAsync(ct);
        return locked.Count == 1 && await SourceAsync(job.Org, job.Inbox, ct) == source;
    }

    public async Task<BookingCandidate> ResolveAsync(SyncJob job, Guid? branch, BookingCandidate item, CancellationToken ct)
    {
        if ((item.Status != MessageState.Parsed && !item.CanResolveDuration) ||
            item.LocalStart == null || string.IsNullOrWhiteSpace(item.Reference))
            return item with { Status = MessageState.NeedsReview, Routing = new(null, null, "incomplete") };
        var rules = await db.GmailBranchMappings.Where(x => x.OrganizationId == job.Org &&
                x.ConnectionId == job.Inbox && x.Provider == SalonBoardMailPolicy.Code)
            .Select(x => new BranchRule(x.BranchId, x.StoreId, x.SalonName, x.Address)).ToListAsync(ct);
        var day = DateOnly.FromDateTime(item.LocalStart.Value);
        List<StaffMatch> matches = item.NoPreference || string.IsNullOrWhiteSpace(item.Employee) ||
            !await db.OrganizationFeatures.AnyAsync(f => f.OrganizationId == job.Org &&
                f.FeatureCode == FeatureCodes.Employees && f.IsEnabled, ct) ? [] : await (
            from a in db.GmailStaffAliases
            join e in db.Employees on new { a.OrganizationId, Id = a.EmployeeId } equals new { e.OrganizationId, e.Id }
            join b in db.EmployeeBranchAssignments on new { a.OrganizationId, a.EmployeeId }
                equals new { b.OrganizationId, b.EmployeeId }
            where a.OrganizationId == job.Org && a.ConnectionId == job.Inbox &&
                a.Provider == SalonBoardMailPolicy.Code && a.NormalizedAlias == BookingRouting.Key(item.Employee) &&
                e.StartDate <= day && (e.TerminationDate == null || e.TerminationDate >= day) &&
                b.EffectiveFrom <= day && (b.EffectiveTo == null || b.EffectiveTo >= day) &&
                (branch == null || b.BranchId == branch)
            select new StaffMatch(e.Id, b.BranchId, a.Alias)).ToListAsync(ct);
        var route = BookingRouting.Resolve(item, branch, rules, matches);
        if (route.BranchId is not Guid resolved)
            return item with { Status = MessageState.NeedsReview, Routing = route };
        var zoneId = await db.Branches.Where(b => b.OrganizationId == job.Org && b.Id == resolved)
            .Select(b => b.TimeZone).SingleAsync(ct);
        TimeZoneInfo zone;
        try { zone = TimeZoneInfo.FindSystemTimeZoneById(zoneId); }
        catch (Exception e) when (e is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return item with { Status = MessageState.NeedsReview, Routing = new(null, null, "invalid_time_zone") };
        }
        var local = DateTime.SpecifyKind(item.LocalStart.Value, DateTimeKind.Unspecified);
        if (zone.IsAmbiguousTime(local) || zone.IsInvalidTime(local))
            return item with { Status = MessageState.NeedsReview, Routing = new(null, null, "invalid_local_time") };
        var required = new[] { FeatureCodes.Services, FeatureCodes.Availability, FeatureCodes.Employees };
        if (await db.OrganizationFeatures.CountAsync(f => f.OrganizationId == job.Org &&
            required.Contains(f.FeatureCode) && f.IsEnabled, ct) != required.Length)
            return item with { Status = MessageState.NeedsReview, Routing = route with { Reason = "availability_disabled" } };

        var key = BookingRouting.Key(item.Service);
        var ids = await (from m in db.GmailServiceMappings
            join i in db.GmailServiceMappingItems on new { m.OrganizationId, m.ConnectionId, m.Provider, m.BranchId, m.Id }
                equals new { i.OrganizationId, i.ConnectionId, i.Provider, i.BranchId, Id = i.MappingId }
            where m.OrganizationId == job.Org && m.ConnectionId == job.Inbox && m.Provider == SalonBoardMailPolicy.Code &&
                m.BranchId == resolved && m.NormalizedLabel == key
            select i.ServiceId).ToArrayAsync(ct);
        BookingCandidate Review(string reason) => item with
        {
            Status = MessageState.NeedsReview, Routing = route with { Reason = reason }, ServiceIds = ids
        };
        if (ids.Length == 0) return Review("unmapped_service");
        var check = await visits.CheckAsync(new(job.Org, resolved, item.LocalStart.Value, ids, route.EmployeeId),
            item.DurationMinutes, ct);
        if (!check.IsSuccess) return Review(check.Error!.Code);
        var visit = check.Value!;
        var candidate = item with { ServiceIds = ids, Routing = route, StartUtc = visit.Window.StartUtc,
            ServiceEndUtc = visit.Window.ServiceEndUtc, CleanupEndUtc = visit.Window.CleanupEndUtc };
        if (visit.EmployeeIds.Length == 0)
            return candidate with { Status = MessageState.NeedsReview,
                Routing = route with { Reason = route.EmployeeId.HasValue ? "ineligible_staff" : "no_eligible_staff" } };
        return candidate with { Status = MessageState.Parsed };
    }
}
