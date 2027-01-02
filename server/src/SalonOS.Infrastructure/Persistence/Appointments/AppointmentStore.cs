using System.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SalonOS.Application.Abstractions.Appointments;
using SalonOS.Application.Appointments;
using SalonOS.Application.Common;
using SalonOS.Domain.Appointments;
using SalonOS.Infrastructure.Persistence.Entities.Appointments;

namespace SalonOS.Infrastructure.Persistence.Appointments;

public sealed class AppointmentStore(SalonOSDbContext db) : IAppointmentStore
{
    public async Task<TimeZoneInfo?> GetBranchTimeZoneAsync(Guid organizationId, Guid branchId, CancellationToken ct)
    {
        var zoneId = await db.Branches.AsNoTracking()
            .Where(b => b.OrganizationId == organizationId && b.Id == branchId)
            .Select(b => b.TimeZone)
            .SingleOrDefaultAsync(ct);
        if (zoneId is null)
            return null;

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(zoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            return null;
        }
        catch (InvalidTimeZoneException)
        {
            return null;
        }
    }

    public async Task<IReadOnlyList<AppointmentClusterItem>> LoadOverlapClusterReadOnlyAsync(
        Guid organizationId,
        Guid branchId,
        DateTimeOffset startUtc,
        DateTimeOffset cleanupEndUtc,
        CancellationToken ct)
    {
        await using var snapshot = db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct)
            : null;
        var items = await LoadClusterInternalAsync(organizationId, branchId, startUtc, cleanupEndUtc, ct);
        if (snapshot is not null)
            await snapshot.CommitAsync(ct);
        return items;
    }

    public async Task<IReadOnlyList<AppointmentEmployeeOption>> GetEmployeeOptionsAsync(
        Guid organizationId,
        Guid[] employeeIds,
        CancellationToken ct)
    {
        if (employeeIds.Length == 0)
            return Array.Empty<AppointmentEmployeeOption>();

        return await db.Employees.AsNoTracking()
            .Where(e => e.OrganizationId == organizationId && employeeIds.Contains(e.Id))
            .OrderBy(e => e.FullName)
            .ThenBy(e => e.Id)
            .Select(e => new AppointmentEmployeeOption(e.Id, e.EmployeeCode, e.FullName))
            .ToArrayAsync(ct);
    }

    public async Task<AppointmentView?> GetByIdAsync(
        Guid organizationId,
        Guid branchId,
        Guid appointmentId,
        Guid? ownMemberId,
        CancellationToken ct)
    {
        var query = db.Appointments.AsNoTracking()
            .Where(a => a.OrganizationId == organizationId && a.BranchId == branchId && a.Id == appointmentId);

        if (ownMemberId.HasValue)
        {
            query = query.Where(a =>
                a.EmployeeId != null &&
                db.Employees.Any(e =>
                    e.OrganizationId == organizationId &&
                    e.Id == a.EmployeeId &&
                    e.MemberId == ownMemberId.Value));
        }

        var entity = await query.SingleOrDefaultAsync(ct);
        return entity is null ? null : (await BuildViewAsync(entity, ct)) with { BookingSourceId = entity.BookingSourceId };
    }

    public async Task<PagedAppointmentsResult> ListAsync(
        Guid organizationId,
        Guid branchId,
        AppointmentListFilter filter,
        Guid? ownMemberId,
        int page,
        int pageSize,
        TimeZoneInfo branchTimeZone,
        CancellationToken ct)
    {
        var query = BuildFilteredQuery(organizationId, branchId, filter, ownMemberId);
        var totalCount = await query.CountAsync(ct);
        if (totalCount == 0)
            return new PagedAppointmentsResult([], page, pageSize, 0, branchTimeZone.Id);

        var rows = await query
            .OrderBy(a => a.StartAt)
            .ThenBy(a => a.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToArrayAsync(ct);

        var summaries = await ProjectSummariesAsync(organizationId, branchId, rows, branchTimeZone, ct);
        return new PagedAppointmentsResult(summaries, page, pageSize, totalCount, branchTimeZone.Id);
    }

    public async Task<CalendarAppointmentsResult> ListCalendarAsync(
        Guid organizationId,
        Guid branchId,
        AppointmentListFilter filter,
        Guid? ownMemberId,
        TimeZoneInfo branchTimeZone,
        CancellationToken ct)
    {
        var rows = await BuildFilteredQuery(organizationId, branchId, filter, ownMemberId)
            .OrderBy(a => a.StartAt)
            .ThenBy(a => a.Id)
            .ToArrayAsync(ct);

        var summaries = await ProjectSummariesAsync(organizationId, branchId, rows, branchTimeZone, ct);
        return new CalendarAppointmentsResult(summaries, branchTimeZone.Id);
    }

    public async Task<IReadOnlyList<AppointmentSummary>> ListUnassignedAsync(
        Guid organizationId,
        Guid branchId,
        DateTimeOffset? windowStartUtc,
        DateTimeOffset? windowEndUtc,
        TimeZoneInfo branchTimeZone,
        CancellationToken ct)
    {
        var query = db.Appointments.AsNoTracking()
            .Where(a =>
                a.OrganizationId == organizationId &&
                a.BranchId == branchId &&
                a.Status == AppointmentStatus.PendingAssignment);

        if (windowStartUtc.HasValue && windowEndUtc.HasValue)
        {
            var start = windowStartUtc.Value;
            var end = windowEndUtc.Value;
            query = query.Where(a => a.StartAt < end && a.ServiceEndAt > start);
        }

        var rows = await query
            .OrderBy(a => a.StartAt)
            .ThenBy(a => a.Id)
            .ToArrayAsync(ct);

        return await ProjectSummariesAsync(organizationId, branchId, rows, branchTimeZone, ct);
    }

    private IQueryable<AppointmentEntity> BuildFilteredQuery(
        Guid organizationId,
        Guid branchId,
        AppointmentListFilter filter,
        Guid? ownMemberId)
    {
        var query = db.Appointments.AsNoTracking()
            .Where(a =>
                a.OrganizationId == organizationId &&
                a.BranchId == branchId &&
                a.StartAt < filter.WindowEndUtc &&
                a.ServiceEndAt > filter.WindowStartUtc);

        if (ownMemberId.HasValue)
        {
            var memberId = ownMemberId.Value;
            query = query.Where(a =>
                a.EmployeeId != null &&
                db.Employees.Any(e =>
                    e.OrganizationId == organizationId &&
                    e.Id == a.EmployeeId &&
                    e.MemberId == memberId));
        }
        else if (filter.UnassignedOnly)
        {
            query = query.Where(a => a.EmployeeId == null);
        }
        else if (filter.EmployeeId.HasValue)
        {
            var employeeId = filter.EmployeeId.Value;
            query = query.Where(a => a.EmployeeId == employeeId);
        }

        if (filter.Statuses is { Length: > 0 } statuses)
        {
            query = query.Where(a => statuses.Contains(a.Status));
        }
        else if (!filter.IncludeCancelled)
        {
            query = query.Where(a => a.Status != AppointmentStatus.Cancelled);
        }

        return query;
    }

    private async Task<IReadOnlyList<AppointmentSummary>> ProjectSummariesAsync(
        Guid organizationId,
        Guid branchId,
        AppointmentEntity[] rows,
        TimeZoneInfo zone,
        CancellationToken ct)
    {
        if (rows.Length == 0)
            return Array.Empty<AppointmentSummary>();

        var appointmentIds = rows.Select(r => r.Id).ToArray();
        var customerIds = rows.Select(r => r.CustomerId).Distinct().ToArray();
        var employeeIds = rows.Where(r => r.EmployeeId.HasValue).Select(r => r.EmployeeId!.Value).Distinct().ToArray();

        var customers = await db.Customers.AsNoTracking()
            .Where(c => c.OrganizationId == organizationId && c.BranchId == branchId && customerIds.Contains(c.Id))
            .Select(c => new { c.Id, c.Code, c.FullName })
            .ToDictionaryAsync(c => c.Id, ct);

        var employees = employeeIds.Length > 0
            ? await db.Employees.AsNoTracking()
                .Where(e => e.OrganizationId == organizationId && employeeIds.Contains(e.Id))
                .Select(e => new EmployeeLookup(e.Id, e.EmployeeCode, e.FullName))
                .ToDictionaryAsync(e => e.Id, ct)
            : new Dictionary<Guid, EmployeeLookup>();

        var serviceRows = await (
            from link in db.AppointmentServices.AsNoTracking()
            join svc in db.Services.AsNoTracking()
                on new { link.OrganizationId, Id = link.ServiceId } equals new { svc.OrganizationId, svc.Id }
            where link.OrganizationId == organizationId &&
                  link.BranchId == branchId &&
                  appointmentIds.Contains(link.AppointmentId)
            orderby link.SortOrder
            select new { link.AppointmentId, svc.Id, svc.Name }
        ).ToArrayAsync(ct);

        var servicesByAppointment = serviceRows
            .GroupBy(s => s.AppointmentId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<AppointmentServiceSummary>)g.Select(x => new AppointmentServiceSummary(x.Id, x.Name)).ToArray());

        return rows.Select(a =>
        {
            var customer = customers.GetValueOrDefault(a.CustomerId);
            var employee = a.EmployeeId.HasValue ? employees.GetValueOrDefault(a.EmployeeId.Value) : null;
            return new AppointmentSummary(
                a.Id,
                a.CustomerId,
                customer is null ? "" : customer.Code.ToString(System.Globalization.CultureInfo.InvariantCulture),
                customer?.FullName ?? "",
                a.EmployeeId,
                employee?.EmployeeCode,
                employee?.FullName,
                a.Status,
                a.StartAt,
                a.ServiceEndAt,
                a.CleanupEndAt,
                FormatLocal(a.StartAt, zone),
                FormatLocal(a.ServiceEndAt, zone),
                FormatLocal(a.CleanupEndAt, zone),
                a.DurationMinutes,
                a.CleanupMinutes,
                servicesByAppointment.GetValueOrDefault(a.Id) ?? Array.Empty<AppointmentServiceSummary>(),
                a.Notes,
                a.Version);
        }).ToArray();
    }

    private sealed record EmployeeLookup(Guid Id, string EmployeeCode, string FullName);

    private static string FormatLocal(DateTimeOffset utc, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTime(utc, zone).DateTime.ToString("yyyy-MM-dd'T'HH:mm", System.Globalization.CultureInfo.InvariantCulture);

    public async Task<OperationResult<T>> ExecuteBranchLockedAsync<T>(
        Guid organizationId,
        Guid branchId,
        Func<IAppointmentTransaction, Task<OperationResult<T>>> work,
        CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        try
        {
            var lockKey = $"appointments:{organizationId:N}:{branchId:N}";
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock(hashtextextended({lockKey}, 0))",
                ct);

            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO public.branch_booking_settings (organization_id, branch_id)
                VALUES ({organizationId}, {branchId})
                ON CONFLICT DO NOTHING
                """, ct);

            await db.Database.ExecuteSqlInterpolatedAsync($"""
                SELECT 1
                FROM public.branch_booking_settings
                WHERE organization_id = {organizationId} AND branch_id = {branchId}
                FOR SHARE
                """, ct);

            var transactionScope = new AppointmentTransaction(this, db);
            var result = await work(transactionScope);
            if (result.IsSuccess)
            {
                await tx.CommitAsync(ct);
            }
            else
            {
                await tx.RollbackAsync(ct);
            }

            return result;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg &&
                                           pg.SqlState == PostgresErrorCodes.ExclusionViolation)
        {
            await tx.RollbackAsync(ct);
            return OperationResult<T>.Failure(AppointmentErrors.SlotUnavailable);
        }
        catch (PostgresException pg) when (pg.SqlState == PostgresErrorCodes.ExclusionViolation)
        {
            await tx.RollbackAsync(ct);
            return OperationResult<T>.Failure(AppointmentErrors.SlotUnavailable);
        }
    }

    internal async Task<IReadOnlyList<AppointmentClusterItem>> LoadClusterInternalAsync(
        Guid organizationId,
        Guid branchId,
        DateTimeOffset startUtc,
        DateTimeOffset cleanupEndUtc,
        CancellationToken ct)
    {
        var minStart = startUtc;
        var maxEnd = cleanupEndUtc;
        var found = new Dictionary<Guid, (Guid? EmployeeId, DateTimeOffset StartAt, DateTimeOffset CleanupEndAt, int DurationMinutes)>();

        while (true)
        {
            var batch = await db.Appointments.AsNoTracking()
                .Where(a =>
                    a.OrganizationId == organizationId &&
                    a.BranchId == branchId &&
                    a.Status != AppointmentStatus.Cancelled &&
                    a.StartAt < maxEnd &&
                    a.CleanupEndAt > minStart)
                .Select(a => new { a.Id, a.EmployeeId, a.StartAt, a.CleanupEndAt, a.DurationMinutes })
                .ToArrayAsync(ct);

            var expanded = false;
            foreach (var row in batch)
            {
                if (!found.TryAdd(row.Id, (row.EmployeeId, row.StartAt, row.CleanupEndAt, row.DurationMinutes)))
                    continue;
                if (row.StartAt < minStart)
                {
                    minStart = row.StartAt;
                    expanded = true;
                }
                if (row.CleanupEndAt > maxEnd)
                {
                    maxEnd = row.CleanupEndAt;
                    expanded = true;
                }
            }

            if (!expanded)
                break;
        }

        if (found.Count == 0)
            return Array.Empty<AppointmentClusterItem>();

        var ids = found.Keys.ToArray();
        var servicesByAppointment = (await db.AppointmentServices.AsNoTracking()
            .Where(s => s.OrganizationId == organizationId && s.BranchId == branchId && ids.Contains(s.AppointmentId))
            .OrderBy(s => s.SortOrder)
            .Select(s => new { s.AppointmentId, s.ServiceId })
            .ToArrayAsync(ct))
            .ToLookup(s => s.AppointmentId, s => s.ServiceId);

        return found.Select(pair => new AppointmentClusterItem(
            pair.Key,
            pair.Value.EmployeeId,
            pair.Value.StartAt,
            pair.Value.CleanupEndAt,
            pair.Value.DurationMinutes,
            servicesByAppointment[pair.Key].ToArray())).ToArray();
    }

    internal async Task<AppointmentView> BuildViewAsync(AppointmentEntity entity, CancellationToken ct)
    {
        var serviceRows = await (
            from link in db.AppointmentServices.AsNoTracking()
            join svc in db.Services.AsNoTracking()
                on new { link.OrganizationId, Id = link.ServiceId } equals new { svc.OrganizationId, svc.Id }
            where link.OrganizationId == entity.OrganizationId &&
                  link.BranchId == entity.BranchId &&
                  link.AppointmentId == entity.Id
            orderby link.SortOrder
            select new AppointmentServiceSummary(svc.Id, svc.Name)
        ).ToArrayAsync(ct);

        var serviceIds = serviceRows.Select(s => s.Id).ToArray();

        var customer = await db.Customers.AsNoTracking()
            .Where(c => c.OrganizationId == entity.OrganizationId && c.BranchId == entity.BranchId && c.Id == entity.CustomerId)
            .Select(c => new { c.Code, c.FullName })
            .SingleOrDefaultAsync(ct);

        var employee = entity.EmployeeId.HasValue
            ? await db.Employees.AsNoTracking()
                .Where(e => e.OrganizationId == entity.OrganizationId && e.Id == entity.EmployeeId.Value)
                .Select(e => new { e.EmployeeCode, e.FullName })
                .SingleOrDefaultAsync(ct)
            : null;

        var zone = await GetBranchTimeZoneAsync(entity.OrganizationId, entity.BranchId, ct);

        var history = await db.AppointmentHistory.AsNoTracking()
            .Where(h => h.OrganizationId == entity.OrganizationId && h.BranchId == entity.BranchId && h.AppointmentId == entity.Id)
            .OrderBy(h => h.OccurredAt)
            .ThenBy(h => h.Id)
            .Select(h => new AppointmentHistoryEntry(
                h.Id,
                h.EventType,
                h.ActorMemberId,
                h.OccurredAt,
                h.Reason,
                h.PreviousStatus,
                h.NewStatus,
                h.PreviousEmployeeId,
                h.NewEmployeeId,
                h.PreviousStartAt,
                h.NewStartAt))
            .ToArrayAsync(ct);

        return new AppointmentView(
            entity.Id,
            entity.OrganizationId,
            entity.BranchId,
            entity.CustomerId,
            entity.EmployeeId,
            entity.Status,
            entity.StartAt,
            entity.ServiceEndAt,
            entity.CleanupEndAt,
            entity.DurationMinutes,
            entity.CleanupMinutes,
            entity.Notes,
            entity.RequestId,
            entity.CreatedByMemberId,
            entity.CreatedAt,
            entity.UpdatedAt,
            entity.Version,
            serviceIds,
            history,
            customer is null ? "" : customer.Code.ToString(System.Globalization.CultureInfo.InvariantCulture),
            customer?.FullName ?? "",
            employee?.EmployeeCode,
            employee?.FullName,
            serviceRows,
            zone is null ? "" : FormatLocal(entity.StartAt, zone),
            zone is null ? "" : FormatLocal(entity.ServiceEndAt, zone),
            zone is null ? "" : FormatLocal(entity.CleanupEndAt, zone),
            zone?.Id ?? "");
    }

    private sealed class AppointmentTransaction(AppointmentStore owner, SalonOSDbContext db) : IAppointmentTransaction
    {
        public async Task<AppointmentView?> FindByRequestIdAsync(Guid organizationId, Guid branchId, Guid requestId, CancellationToken ct)
        {
            var entity = await db.Appointments.AsNoTracking()
                .SingleOrDefaultAsync(a =>
                    a.OrganizationId == organizationId &&
                    a.BranchId == branchId &&
                    a.RequestId == requestId, ct);
            return entity is null ? null : await owner.BuildViewAsync(entity, ct);
        }

        public async Task<AppointmentRecord?> GetForUpdateAsync(Guid organizationId, Guid branchId, Guid appointmentId, CancellationToken ct)
        {
            var entity = await db.Appointments.FromSqlInterpolated($"""
                SELECT * FROM public.appointments
                WHERE organization_id = {organizationId} AND branch_id = {branchId} AND id = {appointmentId}
                FOR UPDATE
                """).AsNoTracking().SingleOrDefaultAsync(ct);
            if (entity is null)
                return null;

            var serviceIds = await db.AppointmentServices.AsNoTracking()
                .Where(s => s.OrganizationId == organizationId && s.BranchId == branchId && s.AppointmentId == appointmentId)
                .OrderBy(s => s.SortOrder)
                .Select(s => s.ServiceId)
                .ToArrayAsync(ct);

            return new AppointmentRecord(
                entity.Id,
                entity.OrganizationId,
                entity.BranchId,
                entity.CustomerId,
                entity.EmployeeId,
                entity.Status,
                entity.StartAt,
                entity.ServiceEndAt,
                entity.CleanupEndAt,
                entity.DurationMinutes,
                entity.CleanupMinutes,
                entity.Notes,
                entity.RequestId,
                entity.CreatedByMemberId,
                entity.CreatedAt,
                entity.UpdatedAt,
                entity.Version,
                serviceIds,
                await db.WorkSubmissions.Where(w => w.OrganizationId == organizationId
                    && w.BranchId == branchId && w.AppointmentId == appointmentId)
                    .MaxAsync(w => (long?)w.Revision, ct));
        }

        public Task<IReadOnlyList<AppointmentClusterItem>> LoadOverlapClusterAsync(
            Guid organizationId,
            Guid branchId,
            DateTimeOffset startUtc,
            DateTimeOffset cleanupEndUtc,
            CancellationToken ct) =>
            owner.LoadClusterInternalAsync(organizationId, branchId, startUtc, cleanupEndUtc, ct);

        public async Task<OperationResult<AppointmentView>> InsertAsync(
            AppointmentInsert a,
            AppointmentHistoryInsert h,
            CancellationToken ct)
        {
            if (a.BookingSourceId is Guid sourceId)
            {
                var active = await db.Database.SqlQuery<Guid>($"""
                    SELECT id AS "Value" FROM public.customer_sources
                    WHERE organization_id = {a.OrganizationId} AND id = {sourceId} AND is_active FOR SHARE
                    """).ToListAsync(ct);
                if (active.Count == 0)
                    return OperationResult<AppointmentView>.Failure(AppointmentErrors.SourceUnavailable);
            }

            var entity = new AppointmentEntity
            {
                OrganizationId = a.OrganizationId,
                BranchId = a.BranchId,
                Id = a.Id,
                CustomerId = a.CustomerId,
                BookingSourceId = a.BookingSourceId,
                EmployeeId = a.EmployeeId,
                Status = a.Status,
                StartAt = a.StartAt,
                ServiceEndAt = a.ServiceEndAt,
                CleanupEndAt = a.CleanupEndAt,
                DurationMinutes = a.DurationMinutes,
                CleanupMinutes = a.CleanupMinutes,
                Notes = a.Notes,
                RequestId = a.RequestId,
                CreatedByMemberId = a.CreatedByMemberId,
                CreatedAt = a.Now,
                UpdatedAt = a.Now,
                Version = 1
            };

            db.Appointments.Add(entity);
            for (var i = 0; i < a.ServiceIds.Length; i++)
            {
                db.AppointmentServices.Add(new AppointmentServiceEntity
                {
                    OrganizationId = a.OrganizationId,
                    BranchId = a.BranchId,
                    AppointmentId = a.Id,
                    ServiceId = a.ServiceIds[i],
                    SortOrder = i
                });
            }

            db.AppointmentHistory.Add(MapHistory(h));
            await db.SaveChangesAsync(ct);
            db.ChangeTracker.Clear();

            return OperationResult<AppointmentView>.Success(await owner.BuildViewAsync(entity, ct));
        }

        public async Task<OperationResult<AppointmentView>> UpdateAsync(
            AppointmentUpdate u,
            AppointmentHistoryInsert h,
            CancellationToken ct)
        {
            var updated = await db.Appointments
                .Where(a =>
                    a.OrganizationId == u.OrganizationId &&
                    a.BranchId == u.BranchId &&
                    a.Id == u.Id &&
                    a.Version == u.ExpectedVersion)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(a => a.EmployeeId, u.EmployeeId)
                    .SetProperty(a => a.Status, u.Status)
                    .SetProperty(a => a.StartAt, u.StartAt)
                    .SetProperty(a => a.ServiceEndAt, u.ServiceEndAt)
                    .SetProperty(a => a.CleanupEndAt, u.CleanupEndAt)
                    .SetProperty(a => a.DurationMinutes, u.DurationMinutes)
                    .SetProperty(a => a.CleanupMinutes, u.CleanupMinutes)
                    .SetProperty(a => a.UpdatedAt, u.Now)
                    .SetProperty(a => a.Version, a => a.Version + 1), ct);

            if (updated != 1)
                return OperationResult<AppointmentView>.Failure(AppointmentErrors.StaleVersion);

            if (u.ReplaceServiceIds is not null)
            {
                await db.AppointmentServices
                    .Where(s =>
                        s.OrganizationId == u.OrganizationId &&
                        s.BranchId == u.BranchId &&
                        s.AppointmentId == u.Id)
                    .ExecuteDeleteAsync(ct);

                for (var i = 0; i < u.ReplaceServiceIds.Length; i++)
                {
                    db.AppointmentServices.Add(new AppointmentServiceEntity
                    {
                        OrganizationId = u.OrganizationId,
                        BranchId = u.BranchId,
                        AppointmentId = u.Id,
                        ServiceId = u.ReplaceServiceIds[i],
                        SortOrder = i
                    });
                }
            }

            db.AppointmentHistory.Add(MapHistory(h));
            await db.SaveChangesAsync(ct);
            db.ChangeTracker.Clear();

            var refreshed = await db.Appointments.AsNoTracking()
                .SingleAsync(a => a.OrganizationId == u.OrganizationId && a.BranchId == u.BranchId && a.Id == u.Id, ct);

            return OperationResult<AppointmentView>.Success(await owner.BuildViewAsync(refreshed, ct));
        }

        private static AppointmentHistoryEntity MapHistory(AppointmentHistoryInsert h) => new()
        {
            OrganizationId = h.OrganizationId,
            BranchId = h.BranchId,
            Id = h.Id,
            AppointmentId = h.AppointmentId,
            EventType = h.EventType,
            ActorMemberId = h.ActorMemberId,
            OccurredAt = h.OccurredAt,
            Reason = h.Reason,
            PreviousStatus = h.PreviousStatus,
            NewStatus = h.NewStatus,
            PreviousEmployeeId = h.PreviousEmployeeId,
            NewEmployeeId = h.NewEmployeeId,
            PreviousStartAt = h.PreviousStartAt,
            NewStartAt = h.NewStartAt
        };
    }
}
