using Microsoft.EntityFrameworkCore;
using SalonOS.Application.Abstractions.Catalogs;
using SalonOS.Application.Catalogs;
using SalonOS.Application.Common;
using SalonOS.Domain.Catalogs;
using SalonOS.Infrastructure.Persistence.Entities.Catalogs;

namespace SalonOS.Infrastructure.Persistence.Catalogs;

public sealed class CustomerSourceStore(SalonOSDbContext db, TimeProvider clock) : ICustomerSourceStore
{
    private IQueryable<CustomerSourceEntity> Entries(Guid organizationId) =>
        db.CustomerSources.Where(x => x.OrganizationId == organizationId);

    public async Task<IReadOnlyList<CustomerSourceView>> ListAsync(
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

    public async Task<OperationResult<CustomerSourceView>> GetAsync(Guid organizationId, Guid id, CancellationToken ct)
    {
        var row = await Entries(organizationId).AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        return row is null
            ? OperationResult<CustomerSourceView>.Failure(CatalogErrors.NotFound)
            : OperationResult<CustomerSourceView>.Success(View(row));
    }

    public Task<OperationResult<CustomerSourceView>> CreateAsync(
        Guid organizationId, CustomerSourceTerms terms, CancellationToken ct)
    {
        var row = new CustomerSourceEntity
        {
            OrganizationId = organizationId,
            Name = terms.Name,
            Note = terms.Note,
            FixedFee = terms.FixedFee!.Value,
            Currency = terms.Currency,
            Percentage = terms.Percentage!.Value
        };
        db.CustomerSources.Add(row);
        return SaveAsync(row, ct);
    }

    public Task<OperationResult<CustomerSourceView>> UpdateAsync(
        Guid organizationId, Guid id, long expectedVersion, CustomerSourceTerms terms, CancellationToken ct) =>
        MutateAsync(organizationId, id, expectedVersion, row =>
        {
            row.Name = terms.Name;
            row.Note = terms.Note;
            row.FixedFee = terms.FixedFee!.Value;
            row.Currency = terms.Currency;
            row.Percentage = terms.Percentage!.Value;
            return true;
        }, ct);

    public Task<OperationResult<CustomerSourceView>> SetActiveAsync(
        Guid organizationId, Guid id, long expectedVersion, bool active, CancellationToken ct) =>
        MutateAsync(organizationId, id, expectedVersion, row =>
        {
            if (row.IsActive == active) return false;
            row.IsActive = active;
            return true;
        }, ct);

    private async Task<OperationResult<CustomerSourceView>> MutateAsync(
        Guid organizationId, Guid id, long expectedVersion, Func<CustomerSourceEntity, bool> apply, CancellationToken ct)
    {
        var row = await Entries(organizationId).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (row is null) return OperationResult<CustomerSourceView>.Failure(CatalogErrors.NotFound);
        if (row.Version != expectedVersion) return OperationResult<CustomerSourceView>.Failure(CatalogErrors.StaleVersion);
        if (!apply(row)) return OperationResult<CustomerSourceView>.Failure(CatalogErrors.InvalidState);
        row.Version++;
        row.UpdatedAt = clock.GetUtcNow();
        return await SaveAsync(row, ct);
    }

    private async Task<OperationResult<CustomerSourceView>> SaveAsync(CustomerSourceEntity row, CancellationToken ct)
    {
        var error = await CatalogPersistence.SaveAsync(db, "customer_sources_org_normalized_name_uidx", ct);
        return error is null
            ? OperationResult<CustomerSourceView>.Success(View(row))
            : OperationResult<CustomerSourceView>.Failure(error);
    }

    private static CustomerSourceView View(CustomerSourceEntity row) =>
        new(row.Id, row.Name, row.Note, row.Percentage, row.FixedFee, row.Currency, row.IsActive, row.Version);
}
