# SalonOS Web

The web app uses React, TypeScript, Vite, MUI, Axios, React Hook Form, Zod, FullCalendar, and Sass. `package-lock.json` pins dependencies. The English/Vietnamese sign-in form uses React Hook Form and Zod. The calendar is planned for a later sprint.

## Running locally

Run `npm ci` followed by `npm run dev` in this folder. The API defaults to localhost:5023 and Vite to localhost:3000. See `.env.example` for sample settings.

Keep `VITE_API_BASE_URL` empty for the same-origin proxy. [Provision the account](../../server/README.md#provision-an-organization) and [set its password](../../server/README.md#set-an-account-password) before signing in at `/`. Open `/status` for the backend connection check.

## Rules

- Place shared components in `src/components` and shared utilities in `src/utils`.
- Check existing components and utilities before starting a feature. Create new ones only when none fit.
- Every form must use React Hook Form with Zod through zodResolver.
- Use `src/api/client.ts` for HTTP. Do not call fetch or create separate Axios clients in features.
- Use regular SCSS. Avoid CSS Modules. Define named values in the theme or constants to avoid magic values.
- Only standard FullCalendar plugins are included. The project has neither used Premium nor purchased a license.

Run `npm run typecheck`, `npm run lint`, and `npm run build`.

See the [project structure](../../docs/tech/project-structure.md) and [coding conventions](../../docs/tech/coding-conventions.md).
