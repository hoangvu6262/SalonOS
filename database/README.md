# Database First

PostgreSQL is the default database. SQL migrations define the schema. Update EF mappings to match the database. Do not use Code First or run migrations automatically from the API.

## Local

Run these commands from the repository root.

```bash
python3 scripts/setup-local.py
docker compose up -d postgres
docker compose run --build --rm migrator
```

The migrator reads SQL from `database/migrations`. The foundation migration creates only the dedicated `salonos_migrations` schema and the `schema_history` table. There are no business tables yet.

## Making subsequent changes

1. Create a `YYYYMMDDHHMM_description.sql` file whose name sorts after the last migration.
2. Write the SQL. Omit BEGIN and COMMIT because the runner manages transactions.
3. Run the migrator and inspect the schema.
4. Update explicit entities and mappings in Infrastructure and test against a real database.
5. Commit the SQL alongside the backend changes.

The runner acquires a PostgreSQL session-level advisory lock. Before applying a batch, it verifies checksums across the entire history and checks for missing files and out-of-order migrations. Each file runs in a transaction. Failed migrations are never recorded as successful. Never edit, delete, or rename applied SQL files.

The runner does not execute functions or views from reference folders automatically. Include changes in a SQL migration. Development seeds do not run automatically in production. There is no scaffolding script yet because there are no business tables. As in TempoDesk, scaffolding serves only as a reference.

`docker/postgres/init.sh` initializes roles only on an empty volume. Changing the password in `.env` leaves roles on existing volumes unchanged. Rotate passwords in the database through a controlled process. The runtime user cannot access schema history or create tables. The local migrator uses a PostgreSQL administrator account. Production requires a dedicated role with limited DDL privileges.

See the [detailed workflow](../docs/tech/database/database-first.md).
