# SalonOS Notion-Inspired UI Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Restyle every existing SalonOS frontend screen with the approved sage-and-cream visual system while preserving all behavior and using a fixed 5px button radius.

**Architecture:** Centralize palette, shape, typography and MUI component behavior in `theme.ts`, with equivalent SCSS tokens in `_variables.scss`. Existing shared components and feature styles consume those sources; routes, forms, APIs and authorization remain unchanged. Playwright assertions protect the design contract and existing responsive behavior.

**Tech Stack:** React 19, TypeScript 6, MUI 7, regular SCSS, Playwright 1.66, Vite 8, Node.js 22.12+

## Global Constraints

- Primary brand color is exactly `#789575`; warm supporting color is exactly `#E5E8CE`.
- Buttons and text inputs use a fixed `5px` radius; cards, panels and dialogs use `12px`; status chips may remain pills.
- Inter remains the primary font. Hover and focus transitions use `200ms ease`.
- Use white card surfaces, hairline borders and flat fills; remove gradients and decorative large shadows.
- Preserve routes, responsive workflows, React Hook Form/Zod validation, API behavior and permission checks.
- Do not add a UI dependency or change backend/database code.
- Keep semantic success, warning and error colors distinct and never communicate state through color alone.

---

### Task 1: Establish the global design contract

**Files:**
- Modify: `client/web/src/theme/theme.ts`
- Modify: `client/web/src/assets/scss/_variables.scss`
- Create: `client/web/tests/visual-theme.spec.ts`

**Interfaces:**
- Consumes: MUI `createTheme`, `enUS`, `viVN` and the existing `themes.vi` / `themes.en` provider contract.
- Produces: shared palette and component defaults plus SCSS variables `$color-primary`, `$color-support`, `$color-background`, `$color-surface`, `$color-text`, `$color-ink`, `$color-muted`, `$color-border`, `$color-hover`, `$color-selected`, `$radius-control`, `$radius-card`, `$radius-pill`, `$transition-ui`.

- [ ] **Step 1: Add a failing browser-level design-contract test**

Create `client/web/tests/visual-theme.spec.ts`:

```ts
import { expect, test } from '@playwright/test'
import { ok, workspace } from './workspace'

test('uses the approved palette and component shapes', async ({ page }) => {
    await page.route('**/api/auth/session', route => route.fulfill({ status: 401 }))
    await page.goto('/')

    const button = page.getByRole('button', { name: 'Đăng nhập' })
    await expect(button).toHaveCSS('background-color', 'rgb(120, 149, 117)')
    await expect(button).toHaveCSS('border-top-left-radius', '5px')
    await expect(page.locator('#email').locator('..')).toHaveCSS('border-top-left-radius', '5px')
    await expect(page.locator('.session-page')).toHaveCSS('background-color', 'rgb(246, 247, 239)')
    await expect(page.locator('.session-panel')).toHaveCSS('border-top-left-radius', '12px')
    await expect(page.locator('.session-panel')).toHaveCSS('box-shadow', 'none')
})
```

- [ ] **Step 2: Run the contract test and verify the old theme fails it**

Run:

```bash
PATH=/Users/caovu/.nvm/versions/node/v22.22.0/bin:$PATH npm --prefix client/web exec playwright test tests/visual-theme.spec.ts
```

Expected: FAIL because the primary color is `#176b59`, controls are not 5px and the session panel has a shadow.

- [ ] **Step 3: Replace the SCSS color and shape source**

Replace `client/web/src/assets/scss/_variables.scss` with:

```scss
$color-primary: #789575;
$color-primary-dark: #536b51;
$color-support: #e5e8ce;
$color-background: #f6f7ef;
$color-surface: #fff;
$color-text: #343a31;
$color-ink: #1f261e;
$color-muted: #687065;
$color-border: #dfe3d7;
$color-hover: #f0f2e4;
$color-selected: #e5e8ce;

$radius-control: 5px;
$radius-card: 12px;
$radius-pill: 9999px;
$transition-ui: 200ms ease;

$page-padding-block: 4rem;
$card-padding: 2rem;
$breakpoint-compact: 599px;
```

- [ ] **Step 4: Implement the matching MUI theme and component defaults**

Update `client/web/src/theme/theme.ts` so the `baseTheme` configuration contains:

