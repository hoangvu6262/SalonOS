using Microsoft.EntityFrameworkCore;
using SalonOS.Application.Abstractions.Health;

namespace SalonOS.Infrastructure.Persistence;

internal sealed class DatabaseReadiness(SalonOSDbContext context) : IDatabaseReadiness
{
    public Task<bool> CanConnectAsync(CancellationToken cancellationToken) =>
        context.Database.CanConnectAsync(cancellationToken);
}
