# Database instructions

These instructions extend `../AGENTS.md`. Follow `../docs/tech/database/database-first.md`, `../docs/tech/database/README.md`, and `README.md`.

## SQL First workflow

- Versioned SQL scripts under `database/migrations/` own schema and data changes. Preserve the existing PostgreSQL, naming, schema-history, transaction, checksum, function, view, seed, and script conventions.
- Name migrations in ascending `YYYYMMDDHHMM_description.sql` order. Never insert before, edit, rename, or delete an applied migration; add a corrective migration. Let the runner manage normal migration transactions, and do not record failed migrations as successful.
- After a SQL change, explicitly synchronize EF persistence entities and mappings in Infrastructure. Domain models need not mirror tables. Scaffolding is optional comparison/reference output; never manually edit generated files.
- Do not use EF Code First migrations, `dotnet ef migrations add`, `dotnet ef database update`, `Database.Migrate()`, `EnsureCreated()`, or any API/worker runtime schema creation or modification.
- Preserve tenant ownership columns, organization/branch-aware keys, constraints, indexes, and filters. Database constraints must prevent cross-organization references; application filtering alone is insufficient.
- Do not assume SQL is portable across providers. Store absolute times in UTC while retaining branch time zones where required, and preserve date-only semantics.

## Verification

Use the dedicated migrator and a real database when database behavior changes. As relevant, verify creation from empty, ordered application, safe reruns, checksum mismatch handling, rollback/error behavior, migration history, constraints/indexes, EF mappings, cross-organization isolation, and scheduling conflicts. Production schema changes run as a separate deployment step; use corrective migrations or verified restore procedures rather than deleting history to simulate rollback.
