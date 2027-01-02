# Database First

PostgreSQL is the default database. SQL migrations define the schema. Update EF mappings to match the database. Do not use Code First or run migrations automatically from the API.

## Local

Complete the [local configuration](../README.md#local-configuration), then run these commands from the repository root.

```bash
docker compose up -d postgres
docker compose run --build --rm migrator
```

The migrator reads SQL from `database/migrations`. The foundation migration creates only the dedicated `salonos_migrations` schema and the `schema_history` table. The next migration adds organizations, accounts, branches, organization members and branch memberships. The [session migration](migrations/202612161000_create_account_sessions.sql) adds `account_credentials` and `login_sessions` without assigning passwords to existing accounts. The [authorization migration](migrations/202612161100_create_scoped_authorization.sql) adds feature and permission catalogs, tenant roles, scoped assignments and permission audit history, then converts each bootstrap administrator to the organization CEO assignment. See the [provisioning CLI](../server/README.md#provision-an-organization) and [account enrollment](../server/README.md#set-an-account-password).

## Making subsequent changes

1. Create a `YYYYMMDDHHMM_description.sql` file whose name sorts after the last migration.
2. Write the SQL. Omit BEGIN and COMMIT because the runner manages transactions.
3. Run the migrator and inspect the schema.
4. Update explicit entities and mappings in Infrastructure and test against a real database.
5. Commit the SQL alongside the backend changes.

The runner acquires a PostgreSQL session-level advisory lock. Before applying a batch, it verifies checksums across the entire history and checks for missing files and out-of-order migrations. Each file runs in a transaction. Failed migrations are never recorded as successful. Never edit, delete, or rename applied SQL files.

The runner does not execute functions or views from reference folders automatically. Include changes in a SQL migration. Development seeds do not run automatically in production. EF configurations are maintained explicitly. As in TempoDesk, scaffolding serves only as a reference.

`docker/postgres/init.sh` initializes roles only on an empty volume. Changing the password in `.env` leaves roles on existing volumes unchanged. Rotate passwords in the database through a controlled process. The runtime user cannot access schema history or create tables. The local migrator uses a PostgreSQL administrator account. Production requires a dedicated role with limited DDL privileges.

See the [detailed workflow](../docs/tech/database/database-first.md).

## Verify organization storage

Use an empty disposable PostgreSQL database with the same permissions as local Compose. Set `SALONOS_MIGRATION_CONNECTION` for the migration account and `SALONOS_TEST_CONNECTION` for the runtime account on that **same test database**. Run from the repository root.

```bash
dotnet run --project server/tools/SalonOS.DatabaseMigrator
dotnet run --project server/tools/SalonOS.DatabaseMigrator
dotnet test server/SalonOS.sln
```

On the first run each file should report `APPLY`. On the second every file should report `SKIP`. Compare schema-only dumps after each run, excluding randomized psql restrict tokens. Integration tests execute real SQL and roll back test records. Without `SALONOS_TEST_CONNECTION`, xUnit reports those tests as skipped.
