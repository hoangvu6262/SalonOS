# Frontend directory layout

Paths below are relative to `client/web/src`.

| Directory | Contents | Example |
| --- | --- | --- |
| `components/<Component>/` | One folder per shared component. Keep component-specific SCSS beside its implementation. | `components/SelectField/SelectField.tsx` |
| `features/<feature>/components/<Component>/` | One folder per feature-only component. | `features/authentication/components/SignInForm/SignInForm.tsx` |
| `features/<feature>/pages/<Page>/` | One folder per feature page. | `features/administration/pages/RolesPage/RolesPage.tsx` |
| `features/<feature>/schemas/` | Zod schemas for feature forms. | `features/authentication/schemas/signIn.ts` |
| `features/<feature>/types/` and `utils/` | Types and utilities owned by one feature. | `features/access/utils/capabilities.ts` |
| `app/components/`, `app/pages/`, `app/providers/` | Application shell, system pages and app-level providers. Give each its own folder. | `app/components/AppShell/AppShell.tsx` |
| `assets/scss/` | Page and shell SCSS, shared styles and `_variables.scss` for shared Sass variables. | `assets/scss/SessionPage.scss` |
| `assets/images/` | Image files imported by pages or styles. | `assets/images/studio.svg` |
| `api/` | All HTTP calls and API contracts, grouped by feature or responsibility. Reuse the Axios instance in `api/client.ts`. | `api/administration.ts` |
| `hooks/` | All React hooks. Name feature hooks for their responsibility. | `hooks/useSession.ts` |
| `locales/` | English and Vietnamese labels, descriptions, validation and errors, grouped by area. | `locales/authentication.ts` |
| `utils/` | Utilities used by more than one feature. | |

## Imports

Use `@/` for imports across source directories. TypeScript resolves it through `tsconfig.app.json`, and Vite resolves it through `vite.config.ts`. Both map it to `src`. Keep relative paths for files in the same folder when they improve readability.

```tsx
import { SelectField } from '@/components/SelectField/SelectField'
import { sessionApi } from '@/api/session'
import { useSession } from '@/hooks/useSession'
import { messages } from '@/locales/authentication'
import '@/assets/scss/SessionPage.scss'
```

## Shared SCSS variables

Import shared colors, spacing and breakpoints with `@use '@/assets/scss/variables' as vars;`. Use `vars.$color-border` for shared surface borders. Keep variables used by a single page or component in that stylesheet.

## When adding a form or page

1. Reuse the shared input and select components. Bind every form to React Hook Form with Zod and `zodResolver`.
2. Add visible English and Vietnamese copy to the matching module in `locales`. Keep tenant names and other server data as provided.
3. Put HTTP requests in `api` and React hooks in `hooks`. Keep feature pages, components, schemas and utilities in the feature's directories.
4. Add page selectors to a regular SCSS file under `assets/scss`. Scope selectors to the page or component class. Use the theme and shared tokens for visual values.
5. Run type checking, lint, the production build and affected browser tests.
