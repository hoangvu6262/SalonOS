# SalonOS Web

The web app uses React, TypeScript, Vite, MUI, Axios, React Hook Form, Zod, FullCalendar, and Sass. `package-lock.json` pins dependencies. The English/Vietnamese application shell and administration forms share the existing theme, HTTP client and language preference. The calendar is planned for a later sprint.

## Running locally

Run `npm ci` followed by `npm run dev` in this folder. The API defaults to localhost:5023 and Vite to localhost:3000. See `.env.example` for sample settings.

Keep `VITE_API_BASE_URL` empty for the same-origin proxy. [Provision the account](../../server/README.md#provision-an-organization) and [set its password](../../server/README.md#set-an-account-password) before signing in at `/`. Open `/status` for the backend connection check.

## Rules

- Follow the [Frontend directory layout](../../docs/tech/frontend/directory-layout.md) for component folders, SCSS, API modules, hooks, locales and the `@/` alias.
- Check existing components and utilities before starting a feature. Create new ones only when none fit.
- Every form must use React Hook Form with Zod through zodResolver.
- Use `src/components/SelectField/SelectField.tsx` for dropdowns. Bind the value and blur handler through React Hook Form's `Controller` and pass localized labels and options from the owning feature.
- Use `src/components/InputField/InputField.tsx` for text, email and password fields. Pass React Hook Form's registration ref as `inputRef`. The feature owns Zod validation and localized helper text.
- Use `src/api/client.ts` for HTTP. Do not call fetch or create separate Axios clients in features.
- Use regular SCSS. Avoid CSS Modules. Define named values in the theme or constants to avoid magic values.
- Only standard FullCalendar plugins are included. The project has neither used Premium nor purchased a license.

Run `npm run format` to format supported frontend files with four-space indentation and a target width of 120 columns. Use `npm run format:check` to check formatting. The npm lockfile, generated output, and local environment files are excluded.

Run `npm run typecheck`, `npm run lint`, and `npm run build`.

See the [project structure](../../docs/tech/project-structure.md) and [coding conventions](../../docs/tech/coding-conventions.md).

## Workspace checks

The signed-in shell has a capability-based Overview and organization administration routes at `/#roles`, `/#assignments` and `/#features`. Switching organizations or branches clears the scoped view. Changing language preserves input and stores only the display preference under `salonos.language`.

From this directory, install Chromium and run the browser tests.

```powershell
npx.cmd playwright install chromium
npx.cmd playwright test
```

Playwright starts Vite on port 3105 and supplies deterministic API responses, including delayed branch reads and version conflicts. PostgreSQL integration tests separately exercise authorization and the production API contracts.

## Payroll codes

Open `/#payroll-codes` with an organization-scope `payroll.manage_codes` grant and Payroll enabled. The page reuses the shared table, modal and form fields. Search active and retired codes, create a code, edit its description, append a later-dated rate, review history or retire the code. An appended rate leaves existing employee assignments unchanged. The catalog starts empty.
