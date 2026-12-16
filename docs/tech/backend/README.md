# Backend

## Platform

The backend uses ASP.NET Core 10 Web API on .NET 10. Proposed components include EF Core for database access, and BackgroundService for initial background jobs.

## Confirmed architecture

Use **Clean Architecture with features and use cases organized within each layer as in TempoDesk**. The layers are Api, Application, Domain, and Infrastructure. Add Worker and DocumentProcessing as needed. See [clean-architecture.md](clean-architecture.md) for dependency direction and layout examples.

## Database First

SQL migrations manage the schema. Update EF Core entities and mappings to match the database, following TempoDesk’s current approach. Use scaffolding for comparison only when needed. Do not use EF migrations or allow the API to create or change the schema. See [Database First](../database/database-first.md).

## API and business logic

- Define clear DTO contracts, OpenAPI documentation, and a consistent error format, preferably ProblemDetails.
- Paginate and filter large lists on the server. Avoid loading all customers or employees for browser-side filtering.
- The backend handles validation, payroll calculations, schedule checks, state transitions, and transactions.
- Authentication identifies the user. Authorization determines which actions the user can perform on specific organizations, branches, and records.
- Check permission codes and scopes. Never hard-code CEO, Manager, or Staff names in business logic.
- Check feature settings separately. Disabling a role preserves modules and data.
- Audit significant changes and who made them, including permission assignments, time corrections, payroll approvals, rescheduling, and cancellations.

SalonOS verifies operator-enrolled email/password accounts locally and checks opaque cookie sessions against PostgreSQL. See [account sessions](../../../server/README.md#account-sessions) and [roles and permissions](../../business/roles-and-permissions.md).

## Shared group notifications

Only the system posts appointment notifications in V1. Check organization membership, permissions, and authorized branch scope before returning posts.

A proposed implementation stores notifications and loads them over HTTP when users open or refresh the group. V1 requires no SignalR connection or user messaging endpoints.

## Email and worker

- Persist email job state, prevent duplicates, and limit retries and backoff.
- Define appropriate unique keys for emails and source bookings. Check scheduling conflicts within a transaction.
- BackgroundService alone provides no durable queue. With multiple instances, use a claim or lease mechanism or a queue to prevent concurrent processing of the same job.
- When delivery after commit must be guaranteed, use the outbox pattern to save the appointment and notification job in the same transaction.
- The worker can initially run inside the API. Move it to a separate process when independent operation is needed.

See the [email booking workflow](../../business/email-booking-workflow.md). A backend hosted on AWS can still receive Google Pub/Sub notifications and call the Gmail API.

## Proposed operational practices

Provide health and readiness endpoints, structured logs, correlation IDs, and graceful shutdown. Exclude secrets, full emails, and complete customer records from default logs. Across multiple instances, manage cookie protection keys and shared state according to the chosen authentication mechanism.
