using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SalonOS.Infrastructure.Persistence;
using SalonOS.Infrastructure.Tests.Authorization;
using Xunit;

namespace SalonOS.Infrastructure.Tests.Appointments;

public sealed class WorkStorageTests
{
    [PostgresFact]
    public async Task WorkSchemaIsQueryable()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        await using var scope = s.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SalonOSDbContext>();
        var count = await db.Database.SqlQueryRaw<int>("""
            SELECT count(*)::int AS "Value" FROM information_schema.tables
            WHERE table_schema = 'public' AND table_name IN ('work_submissions','work_payments')
            """).SingleAsync();
        Assert.Equal(2, count);
        await db.WorkSubmissions.Take(1).ToListAsync();
        await db.WorkPayments.Take(1).ToListAsync();
    }
}
