# Database

See the [SalonOS entity relationship diagrams](erd.md) for tables, primary keys and foreign keys grouped by feature.

## Database choice

SalonOS uses PostgreSQL with Npgsql and Database First. Compose pins PostgreSQL 17.7. Versioned SQL owns the schema, and Infrastructure maps the resulting tables with EF Core. See the [organization model](../../business/organizations-and-branches.md#organization-storage) and [verification workflow](../../../database/README.md#verify-organization-storage).

## Project comparison

| Criterion | PostgreSQL | SQL Server |
| --- | --- | --- |
| Suitable for SalonOS data | Yes | Yes |
| Existing experience | Requires learning tools and syntax | User is familiar with SSMS and SQL Server |
| Local development on Apple Silicon Macs | Convenient for multi-architecture containers | Microsoft supports SQL Server containers on Intel/AMD x86-64 Linux |
| Future AWS deployment | RDS for PostgreSQL is available | RDS for SQL Server is available. Evaluate edition, licensing, and configuration |

The database alone cannot provide complete authorization. Choosing SQL Server would require no changes to React or ASP.NET Core.

## Proposed multi-tenant design

Start with a shared database and schema. Include OrganizationId on business tables and BranchId where needed. Store scope separately for memberships and role assignments. Restrict queries, constraints, and writes to the correct organization.

- Use unique and foreign keys to prevent cross-organization references. Application filters alone are insufficient.
- EF query filters can help. Review raw SQL, background jobs, and any paths that bypass filters.
- PostgreSQL Row-Level Security can add protection. Enable it only after defining session context, connection pooling, database roles, and tests. Keep business authorization in the API.
- Keep database ports off the public internet in the proposed production setup.

## Data and schema changes

- Store absolute times in UTC and retain each branch’s time zone to interpret appointments and workdays. Avoid converting date-only values to timestamps unnecessarily.
- Use decimal or numeric types for money and define currency and rounding rules. Never use floating-point values for payroll.
- Use concurrency controls for changes to appointments and time records and transactions for related updates.
- Design constraints to prevent duplicate emails and bookings. Account for specific resources and durations when preventing overlapping appointments.
- Manage the schema through versioned SQL migrations in source control and a dedicated migrator. Avoid EF Code First migrations. Apply SQL once in a controlled production deployment step. The API and worker must never modify the schema automatically.
- Test backups, retention, and recovery. Docker volumes preserve data across restarts but cannot replace backups.

## References

- [PostgreSQL Row Security](https://www.postgresql.org/docs/17/ddl-rowsecurity.html)
- [SQL Server container support](https://learn.microsoft.com/en-us/sql/linux/install-upgrade/setup?view=sql-server-ver17)
- [Npgsql EF Core provider](https://www.npgsql.org/efcore/)

## TempoDesk’s Database First approach

Define the schema in SQL first, then map it with EF Core. See the [Database First workflow](database-first.md) for SQL organization, mapping updates, reference scaffolding, and change verification.
