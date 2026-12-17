# Project structure

## Decision

The user requested the TempoDesk layout with `client/web`, `server/src`, `server/tests`, `server/tools`, `database`, and `docker`. The backend follows Clean Architecture in a modular monolith. Api, Application, Domain, Infrastructure, and Worker have separate responsibilities. Each layer organizes code by feature and use case.

SalonOS gives every shared component its own directory under `client/web/src/components`. Shared utilities live in `client/web/src/utils`. The SalonOS rules below take precedence over TempoDesk examples.

The actual TempoDesk directories and README were reviewed on December 15, 2026. The application foundation is in place. Add business features and the DocumentProcessing project only when implementing their behavior.

## Repository layout

| Path | Purpose |
| --- | --- |
| AGENTS.md | Mandatory development rules |
| docs/ | Requirements and technical documentation |
| client/web/ | React + TypeScript + Vite |
| server/SalonOS.sln | Backend solution |
| server/src/SalonOS.Api/ | HTTP contracts, controllers, authorization, middleware, hubs, and startup |
| server/src/SalonOS.Application/ | Use cases, orchestration, and persistence and integration interfaces |
| server/src/SalonOS.Domain/ | Framework-independent business models and rules |
| server/src/SalonOS.Infrastructure/ | EF mappings, repositories, email, storage, and adapters |
| server/src/SalonOS.Worker/ | Background job hosting and processing once implemented |
| server/src/SalonOS.DocumentProcessing/ | Document generation and processing when a use case requires it |
| server/tests/ | Unit, integration, and API tests as appropriate |
| server/tools/SalonOS.DatabaseMigrator/ | Standalone SQL First runner |
| server/tools/SalonOS.ProvisionOrganization/ | Operator CLI for an organization, first branch and administrator |
| database/ | SQL migrations, functions, views, seeds, and reference scaffolding |
| docker/ | Dockerfiles and container deployment settings |
| infra/aws/ | AWS infrastructure when implemented |
| compose.yaml | Local services |
| .env.example | Variable names and sample values without secrets |

Avoid copying Jira, workspace modules, or other TempoDesk-specific features into SalonOS without corresponding requirements.

## Frontend

| Path under client/web/src/ | Contents |
| --- | --- |
| app/ | Bootstrap, providers, shell |
| routes/ | Route definitions and guards |
| config/ | Reading and validating public environment settings |
| api/ | Shared Axios instance, response contracts and API modules grouped by responsibility |
| components/<Component>/ | One folder per shared component |
| utils/ | Shared utilities, independent of the UI where possible |
| hooks/ | All React hooks, including feature hooks |
| constants/ | Shared constants, codes, limits, and static settings |
| types/ | Shared data types |
| theme/ | MUI Theme |
| assets/scss/ | Page and shell SCSS, shared styles and `_variables.scss` |
| assets/images/ | Images and illustration assets |
| locales/ | English and Vietnamese resources grouped by feature or responsibility |
| features/<feature>/pages/<Page>/ | One folder per feature page |
| features/<feature>/components/<Component>/ | One folder per feature component |
| features/<feature>/utils/ | Feature-specific utilities |
| features/<feature>/schemas/ | Zod schemas for forms |
| features/<feature>/constants/ | Static business values and settings for the feature |
| features/<feature>/types/ | Feature-specific types |

Example features include appointments, employees, customers, attendance, payroll, expenses, roles, and notifications. Avoid organizing code by CEO, Manager, or Staff because custom roles must reuse the same features.

Use `@/` for imports across directories. Keep feature UI, schemas and business utilities within the feature. Group HTTP calls, hooks and translations in the directories listed above. Keep component-specific SCSS with that component and page SCSS under `assets/scss`. See the [Frontend directory layout](frontend/directory-layout.md) and [coding conventions](coding-conventions.md).

## Backend dependency direction

| Project | Allowed dependencies |
| --- | --- |
| SalonOS.Domain | No other projects, EF, or HTTP frameworks |
| SalonOS.Application | Domain |
| SalonOS.Infrastructure | Application, Domain |
| SalonOS.Api | Application, plus Infrastructure at the composition root for DI registration |
| SalonOS.Worker | Application, Infrastructure, and DocumentProcessing when needed |
| SalonOS.DocumentProcessing | Application for document export and processing interfaces |

Group Application code by module and use case, such as `Appointments/CreateAppointment/` and `Attendance/ApproveAttendance/`. Keep controllers thin by limiting them to HTTP mapping and use case calls. Avoid large services that contain all business logic.

Domain enforces business invariants. Application coordinates operations. Infrastructure implements persistence and integrations. Define interfaces in Application and implement them in Infrastructure. Reporting queries can use dedicated read paths without going through aggregate repositories.

Under Database First, Infrastructure maintains persistence entities and mappings. Domain stays independent of scaffolding. See [Database First](database/database-first.md). SQL tables and domain models need no one-to-one correspondence. Worker dispatches use cases without duplicating API logic.

See [Clean Architecture](backend/clean-architecture.md) for mandatory layer, feature, and processing rules.
