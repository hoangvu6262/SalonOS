using Microsoft.EntityFrameworkCore;
using Npgsql;
using SalonOS.Application.Abstractions.PayrollCodes;
using SalonOS.Application.Common;
using SalonOS.Application.PayrollCodes;
using SalonOS.Domain.PayrollCodes;
using SalonOS.Infrastructure.Persistence.Entities.PayrollCodes;

namespace SalonOS.Infrastructure.Persistence.PayrollCodes;

public sealed class PayrollCodeStore(SalonOSDbContext db) : IPayrollCodeStore
{
    private const string DuplicateCodeIndex = "payroll_codes_org_normalized_code_uidx";

    public Task<EmploymentType?> FindEmploymentTypeAsync(Guid organizationId, Guid id, CancellationToken ct) =>
        db.PayrollCodes.AsNoTracking().Where(x => x.OrganizationId == organizationId && x.Id == id)
            .Select(x => (EmploymentType?)x.EmploymentType).SingleOrDefaultAsync(ct);

    public async Task<IReadOnlyList<PayrollCodeView>> ListAsync(Guid organizationId, string search, CancellationToken ct)
    {
        var codes = db.PayrollCodes.AsNoTracking().Where(x => x.OrganizationId == organizationId);
        if (search.Length != 0)
        {
            var pattern = "%" + search.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            codes = codes.Where(x => EF.Functions.ILike(x.Code, pattern, "\\") ||
                EF.Functions.ILike(x.Description, pattern, "\\"));
        }

        var items = await codes.OrderBy(x => x.Code.ToUpper()).ThenBy(x => x.Id)
            .Select(code => new
            {
                Code = code,
                Rate = db.PayrollCodeRevisions.AsNoTracking()
                    .Where(rate => rate.OrganizationId == code.OrganizationId && rate.PayrollCodeId == code.Id)
                    .OrderByDescending(rate => rate.EffectiveFrom).First()
            }).ToListAsync(ct);

        return items.Select(x => View(x.Code, x.Rate)).ToArray();
    }

    public async Task<OperationResult<IReadOnlyList<PayrollRateView>>> HistoryAsync(
        Guid organizationId, Guid id, CancellationToken ct)
    {
        var rates = await Rates(organizationId, id).OrderByDescending(x => x.EffectiveFrom).ToListAsync(ct);
        return rates.Count == 0
            ? OperationResult<IReadOnlyList<PayrollRateView>>.Failure(PayrollCodeErrors.NotFound)
            : OperationResult<IReadOnlyList<PayrollRateView>>.Success(rates.Select(RateView).ToArray());
    }

