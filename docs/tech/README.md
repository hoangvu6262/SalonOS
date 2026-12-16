# SalonOS technology

Last updated December 15, 2026. The frontend, backend, database, and Docker foundations are in place. Salon features are still pending.

## Contents

| Document | Topics |
| --- | --- |
| [coding-conventions.md](coding-conventions.md) | Reuse, mandatory form conventions, and avoiding magic values |
| [stack.md](stack.md) | Technology stack and decision status |
| [project-structure.md](project-structure.md) | Proposed source directory layout |
| [frontend/README.md](frontend/README.md) | React, forms, calendar, API, and SCSS |
| [backend/clean-architecture.md](backend/clean-architecture.md) | Clean Architecture and TempoDesk-style organization by feature and use case |
| [backend/README.md](backend/README.md) | API, authorization, shared notifications, and background jobs |
| [database/README.md](database/README.md) | PostgreSQL, multi-tenancy, and SQL migrations |
| [database/database-first.md](database/database-first.md) | TempoDesk’s SQL First approach, mappings, and scaffolding for reference |
| [deployment/README.md](deployment/README.md) | Docker, production, and the AWS roadmap |

## Booking integrations

See [Gmail intake](integrations/gmail-integration.md), [provider evidence](integrations/booking-providers.md) and [email parsing](integrations/email-parsing.md).

## Status

- **Explicit requirements** include React, .NET 10, Docker, and Docker Compose. The frontend uses React Hook Form, Zod, Axios, FullCalendar, regular SCSS, and MUI.
- **Already in use** are TypeScript, Vite, EF Core, and PostgreSQL. SignalR remains a candidate for future real-time features.
- **Pinned versions** appear in global.json for the SDK, package.json and package-lock.json for frontend packages, and csproj files for NuGet packages. Authentication, routing, caching, production hosting, and AWS specifics remain open.
- **Additional confirmed decisions** include TempoDesk-style backend Clean Architecture organized by feature and use case, and Database First / SQL First without EF Code First migrations.
- The user is still considering SQL Server. These documents favor PostgreSQL. Support for both databases simultaneously has yet to be implemented.

The business and permission documents in [business](../business/roles-and-permissions.md) and [product](../product/product-requirements.md) remain authoritative for product behavior.

The user confirmed the TempoDesk layout and frontend rules. Follow the [project structure](project-structure.md) and [coding conventions](coding-conventions.md).
