# SalonOS — The Operating System for Salons

## Project context

SalonOS supports multiple independent businesses and branches across nail, hair, lash, spa and other salon types. Read `docs/README.md` and relevant technical/business documents before implementation.

## Required architecture

- Follow the TempoDesk-style layout documented in `docs/tech/project-structure.md`: `client/web`, `server/src`, `server/tests`, `server/tools`, `database`, `docker`.
- Backend MUST use Clean Architecture with feature/use-case organization inside each layer, following TempoDesk: Api, Application, Domain and Infrastructure are separate .NET 10 projects. Domain has no project/framework dependencies; Application depends on Domain; Infrastructure implements Application abstractions; Api references Infrastructure only for composition/DI.
- Organize Application as `<Feature>/<UseCase>/`, Domain by business feature, and API contracts/controllers plus Infrastructure adapters/mappings by the corresponding feature. Keep controllers and worker handlers thin. Business invariants belong in Domain and orchestration in Application. Do not create a single large service for an entire module.
- Keep EF Core, DbContext, SQL, generated persistence models and external SDKs out of Domain/Application. Add Worker/DocumentProcessing behavior only when needed. See `docs/tech/backend/clean-architecture.md`.
- Use Database First / SQL First: versioned SQL scripts own schema; update explicit EF entities/mappings afterward. Scaffold is optional reference output. Do not use EF Code First migrations or runtime schema creation.
- Do not copy unrelated TempoDesk features. Create source folders/files when implementing real behavior.

## Required frontend conventions

- Use React. Give each shared component its own folder at `client/web/src/components/<Component>/`. Put feature components in `src/features/<feature>/components/<Component>/` and feature pages in `src/features/<feature>/pages/<Page>/`. Keep shared utilities in `src/utils`.
- Keep frontend API modules together in `src/api`, React hooks in `src/hooks`, and English/Vietnamese resources in `src/locales`, grouped by feature or responsibility.
- Keep page, shell and shared SCSS in `src/assets/scss`. Component-specific SCSS may live in the component's folder. Define reusable Sass variables in `src/assets/scss/_variables.scss` and import them with `@use`.
- Use `@/` for imports across frontend directories. It maps to `client/web/src` in both TypeScript and Vite. Keep the mappings in sync. See [Frontend directory layout](docs/tech/frontend/directory-layout.md).
- Every input form must use React Hook Form with Zod validation through zodResolver. Do not implement parallel handwritten form state/validation instead.
- Use MUI, Axios, FullCalendar and regular SCSS. Do not use CSS Modules or `.module.scss`.
- Format frontend source, config and tests with the Prettier config in `client/web/.prettierrc.json`. Use four spaces per indentation level and a target line width of 120 columns. Run `npm run format:check` in `client/web`.
- Use one shared Axios client. Backend remains authoritative for validation, authorization and scheduling conflicts.

## Reuse before creating

Before every feature, search existing components, utilities, hooks, constants and related features; inspect their implementations and callers. Reuse or extend compatible existing code. Create a new implementation only if none fits. Put reusable code in the appropriate top-level folder and feature-specific code in its feature. Do not duplicate helpers or components. Briefly report reuse and the reason for new shared code when applicable.

## No magic values

Do not scatter business/configuration/protocol numbers or strings through code. Use named constants, enums/typed maps, options/configuration, message resources or theme/SCSS tokens according to ownership. Use framework constants where available. Do not introduce meaningless constants for obvious syntax or simple structural literals.

Tenant-managed roles, customer sources, payment methods and payroll codes are backend data, not hard-coded frontend enums. Never authorize by a fixed role display name. Check organization, scope, permission and feature availability at the backend.

## References and verification

Read `docs/tech/coding-conventions.md` for detailed reuse, form and constant rules. Run relevant type/lint/build/tests once implementation tooling exists. Do not claim application verification for documentation-only work.
