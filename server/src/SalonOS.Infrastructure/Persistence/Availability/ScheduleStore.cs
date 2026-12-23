using Microsoft.EntityFrameworkCore;
using SalonOS.Infrastructure.Persistence.Entities.Availability;
using SalonOS.Domain.Availability;
using SalonOS.Application.Availability;
using SalonOS.Application.Common;
using SalonOS.Application.Authorization;

namespace SalonOS.Infrastructure.Persistence.Availability;

public sealed class ScheduleStore(SalonOSDbContext db) : IScheduleStore
{
    public async Task<ScheduleView> ReadAsync(Guid org, Guid branch, DateOnly weekOf, Guid? ownMember, CancellationToken ct, bool singleDay = false)
    {
        var version = await db.BranchBookingSettings.Where(s => s.OrganizationId == org && s.BranchId == branch)
            .Select(s => s.ScheduleVersion).SingleOrDefaultAsync(ct);
        var end = singleDay ? weekOf : weekOf.AddDays(6);
        var staff = await db.Employees.AsNoTracking().Where(e => e.OrganizationId == org &&
            e.StartDate <= end && (e.TerminationDate == null || e.TerminationDate >= weekOf) &&
            (ownMember == null || e.MemberId == ownMember) &&
            db.EmployeeBranchAssignments.Any(b => b.OrganizationId == org && b.EmployeeId == e.Id &&
                b.BranchId == branch && b.EffectiveFrom <= end && (b.EffectiveTo == null || b.EffectiveTo >= weekOf)))
            .OrderBy(e => e.FullName).Select(e => new { e.Id, e.FullName }).ToArrayAsync(ct);
        var ids = staff.Select(e => e.Id).ToArray();
        var hours = (await db.EmployeeWorkingHours.AsNoTracking().Where(p => p.OrganizationId == org &&
            p.BranchId == branch && ids.Contains(p.EmployeeId)).OrderBy(p => p.StartMinute).ToArrayAsync(ct)).ToLookup(p => p.EmployeeId);
        var dates = (await db.EmployeeScheduleExceptions.AsNoTracking().Where(p => p.OrganizationId == org &&
            p.BranchId == branch && ids.Contains(p.EmployeeId) && p.Day >= weekOf && p.Day <= end)
            .OrderBy(p => p.Day).ToArrayAsync(ct)).ToLookup(p => p.EmployeeId);
        var periods = (await db.EmployeeScheduleExceptionPeriods.AsNoTracking().Where(p => p.OrganizationId == org &&
            p.BranchId == branch && ids.Contains(p.EmployeeId) && p.Day >= weekOf && p.Day <= end)
            .OrderBy(p => p.StartMinute).ToArrayAsync(ct)).ToLookup(p => (p.EmployeeId, p.Day));
        return new(version, staff.Select(e => new ScheduleRow(e.Id, e.FullName,
            hours[e.Id].GroupBy(p => p.Weekday).Select(g => new WeekEdit((DayOfWeek)g.Key,
                g.Select(p => new WorkingPeriod(p.StartMinute, p.EndMinute)).ToArray())).ToArray(),
            dates[e.Id].Select(d => new DateEdit(d.Day, d.DayOff, false, periods[(e.Id, d.Day)]
                .Select(p => new WorkingPeriod(p.StartMinute, p.EndMinute)).ToArray())).ToArray())).ToArray());
    }

    public async Task<OperationResult<long>> SaveAsync(Guid org, Guid branch, Guid employee, ScheduleEdit edit, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var assigned = db.EmployeeBranchAssignments.Where(b => b.OrganizationId == org &&
            b.BranchId == branch && b.EmployeeId == employee);
        if (edit.Exception is { } date)
            assigned = assigned.Where(b => b.EffectiveFrom <= date.Day && (b.EffectiveTo == null || b.EffectiveTo >= date.Day));
        if (!await assigned.AnyAsync(ct)) return OperationResult<long>.Failure(AuthorizationErrors.ResourceNotFound);
        var written = edit.ExpectedVersion == 0
            ? await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO public.branch_booking_settings(organization_id,branch_id)
                VALUES ({org},{branch}) ON CONFLICT DO NOTHING
                """, ct)
            : await db.BranchBookingSettings.Where(s => s.OrganizationId == org && s.BranchId == branch &&
                s.ScheduleVersion == edit.ExpectedVersion).ExecuteUpdateAsync(u =>
                    u.SetProperty(s => s.ScheduleVersion, s => s.ScheduleVersion + 1), ct);
        if (written != 1) return OperationResult<long>.Failure(ScheduleErrors.Stale);

        if (edit.Exception is { } change)
        {
            var removed = await db.EmployeeScheduleExceptions.Where(x => x.OrganizationId == org && x.BranchId == branch &&
                x.EmployeeId == employee && x.Day == change.Day).ExecuteDeleteAsync(ct);
            if (change.Remove && removed == 0) return OperationResult<long>.Failure(AuthorizationErrors.ResourceNotFound);
            if (!change.Remove)
            {
                db.EmployeeScheduleExceptions.Add(new() { OrganizationId = org, BranchId = branch, EmployeeId = employee,
                    Day = change.Day, DayOff = change.DayOff });
                db.EmployeeScheduleExceptionPeriods.AddRange(change.Periods.Select(p => new EmployeeScheduleExceptionPeriodEntity
                {
                    OrganizationId = org, BranchId = branch, EmployeeId = employee, Day = change.Day,
                    StartMinute = p.Start, EndMinute = p.End
                }));
            }
        }
        else
        {
            var days = edit.Week.Select(w => (int)w.Weekday).ToArray();
            await db.EmployeeWorkingHours.Where(p => p.OrganizationId == org && p.BranchId == branch &&
                p.EmployeeId == employee && days.Contains(p.Weekday)).ExecuteDeleteAsync(ct);
            db.EmployeeWorkingHours.AddRange(edit.Week.SelectMany(w => w.Periods.Select(p => new EmployeeWorkingHoursEntity
            {
                OrganizationId = org, BranchId = branch, EmployeeId = employee, Weekday = (int)w.Weekday,
                StartMinute = p.Start, EndMinute = p.End
            })));
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return OperationResult<long>.Success(edit.ExpectedVersion + 1);
    }
}
