# Backend

## Platform

The backend uses ASP.NET Core 10 Web API on .NET 10. Proposed components include EF Core for database access, SignalR for real-time updates, and BackgroundService for initial background jobs.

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

See [roles and permissions](../../roles-and-permissions.md). The sign-in mechanism and identity provider remain open.

## Realtime

SignalR supports chat and update notifications. The backend checks group and hub membership against organization, branch, and viewing permissions. Clients must never bypass scope restrictions by selecting their own groups.

The database stores chat and business state. Real-time connections only deliver updates. Clients reload required data after reconnecting. Scaling to multiple API instances requires suitable routing or a backplane and a review of sticky session requirements for the SignalR configuration. The specific solution remains open.

## Email and worker

- Persist email job state, prevent duplicates, and limit retries and backoff.
- Define appropriate unique keys for emails and source bookings. Check scheduling conflicts within a transaction.
- BackgroundService alone provides no durable queue. With multiple instances, use a claim or lease mechanism or a queue to prevent concurrent processing of the same job.
- When delivery after commit must be guaranteed, use the outbox pattern to save the appointment and notification job in the same transaction.
- The worker can initially run inside the API. Move it to a separate process when independent operation is needed.

See the [email booking workflow](../../email-booking-workflow.md). A backend hosted on AWS can still receive Google Pub/Sub notifications and call the Gmail API.

## Proposed operational practices

Provide health and readiness endpoints, structured logs, correlation IDs, and graceful shutdown. Exclude secrets, full emails, and complete customer records from default logs. Across multiple instances, manage cookie protection keys and shared state according to the chosen authentication mechanism.
