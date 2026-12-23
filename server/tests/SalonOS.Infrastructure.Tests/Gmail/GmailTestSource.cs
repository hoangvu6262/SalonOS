using SalonOS.Infrastructure.Gmail;
using SalonOS.Infrastructure.Persistence;
using SalonOS.Infrastructure.Tests.Authorization;

namespace SalonOS.Infrastructure.Tests.Gmail;

internal static class GmailTestSource
{
    public static Guid Add(SalonOSDbContext db, AuthorizationScenario s, Guid id)
    {
        var source = Guid.NewGuid();
        db.CustomerSources.Add(new() { OrganizationId = s.OrganizationId, Id = source,
            Name = $"Test {source}", Note = "", Percentage = 0, FixedFee = 0 });
        db.GmailBookingSources.Add(new() { OrganizationId = s.OrganizationId, ConnectionId = id,
            Provider = SalonBoardMailPolicy.Code, CustomerSourceId = source, Enabled = true });
        db.GmailBranchMappings.Add(new() { OrganizationId = s.OrganizationId, ConnectionId = id,
            Provider = SalonBoardMailPolicy.Code, Id = Guid.NewGuid(), BranchId = s.BranchAId, SalonName = "A店" });
        return source;
    }
}
