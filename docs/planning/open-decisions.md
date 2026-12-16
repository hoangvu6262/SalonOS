# Open decisions

The following items remain unresolved. Do not treat them as approved requirements.

## Missing information from the earlier conversation

- Screenshots and mockups for Appointments / Tasks, Expenses, and Employees.
- The payroll codes shown in the image, the first code to remove, and replacement descriptions.
- Exact lists of payment methods and customer sources.
- The [HTML mockup analysis](../product/mockup-analysis.md) provides examples. Confirm which sample values should become initial catalog entries.

## Organizations, branches, and permissions

- The exact initial permission matrix for CEO, Manager, and Staff.
- The Owner/CEO display name and how organization ownership works.
- How to combine roles with overlapping scopes, what permissions apply by default, and whether to support explicit denials.
- Whether branches can extend or override organization catalogs.
- How branches share customer profiles and service histories.
- Which members can read the shared group’s notifications and history, and how branch access limits visibility.
- What access SalonOS administrators receive when an organization requests support.
- How disabling a feature affects background jobs and email integrations.

## Bookings and email

- Whether to use Apps Script or Gmail API/Pub/Sub. No Gmail account is connected yet.
- Whether each branch has a Gmail account or shares an inbox with routing rules.
- Which booking platforms V1 will support, sample emails for each event type, and which accounts can authorize outbound updates.
- Supported outbound operations per platform, conflict resolution, and recovery when a provider rejects a change.
- Rules for matching customers, services, and employee names.
- Service durations, buffers between appointments, chairs, rooms, and shared resources.
- How to prioritize employees when the customer has no preference.
- Whether valid appointments are confirmed automatically or require Manager approval based on settings.
- Workflow statuses and notifications for changes, cancellations, and conflicts.

## Other business features

- Payroll formulas, codes, pay periods, and approval procedures.
- Timekeeping, adjustment, and confirmation rules.
- Expense fields, supporting documents, and approval workflow.
- Advanced report metrics, formulas, comparison periods, filters, and export formats for V1.
- Features specific to each salon type.

## Technology and deployment

- Confirmed choices include backend Clean Architecture with features and use cases in each layer, a TempoDesk-style layout, shared frontend components and utilities under src, React Hook Form and Zod for all forms, reuse checks before each feature, and no magic values. See the [development rules](../tech/coding-conventions.md).

- The user specified React, ASP.NET Core 10, Docker, and Docker Compose. The [technology documentation](../tech/README.md) lists frontend libraries.
- PostgreSQL is the preferred proposal. SQL Server remains under consideration. Decide before writing SQL schemas or migrations. The backend will follow TempoDesk’s Database First approach.
- Proposed technologies include TypeScript, Vite, EF Core and a worker.
- The Npgsql SQL migrator uses the salonos_migrations.schema_history table. EF mappings are explicit, with scaffolding for reference as in the current TempoDesk approach.
- Core package versions are pinned. The backend uses xUnit for baseline tests. Authentication, routing, caching, and frontend test tools remain open.
- Determine which FullCalendar views to use and what license is needed for resource or timeline views.
- AWS is an option for future expansion. Region, resources, budget, and migration timing remain open.

## Current status

The React/.NET foundation, PostgreSQL in Compose, SQL migrator, health checks, and worker host are in place. Business tables, Gmail connectivity, and permission enforcement are still pending. The [V1 plan](v1-plan.md) targets six sprints. Delivery dates depend on platform access and the decisions above.