```ts
const baseTheme = createTheme({
    palette: {
        primary: { main: '#789575', dark: '#536b51', contrastText: '#ffffff' },
        background: { default: '#f6f7ef', paper: '#ffffff' },
        text: { primary: '#343a31', secondary: '#687065' },
        divider: '#dfe3d7',
    },
    typography: {
        fontFamily: 'Inter, system-ui, sans-serif',
        button: { textTransform: 'none', fontWeight: 600 },
        h4: { fontWeight: 700, letterSpacing: '-0.025em' },
    },
    shape: { borderRadius: 12 },
    transitions: { duration: { shortest: 200 } },
    components: {
        MuiButton: {
            defaultProps: { disableElevation: true },
            styleOverrides: {
                root: { borderRadius: 5, transition: 'background-color 200ms ease, border-color 200ms ease, color 200ms ease' },
            },
        },
        MuiOutlinedInput: { styleOverrides: { root: { borderRadius: 5 } } },
        MuiCard: { styleOverrides: { root: { border: '1px solid #dfe3d7', boxShadow: 'none' } } },
        MuiPaper: { styleOverrides: { rounded: { borderRadius: 12 } } },
        MuiDialog: { styleOverrides: { paper: { border: '1px solid #dfe3d7', boxShadow: 'none' } } },
        MuiChip: { styleOverrides: { root: { borderRadius: 9999 } } },
        MuiTableCell: { styleOverrides: { root: { borderColor: '#dfe3d7' } } },
    },
})
```

Keep the existing locale export exactly compatible:

```ts
export const themes = { vi: createTheme(baseTheme, viVN), en: createTheme(baseTheme, enUS) }
```

- [ ] **Step 5: Run fast static checks**

Run:

```bash
PATH=/Users/caovu/.nvm/versions/node/v22.22.0/bin:$PATH npm --prefix client/web run typecheck
PATH=/Users/caovu/.nvm/versions/node/v22.22.0/bin:$PATH npm --prefix client/web run lint
```

Expected: both commands exit 0.

- [ ] **Step 6: Commit the design foundation**

```bash
git add client/web/src/theme/theme.ts client/web/src/assets/scss/_variables.scss client/web/tests/visual-theme.spec.ts
git commit -m "feat(ui): establish sage visual system"
```

### Task 2: Align shared controls and surfaces

**Files:**
- Modify: `client/web/src/assets/scss/FormFields.scss`
- Modify: `client/web/src/assets/scss/AdminTable.scss`
- Modify: `client/web/src/components/LanguageSwitch/LanguageSwitch.scss`
- Modify: `client/web/src/components/Modal/Modal.scss`
- Modify: `client/web/tests/visual-theme.spec.ts`

**Interfaces:**
- Consumes: SCSS design tokens from Task 1 and the current DOM/class contracts of `InputField`, `SelectField`, `AdminTable`, `LanguageSwitch` and `Modal`.
- Produces: one consistent control, menu, table and dialog treatment for every feature screen.

- [ ] **Step 1: Extend the design-contract test for shared components**

Append this test to `client/web/tests/visual-theme.spec.ts`:

```ts
test('shared workspace controls use flat bordered surfaces', async ({ page }) => {
    await workspace(page, ['administration.manage_access'])
    await page.route('**/api/v1/organizations/*/roles', route => ok(route, []))
    await page.route('**/api/v1/organizations/*/permission-catalog', route => ok(route, []))
    await page.goto('/#roles')

    await expect(page.locator('.admin-table-surface')).toHaveCSS('box-shadow', 'none')
    await expect(page.locator('.admin-table-surface')).toHaveCSS('border-top-left-radius', '12px')
    await expect(page.getByRole('button', { name: 'Add role' })).toHaveCSS('border-top-left-radius', '5px')
    await expect(page.locator('.app-shell__header .MuiOutlinedInput-root').first()).toHaveCSS(
        'border-top-left-radius',
        '5px'
    )
})
```

- [ ] **Step 2: Run the shared-component test and verify failure**

Run:

```bash
PATH=/Users/caovu/.nvm/versions/node/v22.22.0/bin:$PATH npm --prefix client/web exec playwright test tests/visual-theme.spec.ts
```

Expected: FAIL while fields and menus still contain the former 8px/10px radii and hard-coded colors.

- [ ] **Step 3: Convert shared fields and menus to tokens**

In `FormFields.scss`, replace hard-coded control radii with `vars.$radius-control`, menu surface radius with `vars.$radius-card`, menu-item radius with `vars.$radius-control`, and add:

```scss
.shared-field .MuiOutlinedInput-root {
    transition: border-color vars.$transition-ui, background-color vars.$transition-ui;
}

.shared-field-menu {
    box-shadow: none;
    background: vars.$color-surface;
}
```

Preserve the compact-field sizing and transparent idle outline behavior.

- [ ] **Step 4: Convert table, language switch and modal styles to tokens**

Make these exact substitutions:

```scss
// AdminTable.scss
$heading-background: vars.$color-background;
$secondary-ink: vars.$color-muted;

.admin-table-surface {
    border-radius: vars.$radius-card;
    box-shadow: none;
}
```

```scss
// LanguageSwitch.scss
$option-color: vars.$color-muted;
$pill-radius: vars.$radius-pill;

.language-switch__option {
    transition: background-color vars.$transition-ui, color vars.$transition-ui;
}

.language-switch__option[aria-pressed='true'] {
    box-shadow: none;
}
```

