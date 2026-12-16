using Microsoft.EntityFrameworkCore;

namespace SalonOS.Infrastructure.Persistence;

// SQL migrations own the schema. Add explicit mappings after creating business tables.
public sealed class SalonOSDbContext(DbContextOptions<SalonOSDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SalonOSDbContext).Assembly);
}
