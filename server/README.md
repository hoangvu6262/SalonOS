# SalonOS Server

The server is a .NET 10 modular monolith built with Clean Architecture. Application groups use cases by feature. The current technical feature is SystemHealth/GetReadiness. There are no business feature placeholders.

| Project | Dependencies |
| --- | --- |
| Domain | No other projects |
| Application | Domain |
| Infrastructure | Application, Domain |
| Api | Application and Infrastructure at the composition root |
| Worker | Application, Infrastructure |
| DatabaseMigrator | Npgsql, runs separately with a schema management account |

The health controller stays thin. Readiness calls an Application abstraction, and Infrastructure checks connectivity through EF Core. Domain depends on neither EF nor HTTP. DbContext never calls EnsureCreated or Migrate.

From the repository root, run `dotnet build server/SalonOS.sln` and `dotnet test server/SalonOS.sln`. Prepare the database as described in the root README, then start the local API with `python3 scripts/dev-api.py`. Worker is an empty host with no email processing yet. Compose omits it to avoid suggesting that jobs are running.

[Clean Architecture](../docs/tech/backend/clean-architecture.md), [Database First](../database/README.md).
