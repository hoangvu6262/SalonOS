using Microsoft.EntityFrameworkCore;
using SalonOS.Application.Services;
using SalonOS.Application.Authorization;
using SalonOS.Application.Common;
using SalonOS.Infrastructure.Persistence.Entities.Services;

namespace SalonOS.Infrastructure.Persistence.Services;

public sealed class ServiceStore(SalonOSDbContext db, TimeProvider clock) : IServiceStore
{
    public async Task<ServiceList> ReadAsync(Guid org, Guid? branch, bool includeEmployees, CancellationToken ct)
    {
        var defaults = await db.OrganizationBookingSettings.AsNoTracking().SingleOrDefaultAsync(x => x.OrganizationId == org, ct);
        var settings = branch == null ? null : await db.BranchBookingSettings.AsNoTracking()
            .SingleOrDefaultAsync(x => x.OrganizationId == org && x.BranchId == branch, ct);
        var services = await db.Services.AsNoTracking().Where(x => x.OrganizationId == org)
            .OrderBy(x => x.Name).ThenBy(x => x.Id).ToArrayAsync(ct);
        var offerings = await db.BranchServices.AsNoTracking().Where(x => x.OrganizationId == org && x.BranchId == branch)
            .ToDictionaryAsync(x => x.ServiceId, ct);
        var employees = includeEmployees ? (await db.EmployeeServices.AsNoTracking()
            .Where(x => x.OrganizationId == org && x.BranchId == branch)
            .ToArrayAsync(ct)).ToLookup(x => x.ServiceId, x => x.EmployeeId) : null;
        var rows = services.Select(s => new ServiceRow(s.Id, s.Code, s.Name, s.DefaultMinutes, s.IsActive, s.Version,
            offerings.TryGetValue(s.Id, out var item) ? new(item.Enabled, item.DurationMinutes, item.BufferMinutes,
                employees?[s.Id].ToArray(), item.Version) : null)).ToArray();
        return new(rows, defaults?.BufferMinutes ?? 0, settings?.BufferMinutes,
            (branch.HasValue ? settings?.Version : defaults?.Version) ?? 0);
    }

    public async Task<OperationResult<ServiceRow>> SaveAsync(Guid org, Guid? id, ServiceEdit edit, CancellationToken ct)
    {
        var key = id ?? Guid.NewGuid();
        if (id == null)
        {
            db.Services.Add(new() { OrganizationId = org, Id = key, Name = edit.Name, Code = edit.Code,
                DefaultMinutes = edit.DefaultMinutes, IsActive = edit.IsActive });
            await db.SaveChangesAsync(ct);
        }
        else
        {
            var query = db.Services.Where(x => x.OrganizationId == org && x.Id == key);
            var written = await query.Where(x => x.Version == edit.ExpectedVersion).ExecuteUpdateAsync(u => u
                .SetProperty(x => x.Code, edit.Code).SetProperty(x => x.Name, edit.Name)
                .SetProperty(x => x.DefaultMinutes, edit.DefaultMinutes).SetProperty(x => x.IsActive, edit.IsActive)
                .SetProperty(x => x.Version, x => x.Version + 1), ct);
            if (written == 0) return OperationResult<ServiceRow>.Failure(
                await query.AnyAsync(ct) ? ServiceErrors.Stale : AuthorizationErrors.ResourceNotFound);
        }
        return OperationResult<ServiceRow>.Success(new(key, edit.Code, edit.Name, edit.DefaultMinutes,
            edit.IsActive, edit.ExpectedVersion + 1, null));
    }

