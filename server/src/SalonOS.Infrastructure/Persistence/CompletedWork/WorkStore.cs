using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SalonOS.Application.Abstractions.Appointments;
using SalonOS.Application.Abstractions.CompletedWork;
using SalonOS.Application.Appointments;
using SalonOS.Application.Common;
using SalonOS.Application.CompletedWork;
using SalonOS.Domain.CompletedWork;
using SalonOS.Infrastructure.Persistence.Entities.Appointments;
using SalonOS.Infrastructure.Persistence.Entities.CompletedWork;
using static SalonOS.Domain.CompletedWork.WorkAmounts;

namespace SalonOS.Infrastructure.Persistence.CompletedWork;

public sealed class WorkStore(SalonOSDbContext db, TimeProvider clock) : IWorkStore
{
    private IQueryable<AppointmentEntity> Visits(WorkKey key, Guid? memberId = null)
    {
        var visits = db.Appointments.Where(a => a.OrganizationId == key.OrganizationId
            && a.BranchId == key.BranchId && a.Id == key.AppointmentId);
        return memberId is null ? visits : visits.Where(a => db.Employees.Any(e =>
            e.OrganizationId == a.OrganizationId && e.Id == a.EmployeeId && e.MemberId == memberId));
    }

    public Task<bool> IsAssignedAsync(WorkKey key, Guid memberId, CancellationToken ct) =>
        Visits(key, memberId).AnyAsync(ct);

    private IQueryable<WorkSubmissionEntity> Revisions(WorkKey key) =>
        db.WorkSubmissions.AsNoTracking().Where(w => w.OrganizationId == key.OrganizationId
            && w.BranchId == key.BranchId && w.AppointmentId == key.AppointmentId);

    private IQueryable<WorkPaymentEntity> Payments(WorkKey key) =>
        db.WorkPayments.AsNoTracking().Where(p => p.OrganizationId == key.OrganizationId
            && p.BranchId == key.BranchId && p.AppointmentId == key.AppointmentId);

    public Task<SavedRequest?> FindRequestAsync(WorkKey key, Guid requestId, CancellationToken ct) =>
        db.WorkSubmissions.Where(w => w.OrganizationId == key.OrganizationId && w.BranchId == key.BranchId
            && w.RequestId == requestId).Select(w => new SavedRequest(w.RequestIdentity, w.Revision)).SingleOrDefaultAsync(ct);

    public async Task<IReadOnlyList<WorkRevision>?> ReadAsync(WorkKey key, Guid? ownMemberId, bool history, CancellationToken ct)
    {
        var visits = Visits(key, ownMemberId);
        if (!await visits.AnyAsync(ct)) return null;
        var query = Revisions(key).Where(w => visits.Any(a => a.Id == w.AppointmentId)).OrderByDescending(w => w.Revision);
        var rows = await (history ? query : query.Take(1)).ToListAsync(ct);
        if (rows.Count == 0) return [];
        var lines = Payments(key);
        if (!history) lines = lines.Where(p => p.Revision == rows[0].Revision);
        var grouped = (await lines.OrderBy(p => p.SortOrder).ToListAsync(ct)).ToLookup(p => p.Revision);
        return rows.Select(row => View(row, grouped[row.Revision])).ToArray();
    }

    private static WorkRevision View(WorkSubmissionEntity row, IEnumerable<WorkPaymentEntity> lines)
    {
        var totals = Calculate(lines.Select(x => x.Amount).ToArray(), row.Points, row.Discount)
            ?? throw new InvalidOperationException("Invalid persisted work amounts.");
        return new(row.Revision, row.AppointmentVersion, row.EmployeeId, row.ActorMemberId,
            row.SubmittedAt, row.StartAt, row.ServiceEndAt, row.Currency, Format(row.Points), Format(row.Discount), row.Notes,
            new(row.SourceId, row.SourceName, Format(row.SourceFixedFee), row.SourceCurrency, Format(row.SourcePercentage)),
            lines.Select(p => new PaidLine(p.MethodId, p.MethodName, Format(p.MethodPercentage), Format(p.Amount))).ToArray(),
            Format(totals.Paid), Format(totals.SampleGross));
    }

