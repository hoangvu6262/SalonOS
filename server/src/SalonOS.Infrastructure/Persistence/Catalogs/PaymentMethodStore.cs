using Microsoft.EntityFrameworkCore;
using SalonOS.Application.Abstractions.Catalogs;
using SalonOS.Application.Catalogs;
using SalonOS.Application.Common;
using SalonOS.Domain.Catalogs;
using SalonOS.Infrastructure.Persistence.Entities.Catalogs;

namespace SalonOS.Infrastructure.Persistence.Catalogs;

public sealed class PaymentMethodStore(SalonOSDbContext db, TimeProvider clock) : IPaymentMethodStore
{
    private IQueryable<PaymentMethodEntity> Entries(Guid organizationId) =>
        db.PaymentMethods.Where(x => x.OrganizationId == organizationId);

    public async Task<IReadOnlyList<PaymentMethodView>> ListAsync(
        Guid organizationId, string search, bool includeInactive, CancellationToken ct)
    {
        var query = Entries(organizationId).AsNoTracking();
        if (!includeInactive) query = query.Where(x => x.IsActive);
        if (search.Length > 0)
        {
            var pattern = CatalogPersistence.LiteralPattern(search);
            query = query.Where(x => EF.Functions.ILike(x.Name, pattern, "\\") ||
                EF.Functions.ILike(x.Note, pattern, "\\"));
        }

        var rows = await query.OrderBy(x => x.NormalizedName).ThenBy(x => x.Id).ToListAsync(ct);
        return rows.Select(View).ToArray();
    }

    public async Task<OperationResult<PaymentMethodView>> GetAsync(Guid organizationId, Guid id, CancellationToken ct)
    {
        var row = await Entries(organizationId).AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        return row is null
            ? OperationResult<PaymentMethodView>.Failure(CatalogErrors.NotFound)
            : OperationResult<PaymentMethodView>.Success(View(row));
    }

    public Task<OperationResult<PaymentMethodView>> CreateAsync(
        Guid organizationId, PaymentMethodTerms terms, CancellationToken ct)
    {
        var row = new PaymentMethodEntity
        {
            OrganizationId = organizationId,
            Name = terms.Name,
            Note = terms.Note,
            Percentage = terms.Percentage!.Value
        };
        db.PaymentMethods.Add(row);
        return SaveAsync(row, ct);
    }

    public Task<OperationResult<PaymentMethodView>> UpdateAsync(
        Guid organizationId, Guid id, long expectedVersion, PaymentMethodTerms terms, CancellationToken ct) =>
        MutateAsync(organizationId, id, expectedVersion, row =>
        {
            row.Name = terms.Name;
            row.Note = terms.Note;
            row.Percentage = terms.Percentage!.Value;
            return true;
        }, ct);

    public Task<OperationResult<PaymentMethodView>> SetActiveAsync(
        Guid organizationId, Guid id, long expectedVersion, bool active, CancellationToken ct) =>
        MutateAsync(organizationId, id, expectedVersion, row =>
        {
            if (row.IsActive == active) return false;
            row.IsActive = active;
            return true;
        }, ct);

    private async Task<OperationResult<PaymentMethodView>> MutateAsync(
        Guid organizationId, Guid id, long expectedVersion, Func<PaymentMethodEntity, bool> apply, CancellationToken ct)
    {
        var row = await Entries(organizationId).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (row is null) return OperationResult<PaymentMethodView>.Failure(CatalogErrors.NotFound);
        if (row.Version != expectedVersion) return OperationResult<PaymentMethodView>.Failure(CatalogErrors.StaleVersion);
        if (!apply(row)) return OperationResult<PaymentMethodView>.Failure(CatalogErrors.InvalidState);
        row.Version++;
        row.UpdatedAt = clock.GetUtcNow();
        return await SaveAsync(row, ct);
    }

    private async Task<OperationResult<PaymentMethodView>> SaveAsync(PaymentMethodEntity row, CancellationToken ct)
    {
        var error = await CatalogPersistence.SaveAsync(db, "payment_methods_org_normalized_name_uidx", ct);
        return error is null
            ? OperationResult<PaymentMethodView>.Success(View(row))
            : OperationResult<PaymentMethodView>.Failure(error);
    }

    private static PaymentMethodView View(PaymentMethodEntity row) =>
        new(row.Id, row.Name, row.Note, row.Percentage, row.IsActive, row.Version);
}
