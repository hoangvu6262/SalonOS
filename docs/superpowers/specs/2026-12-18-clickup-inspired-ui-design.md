# SalonOS ClickUp-Inspired UI Design

**Date:** December 18, 2026  
**Status:** Approved  
**Supersedes:** `2026-12-18-notion-inspired-ui-design.md`

## Goal

Replace the current low-contrast pastel presentation with a sharper ClickUp-inspired dashboard system. Correct the desktop application shell so the sidebar brand header and workspace header share one height and their bottom dividers align exactly.

The refresh covers every existing frontend screen while preserving routes, forms, APIs, authorization behavior, responsive workflows and business logic.

## Visual direction

The interface uses a white productivity canvas, near-black actions and typography, compact internal spacing and small amounts of vivid brand color. This is an operational dashboard adaptation rather than a recreation of ClickUp's marketing site; oversized display type, decorative gradients and animated hero treatments are excluded.

The approved palette is:

- Brand violet: `#6647f0` for the SalonOS brand mark, active navigation and selected brand moments.
- Interactive blue: `#0091ff` for links, focus treatment and lightweight interactive emphasis.
- Ink: `#202020` for primary text and primary action fills.
- Secondary text: `#646464`.
- Tertiary text: `#838383`.
- Canvas and primary surface: `#ffffff`.
- Secondary surface: `#f8f9fa`.
- Section band: `#e9ebf0`.
- Default border: `#e8e8e8`.

Semantic success, warning and error colors remain distinct. Color must not be the only status indicator.

## Shape, typography and motion

- Every button uses a fully rounded `9999px` radius.
- Chips, tags and badges use a fully rounded `9999px` radius.
- Inputs, selects and compact controls use a `9px` radius.
- Cards, dialogs and table surfaces use a `12px` radius.
- Inter remains the installed font substitute for both display and body text.
- Page headings use heavier weights and tighter tracking than the current pastel design.
- Borders and surface shifts define hierarchy; shadows are absent or subtle.
- Hover and focus transitions use `200ms ease`.

## Theme architecture

The existing React, MUI and regular SCSS architecture remains in place.

- `client/web/src/theme/theme.ts` owns the shared palette, typography, shapes and MUI component overrides.
- `client/web/src/assets/scss/_variables.scss` owns matching tokens for regular SCSS.
- Existing shared input, select, modal, table, row-action, language-switch and brand components are extended rather than duplicated.
- Feature styles consume shared tokens and do not define competing palettes.
- No new UI package or font dependency is introduced.

## Application shell

Desktop uses one shared `64px` header-height token. The sidebar brand region and the workspace header both use that exact height, including border-box sizing, so their lower dividers form one uninterrupted horizontal line. The remaining navigation begins below that line.

The sidebar is white with a light right border. The SalonOS brand is violet. Default navigation is neutral; the active item uses a pale violet surface with violet text and icon. Navigation is compact and pill-shaped.

The workspace header keeps organization and branch selectors on the left and language/account controls on the right. Its canvas is white with a light bottom border. On compact layouts the header may grow when controls wrap; the fixed desktop height must not cause overlap on mobile.

The content canvas is white. Cards, tables and secondary panels use `#f8f9fa`, white surfaces or `#e8e8e8` borders to establish hierarchy. Page titles become darker and heavier.

## Actions and controls

Primary actions use `#202020` with white text. Secondary actions use a white or transparent background with a light border and dark text. Interactive links and focus indicators use `#0091ff`. Violet is reserved for brand, active navigation, badges and selected brand states rather than primary CTA fills.

Inputs and selects use a `9px` radius and clear neutral borders. Focus state uses interactive blue. Destructive actions retain semantic red. Disabled state must remain legible and visibly non-interactive.

## Screen treatments

### Authentication

The existing two-column desktop structure and responsive single-column conversion remain. The screen changes to white and gray surfaces, a violet SalonOS brand and a dark pill-shaped login action. Decorative gradients are not used.

### Administration and payroll

Roles, assignments, features and payroll-code screens reuse the same table, editor, dialog, loading, empty and error treatments. Table headings use stronger neutral contrast; data rows remain clean and separated by light dividers. Primary create/save actions use dark pills; secondary and row actions use outline, text or icon treatments appropriate to their priority.

### Status and overview

Status and capability cards adopt the same white/gray/border hierarchy. Health and permission states retain semantic text and icons. Capability chips remain pills.

## Responsive and accessibility requirements

- Preserve existing breakpoints, touch targets and responsive workflows.
- Fix the 64px header alignment only on desktop; allow natural wrapping and height on compact layouts.
- Provide visible hover, focus, selected, disabled, loading, validation and error states.
- Maintain accessible text/control contrast.
- Do not communicate state only through violet, blue, green or red.
- Preserve keyboard navigation and focus restoration in dialogs and menus.

## Scope boundaries

This work changes presentation only. It does not change backend projects, database schema, API contracts, routes, React Hook Form/Zod validation, session behavior, permission evaluation or business rules.

The previous sage-and-cream implementation is intentionally replaced. Repository searches must confirm obsolete pastel palette tokens and the former `5px` button radius are removed from active frontend styles.

## Verification

- The desktop brand header and workspace header both measure `64px`, and their bottom borders align.
- All buttons are pill-shaped; inputs/selects use `9px`; cards/dialogs/table surfaces use `12px`.
- All existing frontend screens use the approved ClickUp palette and hierarchy.
- Desktop and compact layouts remain usable without horizontal overflow or overlapping header controls.
- Frontend type checking, linting and production build pass.
- Playwright is not run in this implementation cycle at the user's request; the user performs manual visual testing.