```scss
// Modal.scss
.salon-modal .MuiDialog-paper {
    border-radius: vars.$radius-card;
    box-shadow: none;
}

.salon-modal .salon-modal__footer {
    border-top: 1px solid vars.$color-border;
    background: vars.$color-background;
}
```

- [ ] **Step 5: Run shared and existing interaction tests**

Run:

```bash
PATH=/Users/caovu/.nvm/versions/node/v22.22.0/bin:$PATH npm --prefix client/web exec playwright test tests/visual-theme.spec.ts tests/language.spec.ts tests/workspace-layout.spec.ts
```

Expected: all tests pass at desktop and mobile widths.

- [ ] **Step 6: Commit shared component styling**

```bash
git add client/web/src/assets/scss/FormFields.scss client/web/src/assets/scss/AdminTable.scss client/web/src/components/LanguageSwitch/LanguageSwitch.scss client/web/src/components/Modal/Modal.scss client/web/tests/visual-theme.spec.ts
git commit -m "feat(ui): align shared controls and surfaces"
```

### Task 3: Restyle the application shell and authentication

**Files:**
- Modify: `client/web/src/assets/scss/AppShell.scss`
- Modify: `client/web/src/assets/scss/SessionPage.scss`
- Modify: `client/web/tests/visual-theme.spec.ts`
- Test: `client/web/tests/workspace-layout.spec.ts`
- Test: `client/web/tests/scope.spec.ts`
- Test: `client/web/tests/language.spec.ts`

**Interfaces:**
- Consumes: Task 1 tokens, existing `.app-shell*` and `.session-*` DOM contracts, and existing responsive behavior.
- Produces: flat white navigation/header surfaces, warm workspace canvas and the approved two-column authentication treatment.

- [ ] **Step 1: Add shell-state assertions to the design-contract test**

Append:

```ts
test('workspace shell uses flat brand states', async ({ page }) => {
    await workspace(page, ['administration.manage_access'])
    await page.route('**/api/v1/organizations/*/roles', route => ok(route, []))
    await page.route('**/api/v1/organizations/*/permission-catalog', route => ok(route, []))
    await page.goto('/#roles')

    const drawer = page.locator('.app-shell__drawer .MuiDrawer-paper')
    await expect(drawer).toHaveCSS('background-image', 'none')
    await expect(drawer).toHaveCSS('background-color', 'rgb(255, 255, 255)')
    await expect(page.getByRole('link', { name: 'Roles & permissions' })).toHaveCSS(
        'background-color',
        'rgb(229, 232, 206)'
    )
    await expect(page.locator('.app-shell__main')).toHaveCSS('background-color', 'rgb(246, 247, 239)')
})
```

- [ ] **Step 2: Verify the current shell fails the flat-surface assertion**

Run the visual test and expect FAIL on the drawer gradient:

```bash
PATH=/Users/caovu/.nvm/versions/node/v22.22.0/bin:$PATH npm --prefix client/web exec playwright test tests/visual-theme.spec.ts
```

- [ ] **Step 3: Implement the shell treatment**

Update `AppShell.scss` as follows while preserving layout declarations and media queries:

```scss
.app-shell__drawer .MuiDrawer-paper {
    background: vars.$color-surface;
    border-color: vars.$color-border;
}

.app-shell__nav a {
    border-radius: vars.$radius-control;
    transition: background-color vars.$transition-ui, color vars.$transition-ui;
}

.app-shell__nav a[aria-current='page'] {
    background: vars.$color-selected;
    box-shadow: none;
    color: vars.$color-primary-dark;
}

.app-shell__separator {
    color: vars.$color-muted;
}

.app-shell__page-heading {
    background: vars.$color-background;
}

.app-shell__overview .app-shell__capability {
    border-radius: vars.$radius-card;
    background: vars.$color-surface;
    box-shadow: none;
}
```

Keep the existing sidebar width, sticky toolbar, scroll containment, account layout and mobile drawer behavior unchanged.

- [ ] **Step 4: Implement the authentication treatment**

In `SessionPage.scss`, remove `$muted` and `$cream`, and use:

```scss
.session-page {
    background: vars.$color-background;
    color: vars.$color-ink;
}

.session-panel {
    border-radius: vars.$radius-card;
    box-shadow: none;
}

.session-art {
    background: vars.$color-support url('@/assets/images/studio.svg') center bottom / 100% auto no-repeat;
}

.session-content .MuiOutlinedInput-notchedOutline {
    border-color: vars.$color-border;
}

.session-content .MuiInputAdornment-root {
    color: vars.$color-muted;
}

@media (max-width: $mobile) {
    .session-panel {
        border-radius: vars.$radius-card;
    }
}
```

