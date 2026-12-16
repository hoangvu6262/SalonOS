# Technology stack

| Layer | Technology | Status and purpose |
| --- | --- | --- |
| Frontend | React | Selected by the user |
| Frontend language | TypeScript | Proposed for clear data models and API contracts |
| Frontend build | Vite | Proposed for the administrative SPA |
| UI | MUI | Required by the user. MUI Icons is a proposed addition |
| Forms | React Hook Form | Required by the user |
| Frontend validation | Zod + @hookform/resolvers | Zod is required. The resolver connects it to React Hook Form |
| HTTP client | Axios | Required by the user |
| Calendar | FullCalendar | Required by the user. Plugins and licensing remain open |
| Styling | SCSS compiled with Sass | Required by the user. No CSS Modules |
| API | ASP.NET Core 10 Web API / .NET 10 | Selected by the user |
| Schema management | Database First / SQL First | Selected following TempoDesk. Separate SQL migrations define the database and EF mappings follow it |
| ORM | Entity Framework Core | Proposed with a provider matching the database |
| Database | PostgreSQL | Current default. SQL Server support is pending |
| Shared notifications | HTTP | Proposed for reading system posts. SignalR is deferred |
| Background jobs | .NET BackgroundService with persistent state | Initial proposal with the option of a separate worker |
| Packaging | Docker | Selected by the user |
| Local orchestration | Docker Compose | Selected by the user |

## Initial architecture

The confirmed backend design uses Clean Architecture in a modular monolith with features and use cases organized within each layer, one frontend, and one relational database. Business modules include Organizations and Branches, Permissions, Employees, Appointments / Tasks, Timekeeping, Payroll, Customers, Expenses, Catalogs, Statistics, Shared Notifications, and Email.

Modules invoke business operations through clear boundaries. Add microservices, Kubernetes, or Redis only when specific operational requirements justify them.

.NET 10 is an LTS release. When implementation begins, choose a supported patch and pin SDK, package, and container versions. Avoid the `latest` tag for reproducible deployments. This document leaves frontend and PostgreSQL versions open pending compatibility checks during setup.

## References

- [.NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy)
- [React](https://react.dev/)
- [Vite](https://vite.dev/guide/)
