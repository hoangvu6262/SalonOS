using Microsoft.EntityFrameworkCore;
using SalonOS.Application.Gmail;

namespace SalonOS.Infrastructure.Persistence.Gmail;

internal static class GmailConnectionChanges
{
    internal const string Channel = "gmail_connection_changed";

    public static Task PublishAsync(SalonOSDbContext db, InboxScope scope, CancellationToken ct) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_notify({Channel}, {scope.OrganizationId.ToString() + "/" + scope.BranchId})", ct);
}