    public async Task<OperationResult<long>> OfferAsync(Guid org, Guid branch, Guid id, OfferingEdit edit, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var service = await db.Services.FromSqlInterpolated(
            $"SELECT * FROM public.services WHERE organization_id={org} AND id={id} FOR SHARE")
            .AsNoTracking().SingleOrDefaultAsync(ct);
        if (service == null) return OperationResult<long>.Failure(AuthorizationErrors.ResourceNotFound);
        if (edit.Enabled && !service.IsActive)
            return OperationResult<long>.Failure(ServiceErrors.Invalid(nameof(edit.Enabled)));

        var written = edit.ExpectedVersion == 0
            ? await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO public.branch_services(organization_id,branch_id,service_id,enabled,duration_minutes,buffer_minutes)
                VALUES ({org},{branch},{id},{edit.Enabled},{edit.DurationMinutes},{edit.BufferMinutes})
                ON CONFLICT DO NOTHING
                """, ct)
            : await db.BranchServices.Where(x => x.OrganizationId == org && x.BranchId == branch && x.ServiceId == id &&
                x.Version == edit.ExpectedVersion).ExecuteUpdateAsync(u => u
                    .SetProperty(x => x.Enabled, edit.Enabled).SetProperty(x => x.DurationMinutes, edit.DurationMinutes)
                    .SetProperty(x => x.BufferMinutes, edit.BufferMinutes).SetProperty(x => x.Version, x => x.Version + 1), ct);
        if (written == 0) return OperationResult<long>.Failure(ServiceErrors.Stale);

        if (edit.EmployeeIds is { } ids)
        {
            var zone = await db.Branches.Where(b => b.OrganizationId == org && b.Id == branch).Select(b => b.TimeZone).SingleAsync(ct);
            var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), TimeZoneInfo.FindSystemTimeZoneById(zone)).Date);
            var count = await db.EmployeeBranchAssignments.Where(b => b.OrganizationId == org && b.BranchId == branch &&
                ids.Contains(b.EmployeeId) && b.EffectiveFrom <= today && (b.EffectiveTo == null || b.EffectiveTo >= today))
                .Select(b => b.EmployeeId).Distinct().CountAsync(ct);
            if (count != ids.Length) return OperationResult<long>.Failure(ServiceErrors.Invalid(nameof(edit.EmployeeIds)));
            await db.EmployeeServices.Where(x => x.OrganizationId == org && x.BranchId == branch && x.ServiceId == id)
                .ExecuteDeleteAsync(ct);
            db.EmployeeServices.AddRange(ids.Select(employee => new EmployeeServiceEntity
            {
                OrganizationId = org, BranchId = branch, EmployeeId = employee, ServiceId = id
            }));
            await db.SaveChangesAsync(ct);
        }
        await tx.CommitAsync(ct);
        return OperationResult<long>.Success(edit.ExpectedVersion + 1);
    }

    public async Task<OperationResult<long>> BufferAsync(Guid org, Guid? branch, BufferEdit edit, CancellationToken ct)
    {
        int written;
        if (branch.HasValue)
            written = edit.ExpectedVersion == 0
                ? await db.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT INTO public.branch_booking_settings(organization_id,branch_id,buffer_minutes)
                    VALUES ({org},{branch},{edit.BufferMinutes}) ON CONFLICT DO NOTHING
                    """, ct)
                : await db.BranchBookingSettings.Where(x => x.OrganizationId == org && x.BranchId == branch &&
                    x.Version == edit.ExpectedVersion).ExecuteUpdateAsync(u => u.SetProperty(x => x.BufferMinutes, edit.BufferMinutes)
                        .SetProperty(x => x.Version, x => x.Version + 1), ct);
        else
            written = edit.ExpectedVersion == 0
                ? await db.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT INTO public.organization_booking_settings(organization_id,buffer_minutes)
                    VALUES ({org},{edit.BufferMinutes}) ON CONFLICT DO NOTHING
                    """, ct)
                : await db.OrganizationBookingSettings.Where(x => x.OrganizationId == org && x.Version == edit.ExpectedVersion)
                    .ExecuteUpdateAsync(u => u.SetProperty(x => x.BufferMinutes, edit.BufferMinutes!.Value)
                        .SetProperty(x => x.Version, x => x.Version + 1), ct);
        return written == 1 ? OperationResult<long>.Success(edit.ExpectedVersion + 1)
            : OperationResult<long>.Failure(ServiceErrors.Stale);
    }
}
