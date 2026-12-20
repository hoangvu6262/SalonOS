# SalonOS repository instructions

## Project and structure

SalonOS is a multi-tenant operating system for independent salon organizations and branches across nail, hair, lash, spa, and related businesses. Use the TempoDesk-style repository layout in `docs/tech/project-structure.md`: `client/web`, `server/src`, `server/tests`, `server/tools`, `database`, and `docker`. Do not copy unrelated TempoDesk features; add projects, folders, or files only for required behavior.

Read `docs/README.md` for documentation routing, then only the technical or business documents relevant to the task. More specific instructions are inherited from `client/web/AGENTS.md`, `server/AGENTS.md`, and `database/AGENTS.md`.

## Execution and context

1. Establish scope and applicable requirements before editing. Do not infer unresolved business rules or modify sprint status.
2. When `.codegraph/` exists, use CodeGraph before text search to locate or understand code. Otherwise use targeted `rg`; do not scan the repository broadly.
3. Before creating anything, search for compatible components, utilities, hooks, constants, abstractions, and related features. Inspect only relevant implementations and callers, not filenames alone. Reuse or compatibly extend existing code; create code only when no suitable implementation exists.
4. Make the smallest complete change. Do not refactor unrelated code, install dependencies, alter schemas unless explicitly requested, or commit automatically.
5. Run targeted verification first and broader checks only when warranted. Do not repeat a successful check unless affected code changed.

Keep reusable code in the appropriate shared location and feature-specific code with its feature. Do not duplicate helpers or components or force unrelated behavior into an over-configurable abstraction. Report significant reuse and why any new shared code was necessary.

## Values and tenant security

Do not scatter business, configuration, protocol, validation, route, message, styling, or formatting literals. Use constants, enums or typed maps, options/configuration, localization/message resources, theme/SCSS tokens, or framework constants according to ownership. Do not create meaningless constants for obvious syntax or structural literals.

Tenant-managed roles, customer sources, payment methods, and payroll codes are backend data, not hard-coded frontend enums. Never authorize by a role display name. The backend must verify authenticated membership, organization, branch/record scope, permission, and feature availability for every operation; never trust client-supplied tenant identifiers or UI visibility. Prevent cross-organization references and data access, and recalculate access when organization or branch context changes. See `docs/business/organizations-and-branches.md` and `docs/business/roles-and-permissions.md` when authorization or tenant data is in scope.

## Verification and reporting

Follow `docs/tech/coding-conventions.md` and the applicable nested instructions. Run relevant type, lint, format, build, and test checks when tooling exists, with security and tenant-boundary coverage when affected. Never claim a check that was not run or application verification for documentation-only work. Keep progress and final reports concise; state changed files, important decisions, verification performed and results, and blockers.
