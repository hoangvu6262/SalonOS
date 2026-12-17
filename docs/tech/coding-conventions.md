# Mandatory development rules

The user requires the following rules for new code and related changes. See also [AGENTS.md](../../AGENTS.md).

## Frontend directory layout

Follow the [Frontend directory layout](frontend/directory-layout.md) when adding or moving files. Use the `@/` alias for imports across folders.

## Check for reuse before each feature

1. Read the requirements and identify the UI, forms, data processing, and rules needed.
2. Use `rg` to search existing components, utilities, hooks, constants, and features. Check corresponding backend use cases and helpers.
3. Read implementations and callers to assess suitability. Filenames alone are insufficient.
4. Reuse existing code. When extending it, maintain compatibility with existing callers and check affected code.
5. Create code only when nothing covers the intended responsibility. Put shared code in shared folders and keep feature-specific code within the feature.
6. On completion, briefly describe what you reused and why any new code was necessary.

Do not copy and rename components or utilities for a new feature. Avoid forcing unrelated features into a highly configurable abstraction just to share code.

## Always use React Hook Form and Zod

- Every frontend input form must use `react-hook-form` and a Zod schema connected through `@hookform/resolvers/zod`.
- Validate required fields, lengths, types, ranges, and cross-field rules as specified.
- Infer form types from schemas where appropriate. Use named messages or constants for validation errors.
- Do not duplicate form state or validation with useState calls or bypass the schema on submission.
- Avoid repeating schema rules in individual inputs. Shared form components must support React Hook Form. Use Controller or useController for controlled MUI inputs as needed.
- Clarify unresolved business limits. Never invent values to complete validation.
- The backend must revalidate data and permissions. Recheck asynchronous conditions such as appointment availability on the server when saving.

## Avoid magic numbers and strings

Give business, configuration, and protocol values clear names and sources. Avoid scattering literals across conditions, calculations, schemas, and handlers.

| Value | Appropriate location |
| --- | --- |
| Status codes, permissions, event types | Named constants, enums, or typed constant maps |
| Routes, API paths, query keys | Constants or centralized route and API definitions within the relevant scope |
| Timeouts, page sizes, retry limits | Named settings or defaults with overrides as needed |
| Validation limits | Feature constants or server metadata |
| Error messages, UI labels | Named messages and labels or i18n resources |
| Colors, spacing, fonts | MUI Theme and SCSS tokens |
| Date format strings and unit conversions | Named constants or dedicated utilities |

Use `src/constants` for shared values and `features/<feature>/constants` for feature-specific ones. On the backend, place constants in the owning module or use framework constants and options for HTTP and configuration. Avoid one large constants file spanning every domain.

For example, compare against `AppointmentStatus.Confirmed` and use `PaginationDefaults.PageSize` for the default page size. Literals that initialize named constants or have an obvious syntactic purpose are acceptable. Avoid meaningless constants for every 0, 1, or data structure key.

Fetch tenant settings and catalog data such as customer sources, payment methods, payroll codes, and custom roles from the backend. Never hard-code them as frontend enums or constants. Technical permission identifiers may be constants. Never authorize by role name.

## Completion checklist

- Check folder placement and dependency direction.
- Verify that existing components and utilities were considered and reused where appropriate.
- Ensure forms use React Hook Form and Zod and display appropriate errors.
- Check for business and configuration magic values.
- Use regular SCSS with clearly scoped class names. Avoid CSS Modules.
- Run relevant type checks, linting, builds, and tests when the source and tooling exist.
