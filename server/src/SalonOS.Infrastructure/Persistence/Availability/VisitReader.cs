using System.Data;
using Microsoft.EntityFrameworkCore;
using SalonOS.Application.Availability;
using SalonOS.Application.Availability.CheckVisit;
using SalonOS.Domain.Services;

namespace SalonOS.Infrastructure.Persistence.Availability;

public sealed class VisitReader(SalonOSDbContext db, IScheduleStore schedules) : IVisitReader
{
    public async Task<VisitData?> LoadAsync(VisitInput input, CancellationToken ct)
    {
        await using var snapshot = db.Database.CurrentTransaction == null
            ? await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct) : null;
        var (org, branch, local, ids, named) = input;
        var day = DateOnly.FromDateTime(local);
        var zone = await db.Branches.Where(x => x.OrganizationId == org && x.Id == branch)
            .Select(x => x.TimeZone).SingleOrDefaultAsync(ct);
        if (zone == null) return null;
        var lines = await (from b in db.BranchServices
            join s in db.Services on new { b.OrganizationId, Id = b.ServiceId } equals new { s.OrganizationId, s.Id }
            where b.OrganizationId == org && b.BranchId == branch && b.Enabled && s.IsActive && ids.Contains(s.Id)
            select new OfferingTime(s.DefaultMinutes, b.DurationMinutes, b.BufferMinutes)).ToArrayAsync(ct);
        if (lines.Length != ids.Length) return null;
        var organizationBuffer = await db.OrganizationBookingSettings.Where(x => x.OrganizationId == org)
            .Select(x => x.BufferMinutes).SingleOrDefaultAsync(ct);
        var branchBuffer = await db.BranchBookingSettings.Where(x => x.OrganizationId == org && x.BranchId == branch)
            .Select(x => x.BufferMinutes).SingleOrDefaultAsync(ct);
        var skills = (await db.EmployeeServices.AsNoTracking().Where(x => x.OrganizationId == org && x.BranchId == branch &&
            ids.Contains(x.ServiceId) && (named == null || x.EmployeeId == named)).ToArrayAsync(ct))
            .ToLookup(x => x.EmployeeId, x => x.ServiceId);
        var schedule = await schedules.ReadAsync(org, branch, day, null, ct, singleDay: true);
        var staff = schedule.Rows.Where(row => named == null || named == row.EmployeeId).Select(row =>
            new VisitStaff(row.EmployeeId, skills[row.EmployeeId].ToArray(),
                row.Week.SingleOrDefault(w => w.Weekday == day.DayOfWeek)?.Periods ?? [],
                row.Exceptions.SingleOrDefault(x => x.Day == day)?.Periods)).ToArray();
        if (snapshot != null) await snapshot.CommitAsync(ct);
        return new(TimeZoneInfo.FindSystemTimeZoneById(zone), lines, branchBuffer, organizationBuffer, staff);
    }
}
