using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SalonOS.Application.Gmail;
using SalonOS.Application.Gmail.ListBookings;
using SalonOS.Domain.Gmail;
using SalonOS.Infrastructure.Gmail;

namespace SalonOS.Infrastructure.Persistence.Gmail;

internal sealed class BookingReader(SalonOSDbContext db) : IBookingReader
{
    public Task<BookingMailbox[]> MailboxesAsync(InboxScope scope, CancellationToken ct) =>
        GmailStore.Mailboxes(db, scope).OrderBy(x => x.Email)
            .Select(x => new BookingMailbox(x.Id, x.BranchId, x.Email!)).ToArrayAsync(ct);

    public async Task<BookingPage?> ReadAsync(GmailLookupScope scope, Guid id, string search, MessageState? status,
        int offset, int limit, CancellationToken ct)
    {
        var inbox = scope.Inbox;
        if (!await GmailStore.Mailboxes(db, inbox).AnyAsync(x => x.Id == id && x.BranchId == inbox.BranchId, ct))
            return null;

        var messages = db.GmailMessages.FromSqlInterpolated($"""
            SELECT m.* FROM public.gmail_messages m
            WHERE m.organization_id = {inbox.OrganizationId} AND m.connection_id = {id}
              AND m.result IS NOT NULL
              AND ({search} = '' OR strpos(lower(m.result->>'Reference'), lower({search})) > 0)
            """).AsNoTracking().Where(x => x.Status == MessageState.Parsed || x.Status == MessageState.NeedsReview);
        if (status.HasValue) messages = messages.Where(x => x.Status == status.Value);
        var page = await messages.OrderByDescending(x => x.ProcessedAt).ThenByDescending(x => x.MessageId)
            .Skip(offset).Take(limit + 1).ToListAsync(ct);

        var rows = page.Take(limit).Select(x => (Message: x, Item: Parse(x.Result!))).ToArray();
        var branchIds = rows.Select(x => x.Item?.Routing?.BranchId).OfType<Guid>().Distinct().ToArray();
        var employeeIds = rows.Select(x => x.Item?.Routing?.EmployeeId).OfType<Guid>().Distinct().ToArray();
        var sourceIds = rows.Select(x => x.Item?.CustomerSourceId).OfType<Guid>().Distinct().ToArray();
        var branches = await db.Branches.Where(b => b.OrganizationId == inbox.OrganizationId &&
                (inbox.BranchId == null || b.Id == inbox.BranchId) && branchIds.Contains(b.Id))
            .ToDictionaryAsync(b => b.Id, b => b.Name, ct);
        var employees = scope.Employees && employeeIds.Length > 0
            ? await (from e in db.Employees
                     join a in db.EmployeeBranchAssignments on new { e.OrganizationId, EmployeeId = e.Id }
                         equals new { a.OrganizationId, a.EmployeeId }
                     where e.OrganizationId == inbox.OrganizationId && employeeIds.Contains(e.Id) &&
                         (inbox.BranchId == null || a.BranchId == inbox.BranchId)
                     select new { e.Id, e.FullName, a.BranchId, a.EffectiveFrom, a.EffectiveTo }).ToArrayAsync(ct)
            : [];
        string? EmployeeName(BookingCandidate? item)
        {
            if (item?.Routing is not { EmployeeId: Guid employee, BranchId: Guid branch } ||
                item.LocalStart is not DateTime visit || !branches.ContainsKey(branch)) return null;
            var day = DateOnly.FromDateTime(visit);
            return employees.FirstOrDefault(e => e.Id == employee && e.BranchId == branch &&
                e.EffectiveFrom <= day && (e.EffectiveTo == null || e.EffectiveTo >= day))?.FullName;
        }
        var sources = scope.Sources && sourceIds.Length > 0
            ? await db.CustomerSources.Where(c => c.OrganizationId == inbox.OrganizationId && sourceIds.Contains(c.Id))
                .Select(c => new { c.Id, c.Name }).ToDictionaryAsync(c => c.Id, c => c.Name, ct) : [];

        var items = rows.Select(row =>
        {
            var (message, item) = row;
            var route = item?.Routing;
            var branch = route?.BranchId is Guid b ? branches.GetValueOrDefault(b) : null;
            return new BookingRow(message.MessageId, message.Status.ToString(), message.ProcessedAt, item?.Reference,
                item?.Provider == SalonBoardMailPolicy.Code ? SalonBoardMailPolicy.Name : item?.Provider,
                item?.CustomerSourceId is Guid s ? sources.GetValueOrDefault(s) : null,
                item?.StoreId, item?.SalonName, item?.Address, branch, item?.Employee, item?.NoPreference == true,
                EmployeeName(item),
                item?.LocalStart, item?.DurationMinutes, item?.Service, item?.Quoted, item?.Points, item?.Expected,
                route?.Reason);
        }).ToArray();
        return new(items, page.Count > limit);
    }

    private static BookingCandidate? Parse(string result)
    {
        try { return JsonSerializer.Deserialize<BookingCandidate>(result); }
        catch (JsonException) { return null; }
    }
}
