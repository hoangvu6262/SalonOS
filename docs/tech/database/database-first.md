# Database First / SQL First

## Decision

The user selected Database First for the SalonOS backend, following TempoDesk’s current workflow. This decision is independent of the choice between PostgreSQL and SQL Server.

A review of the local `TempoDesk/database/README.md` on December 15, 2026 confirmed that SQL migrations define the schema. TempoDesk maintains explicit EF entities and mappings for business data and uses scaffolding only for reference. Disregard the earlier claim that every change requires scaffolding. SalonOS already has a runner at server/tools/SalonOS.DatabaseMigrator and a migrator service in Compose. See database/README.md for instructions.

## Development workflow

1. Write schema changes in a new SQL file under `database/migrations/`.
2. Run the migrator against a development or test database.
3. Inspect tables, indexes, constraints, and migration history.
4. Update the corresponding EF entities and mappings in Infrastructure.
5. Update related DTOs and business logic.
6. Build and run integration tests against a real database using the selected provider.
7. Commit SQL, mappings, and application changes together.

The database schema defines the data structure. Entities must never generate the schema. Do not manage the application schema with `dotnet ef migrations add`, `dotnet ef database update`, `Database.Migrate()`, or `EnsureCreated()`.

## Planned directories

| Path | Purpose |
| --- | --- |
| database/migrations/ | Versioned schema and data changes in SQL |
| database/functions/ | Reference function definitions. Apply changes through migrations |
| database/views/ | Reference view definitions. Apply changes through migrations |
| database/seeds/ | Controlled reference and development data |
| database/scaffold.sh | Optional comparison tool. Create only when implementing scaffolding |
| server/tools/SalonOS.DatabaseMigrator/ | Existing standalone SQL runner |
| server/src/SalonOS.Infrastructure/Persistence/Entities/ | Manually maintained business entities |
| server/src/SalonOS.Infrastructure/Persistence/Configurations/ | Explicit EF mappings |
| server/src/SalonOS.Infrastructure/Persistence/Generated/ | Reference scaffolding excluded from business logic by default |

Create an entity for the migration history table only if the application needs it. Choose SQL and a provider for the actual database. Do not assume the same SQL will run on PostgreSQL and SQL Server.

## Proposed SQL and migrator rules

- Name files in ascending `YYYYMMDDHHMM_description.sql` order. Never insert a file before an applied migration.
- Never edit, rename, or delete applied files. Add a corrective migration.
- Record the name, checksum, application time, and duration. Verify checksums before skipping applied migrations.
- Detect missing historical files and invalid ordering to avoid the limitations documented in TempoDesk.
- Let the runner manage each migration transaction. Omit duplicate BEGIN and COMMIT statements in standard scripts. Define an explicit exception process before using DDL that cannot run in a transaction.
- On failure, roll back the current migration where possible and never record success. Keep earlier committed migrations intact.
- Ensure only one migrator applies schema changes at a time.
- Keep SQL files in LF format for stable checksums across machines.
- Grant the migrator the required DDL privileges. Limit API and worker accounts to the appropriate runtime privileges.
- Record all schema changes in repository SQL. A GUI can help draft or test changes on a test database. Verify them using the official script.
- Never run development seeds automatically in production. Keep secrets and personal data out of seeds.

The runner uses Npgsql and the salonos_migrations.schema_history table. After setting up the environment using the [database README](../../../database/README.md), run `docker compose run --build --rm migrator` from the repository root.

## EF Core and scaffolding

EF Core queries and saves data while SQL manages the schema. Entities and mappings must accurately represent column types, nullability, defaults, keys, relationships, and concurrency behavior.

Scaffolding is optional for schema checks. Retain manually maintained persistence code unless a separate decision authorizes a full transition to generated entities.

Follow these rules when adding a scaffolding tool.

- List tables explicitly. Avoid scanning unrelated or operational tables.
- Write output only to Persistence/Generated. Never overwrite manually maintained business entities or mappings.
- Suppress connection strings in generated code with `--no-onconfiguring`. Keep passwords out of command lines, logs, and source code.
- Pin tool and provider versions compatible with the selected .NET and EF Core versions.
- Keep business logic out of generated files. Exclude reference output from commits by default.
- Review old files after renaming or dropping tables because scaffolding may leave stale output.

## Verification and production

Verify schema creation from an empty database, safe reruns without duplicate changes, termination on checksum mismatch, correct SQL error handling, and mappings against a real database. Test cross-organization isolation, constraints, and scheduling conflicts when relevant.

In production, run the migrator as a separate deployment step before releasing the application version that requires the new schema. Breaking changes require an expand/contract plan and backup and restore procedures. Rolling back an application image leaves the database unchanged. Recover through a corrective migration or a verified restore. Never delete history records to simulate a rollback.

## References

- [EF Core reverse engineering](https://learn.microsoft.com/en-us/ef/core/managing-schemas/scaffolding/)
- [EF Core CLI](https://learn.microsoft.com/en-us/ef/core/cli/dotnet)
