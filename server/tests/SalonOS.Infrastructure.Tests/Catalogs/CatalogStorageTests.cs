using Npgsql;
using SalonOS.Infrastructure.Tests.Authorization;
using Xunit;

namespace SalonOS.Infrastructure.Tests.Catalogs;

public sealed class CatalogStorageTests
{
    [PostgresFact]
    public async Task DatabaseRejectsInvalidTermsAndCrossTenantReferences()
    {
        await using var first = await AuthorizationScenario.CreateAsync();
        await using var second = await AuthorizationScenario.CreateAsync();
        await using var db = new NpgsqlConnection(PostgresFactAttribute.ConnectionString);
        await db.OpenAsync();
        await using var tx = await db.BeginTransactionAsync();

        async Task Reject(string sql, string state = PostgresErrorCodes.CheckViolation)
        {
            await tx.SaveAsync("invalid");
            await using var command = new NpgsqlCommand(sql, db, tx);
            var error = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync());
            Assert.Equal(state, error.SqlState);
            await tx.RollbackAsync("invalid");
        }

        var id = Guid.NewGuid();
        var payment = $"INSERT INTO payment_methods (organization_id,id,name,percentage) VALUES ('{first.OrganizationId}',";
        var source = $"INSERT INTO customer_sources (organization_id,id,name,percentage,fixed_fee,currency) VALUES ('{first.OrganizationId}',";
        await using var insert = new NpgsqlCommand(payment + $"'{id}','Cash',0)", db, tx);
        await insert.ExecuteNonQueryAsync();
        await Reject(payment + "gen_random_uuid(),'CASH',1)", PostgresErrorCodes.UniqueViolation);
        foreach (var rate in new[] { "-1", "100.0001", "1.00001" })
            await Reject(payment + $"gen_random_uuid(),'Card',{rate})");
        foreach (var fee in new[] { "-1,'USD'", "0,'USD'", "1,NULL", "1,'usd'", "1.00001,'USD'" })
            await Reject(source + $"gen_random_uuid(),'App',1,{fee})");
        await using var reference = new NpgsqlCommand("""
            CREATE TEMP TABLE payment_keys (LIKE payment_methods INCLUDING INDEXES);
            INSERT INTO payment_keys SELECT * FROM payment_methods;
            CREATE TEMP TABLE catalog_references (org uuid, item uuid,
                FOREIGN KEY (org,item) REFERENCES payment_keys(organization_id,id))
            """, db, tx);
        await reference.ExecuteNonQueryAsync();
        await Reject($"INSERT INTO catalog_references VALUES ('{second.OrganizationId}','{id}')",
            PostgresErrorCodes.ForeignKeyViolation);
    }
}
