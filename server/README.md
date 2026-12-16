# SalonOS Server

The server is a .NET 10 modular monolith built with Clean Architecture. Application groups use cases by feature. The server supports SystemHealth/GetReadiness and Organizations/ProvisionOrganization.

| Project | Dependencies |
| --- | --- |
| Domain | No other projects |
| Application | Domain |
| Infrastructure | Application, Domain |
| Api | Application and Infrastructure at the composition root |
| Worker | Application, Infrastructure |
| DatabaseMigrator | Npgsql, runs separately with a schema management account |
| ProvisionOrganization | Application and Infrastructure at the composition root |

The health controller stays thin. Readiness calls an Application abstraction, and Infrastructure checks connectivity through EF Core. Domain depends on neither EF nor HTTP. DbContext never calls EnsureCreated or Migrate.

From the repository root, run `dotnet build server/SalonOS.sln` and `dotnet test server/SalonOS.sln`. Prepare the database as described in the root README, then start the local API with `python3 scripts/dev-api.py`. Worker is an empty host with no email processing yet. Compose omits it to avoid suggesting that jobs are running.

## Provision an organization

Run the [SQL migrations](../database/README.md) first. An operator sets `SALONOS_PROVISION_CONNECTION` to an Npgsql connection string for the intended database using a protected environment variable. The local runtime account has the required data permissions. Keep credentials out of arguments and source control.

Choose a new organization UUID once and retain it for retries. Replace the example values with the organization ID, organization name, first branch name, IANA time zone and administrator email.

```bash
dotnet run --project server/tools/SalonOS.ProvisionOrganization -- 04f15524-a870-4494-9177-f58c96df9f7e "Example Salon" "Main" Asia/Tokyo admin@example.com
```

The CLI prints the organization, branch, account and membership IDs after one atomic save. A duplicate organization ID fails without replacing its administrator. An account with the same trimmed, lowercased email is reused across organizations. Check the address with the owner before provisioning.

This command records the initial administrator membership and first branch link. It creates no password, public registration endpoint or authenticated session. SOS-103 must verify identity before account linking. SOS-104 will establish scoped permissions from the bootstrap membership. Never authorize a request by email or the bootstrap flag alone.

See [database verification](../database/README.md#verify-organization-storage) and [Clean Architecture](../docs/tech/backend/clean-architecture.md).
