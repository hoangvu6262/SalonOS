using Microsoft.EntityFrameworkCore;
using Npgsql;
using SalonOS.Application.Catalogs;
using SalonOS.Application.Common;

namespace SalonOS.Infrastructure.Persistence.Catalogs;

internal static class CatalogPersistence
{
    internal static string LiteralPattern(string search) =>
        "%" + search.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";

    internal static async Task<ApplicationError?> SaveAsync(
        SalonOSDbContext db, string nameIndex, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return null;
        }
        catch (DbUpdateConcurrencyException)
        {
            return CatalogErrors.StaleVersion;
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation } pg && pg.ConstraintName == nameIndex)
        {
            return CatalogErrors.DuplicateName;
        }
        catch (DbUpdateException error) when (error.InnerException is NpgsqlException { IsTransient: true })
        {
            throw new DependencyUnavailableException("Catalog storage is unavailable.", error);
        }
    }
}
