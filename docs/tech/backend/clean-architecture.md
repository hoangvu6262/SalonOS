# Clean Architecture by feature

## Confirmed decision

The SalonOS backend follows **Clean Architecture**, organizing code by feature and use case within each layer as in TempoDesk. It uses a modular monolith. Features share a solution and do not require individual microservices.

Clean Architecture defines dependency direction. Features group business logic within layers. Database First preserves these dependency rules.

## Layers and projects

| Project | Responsibilities | Project dependencies |
| --- | --- | --- |
| SalonOS.Domain | Business entities, value objects, invariants, and domain rules or events as needed | None |
| SalonOS.Application | Use cases, transaction coordination through abstractions, business authorization, and interfaces | Domain |
| SalonOS.Infrastructure | EF Core, persistence, SQL, Gmail, storage, and interface implementations | Application, Domain |
| SalonOS.Api | HTTP contracts, controllers, middleware, authorization adapters, hubs, and DI | Application, Infrastructure for composition |
| SalonOS.Worker | Host background jobs and invoke Application use cases | Application, Infrastructure |
| SalonOS.DocumentProcessing | Implement document export and processing when required | Application |

Domain has no dependencies on EF Core, DbContext, ASP.NET, Infrastructure, or external SDKs. Application must never reference Infrastructure or use DbContext, SQL, or vendor SDKs. API controllers must never access DbContext or repository implementations directly. Worker must avoid duplicating API business logic.

## Organizing features

| Layer | Example paths within the project |
| --- | --- |
| Domain | Appointments/, Attendance/, Payroll/, Organizations/, Identity/ |
| Application | Appointments/CreateAppointment/, Appointments/RescheduleAppointment/, Attendance/ApproveAttendance/ |
| Application abstractions | Abstractions/Persistence/, Abstractions/Authentication/, Abstractions/Integrations/ |
| Api contracts | Contracts/Appointments/, Contracts/Attendance/ |
| Api controllers | Controllers/V1/AppointmentsController.cs, Controllers/V1/AttendanceController.cs |
| Infrastructure | Persistence/Configurations/Appointments/, Persistence/Repositories/Appointments/, Email/, Realtime/ |
| Worker | Jobs/Email/, Jobs/Notifications/ |

A use case includes a request, command, or query and a handler, with results and validation as needed. Example filenames include `CreateAppointmentCommand.cs`, `CreateAppointmentHandler.cs`, and `CreateAppointmentResult.cs`. Avoid empty files. Each use case needs only the file types it actually uses.

Avoid oversized classes such as AppointmentService or EmployeeService. Features do not require separate projects. Move code to Common or Abstractions only when it is genuinely shared. Check existing implementations before adding code.

## Example CreateAppointment workflow

1. The controller receives an HTTP request and maps it to use case input.
2. The authentication and authorization adapter supplies a verified identity and context. Application checks permissions, organization, branch, and feature availability for the resource.
3. The handler uses abstractions to read schedules and employee data and coordinates appointment creation. Domain enforces business rules.
4. Infrastructure queries and saves data, using transactions, constraints, and concurrency controls to prevent double bookings at write time.
5. The use case returns a result. The API maps it to a response or ProblemDetails. The system durably records the chat notification for delivery after commit through the chosen mechanism.

Keep business checks in the use case even when the API performs checks. Workers and email integrations may call the same use case.

## Persistence and Database First

SQL migrations define the schema first. Update EF entities and mappings in Infrastructure to match the database. Persistence and Domain models may differ. Place mappers in Infrastructure when needed. Keep generated models out of public API contracts and Application dependencies.

Use scaffolding only for reference, following the current TempoDesk workflow. Never edit generated files manually. See [Database First](../database/database-first.md).

## Implementation rules

- Keep HTTP DTOs separate from persistence entities. Never return EF entities directly through the API.
- Define interfaces in the layer that consumes the abstraction. Implement them in Infrastructure or the appropriate adapter.
- Use purpose-specific repositories for aggregate operations and separate query abstractions for reporting where appropriate. Avoid forcing all queries through a generic repository.
- MediatR, AutoMapper, and CQRS frameworks are optional. Library choices remain open. Commands and queries organize use cases without requiring any particular library.
- Follow the reuse and magic value rules in the [coding conventions](../coding-conventions.md).
- Create supporting projects and folders only when implementing actual behavior.

## Verification once source code exists

Verify project reference directions, unit test Domain and Application rules, and integration test persistence and permissions against a real database. Test API contracts and access boundaries. The solution, SystemHealth/GetReadiness feature, and core dependency tests already exist. Add business tests with each feature.