    public async Task<OperationResult<WorkReceipt>> AppendAsync(
        WorkKey key, Guid actor, WorkInput input, WorkRequest request, CancellationToken ct)
    {
        var visit = await Visits(key).SingleAsync(ct);
        var previous = input.ExpectedRevision is long revision
            ? await Revisions(key).SingleAsync(w => w.Revision == revision, ct) : null;
        if (previous is not null && previous.Currency != input.Currency)
            return OperationResult<WorkReceipt>.Failure(WorkErrors.Currency);

        var source = await SourceAsync(key, input.BookingSourceId, previous, ct);
        if (source is null) return OperationResult<WorkReceipt>.Failure(AppointmentErrors.SourceUnavailable);

        var next = (input.ExpectedRevision ?? 0) + 1;
        var lines = await LinesAsync(key, next, input.Payments, ct);
        if (lines is null) return OperationResult<WorkReceipt>.Failure(WorkErrors.Method);

        var now = clock.GetUtcNow();
        if (visit.BookingSourceId != input.BookingSourceId)
        {
            visit.BookingSourceId = input.BookingSourceId;
            visit.Version++;
            visit.UpdatedAt = now;
        }
        db.WorkSubmissions.Add(new WorkSubmissionEntity
        {
            OrganizationId = key.OrganizationId, BranchId = key.BranchId, AppointmentId = key.AppointmentId,
            AppointmentVersion = visit.Version, EmployeeId = visit.EmployeeId!.Value, ActorMemberId = actor,
            StartAt = visit.StartAt, ServiceEndAt = visit.ServiceEndAt, SubmittedAt = now, Revision = next,
            RequestId = request.RequestId, RequestIdentity = request.Identity, Currency = input.Currency,
            Points = decimal.Parse(input.Points, CultureInfo.InvariantCulture),
            Discount = decimal.Parse(input.Discount, CultureInfo.InvariantCulture), Notes = input.Notes,
            SourceId = input.BookingSourceId, SourceName = source.Name, SourceFixedFee = source.FixedFee,
            SourcePercentage = source.Percentage, SourceCurrency = source.Currency
        });
        db.WorkPayments.AddRange(lines);
        await db.SaveChangesAsync(ct);
        return OperationResult<WorkReceipt>.Success(new(next));
    }

    private sealed record SourceSnapshot(string Name, decimal FixedFee, decimal Percentage, string? Currency);

    private async Task<SourceSnapshot?> SourceAsync(WorkKey key, Guid id, WorkSubmissionEntity? previous, CancellationToken ct)
    {
        if (previous?.SourceId == id)
            return new(previous.SourceName, previous.SourceFixedFee, previous.SourcePercentage, previous.SourceCurrency);
        return await db.CustomerSources.FromSqlInterpolated($"""
            SELECT * FROM public.customer_sources
            WHERE organization_id = {key.OrganizationId} AND id = {id} AND is_active FOR SHARE
            """).AsNoTracking().Select(s => new SourceSnapshot(s.Name, s.FixedFee, s.Percentage, s.Currency))
            .SingleOrDefaultAsync(ct);
    }

    private async Task<WorkPaymentEntity[]?> LinesAsync(
        WorkKey key, long next, IReadOnlyList<WorkLineInput> inputs, CancellationToken ct)
    {
        var terms = new Dictionary<Guid, (string Name, decimal Percentage)>();
        if (next > 1)
        {
            var prior = await Payments(key).Where(p => p.Revision == next - 1).ToListAsync(ct);
            foreach (var p in prior) terms[p.MethodId] = (p.MethodName, p.MethodPercentage);
        }
        var missing = inputs.Select(x => x.MethodId).Except(terms.Keys).ToArray();
        if (missing.Length > 0)
        {
            var methods = await db.PaymentMethods.FromSqlInterpolated($"""
                SELECT * FROM public.payment_methods
                WHERE organization_id = {key.OrganizationId} AND id = ANY({missing}) AND is_active ORDER BY id FOR SHARE
                """).AsNoTracking().ToListAsync(ct);
            if (methods.Count != missing.Length) return null;
            foreach (var m in methods) terms[m.Id] = (m.Name, m.Percentage);
        }
        return inputs.Select((line, index) => new WorkPaymentEntity
        {
            OrganizationId = key.OrganizationId, BranchId = key.BranchId, AppointmentId = key.AppointmentId,
            Revision = next, SortOrder = index, MethodId = line.MethodId, MethodName = terms[line.MethodId].Name,
            MethodPercentage = terms[line.MethodId].Percentage, Amount = decimal.Parse(line.Amount, CultureInfo.InvariantCulture)
        }).ToArray();
    }

    public async Task CopyAsync(AppointmentView visit, Guid actor, long previousRevision, WorkRequest request, CancellationToken ct)
    {
        var key = new WorkKey(visit.OrganizationId, visit.BranchId, visit.Id);
        var prior = await Revisions(key).SingleAsync(w => w.Revision == previousRevision, ct);
        var lines = await Payments(key).Where(p => p.Revision == previousRevision).ToListAsync(ct);
        db.WorkSubmissions.Add(prior with
        {
            Revision = previousRevision + 1, AppointmentVersion = visit.Version, ActorMemberId = actor,
            StartAt = visit.StartAt, ServiceEndAt = visit.ServiceEndAt, EmployeeId = visit.EmployeeId!.Value,
            RequestId = request.RequestId, RequestIdentity = request.Identity, SubmittedAt = clock.GetUtcNow()
        });
        db.WorkPayments.AddRange(lines.Select(line => line with { Revision = previousRevision + 1 }));
        await db.SaveChangesAsync(ct);
    }
}