Keep the two-column desktop grid, illustration, language position, form spacing and mobile single-column conversion unchanged.

- [ ] **Step 5: Run shell, authentication and responsive tests**

Run:

```bash
PATH=/Users/caovu/.nvm/versions/node/v22.22.0/bin:$PATH npm --prefix client/web exec playwright test tests/visual-theme.spec.ts tests/workspace-layout.spec.ts tests/scope.spec.ts tests/language.spec.ts
```

Expected: all tests pass with no horizontal overflow at 360px.

- [ ] **Step 6: Commit shell and authentication styling**

```bash
git add client/web/src/assets/scss/AppShell.scss client/web/src/assets/scss/SessionPage.scss client/web/tests/visual-theme.spec.ts
git commit -m "feat(ui): refresh shell and authentication"
```

### Task 4: Finish feature screens and verify the complete frontend

**Files:**
- Modify: `client/web/src/assets/scss/Administration.scss`
- Modify: `client/web/src/assets/scss/PayrollCodes.scss`
- Modify: `client/web/src/assets/scss/StatusPage.scss`
- Modify: `client/web/tests/visual-theme.spec.ts`
- Test: all files under `client/web/tests/`

**Interfaces:**
- Consumes: Tasks 1-3 theme and shared surface contracts plus existing administration, payroll and status markup.
- Produces: complete frontend coverage of the approved design and a repository-level regression guard.

- [ ] **Step 1: Add feature and status surface assertions**

Append to `visual-theme.spec.ts`:

```ts
test('status and empty feature surfaces follow the shared card contract', async ({ page }) => {
    await page.route('**/api/health/live', route => route.fulfill({ status: 200, body: 'Healthy' }))
    await page.route('**/api/health/ready', route => route.fulfill({ status: 200, body: 'Healthy' }))
    await page.goto('/status')

    const card = page.locator('.startup-page__card')
    await expect(card).toHaveCSS('background-color', 'rgb(255, 255, 255)')
    await expect(card).toHaveCSS('border-top-left-radius', '12px')
    await expect(card).toHaveCSS('box-shadow', 'none')
})
```

- [ ] **Step 2: Run the feature surface test and verify it fails before final styling**

```bash
PATH=/Users/caovu/.nvm/versions/node/v22.22.0/bin:$PATH npm --prefix client/web exec playwright test tests/visual-theme.spec.ts
```

Expected: FAIL if the status or feature surface does not yet expose the shared white/bordered/12px contract.

- [ ] **Step 3: Finish administration, payroll and status SCSS**

Add or retain these focused rules without changing feature layout:

```scss
// Administration.scss
.admin-heading .MuiButton-root {
    border-radius: vars.$radius-control;
    transition: background-color vars.$transition-ui, border-color vars.$transition-ui;
}

.admin-permissions {
    border-color: vars.$color-border;
}
```

```scss
// PayrollCodes.scss
.payroll-code-empty {
    border-radius: vars.$radius-card;
    background: vars.$color-surface;
    box-shadow: none;
}
```

```scss
// StatusPage.scss
.startup-page {
    min-height: 100dvh;
    background: vars.$color-background;

    &__card {
        border-radius: vars.$radius-card;
        background: vars.$color-surface;
        box-shadow: none;
    }
}
```

- [ ] **Step 4: Audit obsolete visual literals**

Run:

```bash
rg -n "#176b59|#f4f7f6|#203b36|#153e35|linear-gradient|1\.75rem|1\.5rem 5rem" client/web/src
```

Expected: no matches. For any match, replace obsolete visual values with the Task 1 tokens; do not replace semantic error/success values owned by MUI.

- [ ] **Step 5: Run the complete frontend verification suite**

```bash
PATH=/Users/caovu/.nvm/versions/node/v22.22.0/bin:$PATH npm --prefix client/web run typecheck
PATH=/Users/caovu/.nvm/versions/node/v22.22.0/bin:$PATH npm --prefix client/web run lint
PATH=/Users/caovu/.nvm/versions/node/v22.22.0/bin:$PATH npm --prefix client/web exec playwright test
PATH=/Users/caovu/.nvm/versions/node/v22.22.0/bin:$PATH npm --prefix client/web run build
```

Expected: TypeScript and ESLint exit 0; all Playwright tests pass; Vite completes a production build.

- [ ] **Step 6: Review the final diff for scope and formatting**

```bash
git diff --check
git status --short
git diff --stat
```

Expected: no whitespace errors, no backend/database changes, and only the planned frontend/test files are modified.

- [ ] **Step 7: Commit the completed visual refresh**

```bash
git add client/web/src/assets/scss/Administration.scss client/web/src/assets/scss/PayrollCodes.scss client/web/src/assets/scss/StatusPage.scss client/web/tests/visual-theme.spec.ts
git commit -m "feat(ui): complete SalonOS visual refresh"
```

