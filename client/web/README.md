# SalonOS Web

The web app uses React, TypeScript, Vite, MUI, Axios, React Hook Form, Zod, FullCalendar, and Sass. `package-lock.json` pins dependencies. The form and calendar libraries are included for future features. There are no placeholder business forms or calendars.

## Running locally

Run `npm ci` followed by `npm run dev` in this folder. The API defaults to localhost:5023 and Vite to localhost:3000. See `.env.example` for sample settings.

## Rules

- Place shared components in `src/components` and shared utilities in `src/utils`.
- Check existing components and utilities before starting a feature. Create new ones only when none fit.
- Every form must use React Hook Form with Zod through zodResolver.
- Use `src/api/client.ts` for HTTP. Do not call fetch or create separate Axios clients in features.
- Use regular SCSS. Avoid CSS Modules. Define named values in the theme or constants to avoid magic values.
- Only standard FullCalendar plugins are included. The project has neither used Premium nor purchased a license.

Run `npm run typecheck`, `npm run lint`, and `npm run build`.

See the [project structure](../../docs/tech/project-structure.md) and [coding conventions](../../docs/tech/coding-conventions.md).