    public async Task<OperationResult<PayrollCodeView>> CreateAsync(
        Guid organizationId, string code, string description, EmploymentType employmentType, PayrollRateTerms rate, CancellationToken ct)
    {
        var created = new PayrollCodeEntity(organizationId, Guid.NewGuid(), code, description,
            employmentType, IsActive: true, Version: 1);
        var revision = NewRevision(created, rate);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            db.PayrollCodes.Add(created);
            await db.SaveChangesAsync(ct);
            db.PayrollCodeRevisions.Add(revision);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return OperationResult<PayrollCodeView>.Success(View(created, revision));
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: DuplicateCodeIndex })
        {
            return OperationResult<PayrollCodeView>.Failure(PayrollCodeErrors.DuplicateCode);
        }
        catch (Exception error) when (IsTransient(error))
        {
            throw new DependencyUnavailableException("Payroll code storage is unavailable.", error);
        }
    }

    public Task<OperationResult<PayrollCodeView>> UpdateDescriptionAsync(
        Guid organizationId, Guid id, long expectedVersion, string description, CancellationToken ct) =>
        MutateAsync(organizationId, id, expectedVersion, (code, _) => new(code with { Description = description }), ct);

    public Task<OperationResult<PayrollCodeView>> AppendAsync(
        Guid organizationId, Guid id, long expectedVersion, PayrollRateTerms rate, CancellationToken ct) =>
        MutateAsync(organizationId, id, expectedVersion, (code, latest) => rate.EffectiveFrom <= latest.EffectiveFrom
            ? new(code, Error: PayrollCodeErrors.Field("effectiveFrom", "payroll_codes.date_must_be_later"))
            : new(code, Revision: NewRevision(code, rate)), ct);

    public Task<OperationResult<PayrollCodeView>> RetireAsync(
        Guid organizationId, Guid id, long expectedVersion, CancellationToken ct) =>
        MutateAsync(organizationId, id, expectedVersion, (code, _) => new(code with { IsActive = false }), ct);

    private sealed record Change(
        PayrollCodeEntity Code, PayrollRateRevisionEntity? Revision = null, ApplicationError? Error = null);

    private async Task<OperationResult<PayrollCodeView>> MutateAsync(
        Guid organizationId, Guid id, long expectedVersion,
        Func<PayrollCodeEntity, PayrollRateRevisionEntity, Change> apply, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var candidates = await db.PayrollCodes
                .FromSqlInterpolated($"SELECT * FROM public.payroll_codes WHERE organization_id = {organizationId} AND id = {id} FOR UPDATE")
                .AsNoTracking().ToListAsync(ct);
            var current = candidates.SingleOrDefault();
            if (current is null) return OperationResult<PayrollCodeView>.Failure(PayrollCodeErrors.NotFound);
            if (current.Version != expectedVersion) return OperationResult<PayrollCodeView>.Failure(PayrollCodeErrors.StaleVersion);
            if (!current.IsActive) return OperationResult<PayrollCodeView>.Failure(PayrollCodeErrors.Retired);

            var latest = await Rates(organizationId, id).OrderByDescending(x => x.EffectiveFrom).FirstAsync(ct);
            var change = apply(current, latest);
            if (change.Error is not null) return OperationResult<PayrollCodeView>.Failure(change.Error);

            var next = change.Code with { Version = expectedVersion + 1 };
            var updated = await db.PayrollCodes.Where(x =>
                    x.OrganizationId == organizationId && x.Id == id && x.Version == expectedVersion)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.Description, next.Description)
                    .SetProperty(x => x.IsActive, next.IsActive)
                    .SetProperty(x => x.Version, next.Version), ct);
            if (updated != 1) return OperationResult<PayrollCodeView>.Failure(PayrollCodeErrors.StaleVersion);

            if (change.Revision is not null)
            {
                db.PayrollCodeRevisions.Add(change.Revision);
                await db.SaveChangesAsync(ct);
            }

            await transaction.CommitAsync(ct);
            return OperationResult<PayrollCodeView>.Success(View(next, change.Revision ?? latest));
        }
        catch (Exception error) when (IsTransient(error))
        {
            throw new DependencyUnavailableException("Payroll code storage is unavailable.", error);
        }
    }

    private IQueryable<PayrollRateRevisionEntity> Rates(Guid organizationId, Guid id) =>
        db.PayrollCodeRevisions.AsNoTracking().Where(x => x.OrganizationId == organizationId && x.PayrollCodeId == id);

    private static PayrollRateRevisionEntity NewRevision(PayrollCodeEntity code, PayrollRateTerms rate) =>
        new(code.OrganizationId, code.Id, Guid.NewGuid(), code.EmploymentType, rate.EffectiveFrom, rate.Currency,
            rate.MonthlyAmount, rate.HourlyAmount, rate.OvertimeAmountPerHour, rate.CommissionMode, rate.CommissionValue);

    private static PayrollRateView RateView(PayrollRateRevisionEntity rate) =>
        new(rate.Id, new(rate.EffectiveFrom, rate.Currency, rate.MonthlyAmount, rate.HourlyAmount,
            rate.OvertimeAmountPerHour, rate.CommissionMode, rate.CommissionValue));

    private static PayrollCodeView View(PayrollCodeEntity code, PayrollRateRevisionEntity rate) =>
        new(code.Id, code.Code, code.Description, code.EmploymentType, code.IsActive, code.Version, RateView(rate));

    private static bool IsTransient(Exception error) =>
        error is NpgsqlException { IsTransient: true } or DbUpdateException { InnerException: NpgsqlException { IsTransient: true } };
}
