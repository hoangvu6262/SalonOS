# Frontend instructions

These instructions extend `../../AGENTS.md`. Follow `../../docs/tech/frontend/directory-layout.md` and the frontend rules in `../../docs/tech/coding-conventions.md`.

## Stack and layout

- Use React, TypeScript, Vite, MUI, Axios, FullCalendar, and regular SCSS. Do not use CSS Modules or `.module.scss`.
- Give shared components their own `src/components/<Component>/` folders. Put feature components in `src/features/<feature>/components/<Component>/`, feature pages in `src/features/<feature>/pages/<Page>/`, and shell/system UI under `src/app/` as documented.
- Keep shared utilities in `src/utils`, feature utilities/schemas/constants/types in their feature, all React hooks in `src/hooks`, and HTTP calls/contracts in `src/api`. Reuse the single Axios client in `src/api/client.ts`; the backend remains authoritative for validation, authorization, and scheduling conflicts.
- Keep page, shell, and shared SCSS in `src/assets/scss`; component-specific SCSS may sit beside the component. Put reusable Sass variables in `src/assets/scss/_variables.scss`, import them with `@use`, and use MUI theme/SCSS tokens for visual values.
- Use `@/` for cross-directory imports. It maps to `client/web/src`; keep TypeScript and Vite mappings synchronized.
- Keep visible labels, validation, and errors in English and Vietnamese resources under `src/locales`, grouped by feature or responsibility. Preserve tenant-provided names and other server data.

## Forms and data

Every input form must use React Hook Form and a Zod schema connected with `zodResolver`. Validate specified required fields, types, lengths, ranges, and cross-field rules; infer types from schemas where appropriate. Do not duplicate form state or validation with handwritten state, bypass schemas on submit, or repeat schema rules in individual inputs. Controlled MUI fields should use `Controller` or `useController`. Shared form controls must support React Hook Form. Use named/localized validation messages, and clarify rather than invent unresolved limits.

Tenant-managed catalogs and roles come from the backend. Technical permission identifiers may be constants, but authorization never depends on role names or frontend checks.

## Formatting and verification

Format frontend source, configuration, and tests with `client/web/.prettierrc.json`: four-space indentation and 120-column target width. Run `npm run format:check` from `client/web`. For affected code, also run the relevant type check, lint, production build, and browser tests; start with the narrowest applicable check.
