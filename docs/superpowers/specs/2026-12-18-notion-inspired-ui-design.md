# SalonOS Notion-Inspired UI Design

**Date:** December 18, 2026  
**Status:** Approved

## Goal

Refresh the entire existing SalonOS frontend with a warm, restrained, Notion-inspired visual system while preserving all routes, business behavior, forms, APIs, authorization rules and responsive workflows.

The design applies to authentication, the application shell, status, administration and payroll-code screens. It does not introduce new product functionality or a new UI library.

## Visual direction

SalonOS uses a light, paper-like canvas with white working surfaces, sparse color and thin borders. The interface should feel calm and editorial without adopting marketing-page elements that would reduce the density or usability of an operational salon application.

The approved brand colors are:

- `#789575`: primary brand and action color
- `#E5E8CE`: warm supporting color for selected, hover and tinted surfaces

The implementation must derive accessible dark text, borders and subtle canvas variations from named theme and SCSS tokens. White remains the primary card and panel surface. Semantic success, warning and error colors remain distinct from the brand palette.

## Shape, type and motion

- Buttons use a fixed `5px` border radius.
- Text inputs and compact controls use a `5px` border radius.
- Cards, panels and dialogs use a `12px` border radius.
- Status chips may use a fully rounded pill shape.
- Inter remains the primary font.
- Cards use hairline borders instead of decorative shadows.
- Gradients are removed.
- Hover and focus transitions use a consistent `200ms ease` treatment.
- Focus indicators must remain visible and keyboard accessible.

## Architecture

The existing React, MUI and regular SCSS architecture remains in place.

- The MUI theme owns shared palette, typography, shape and component overrides for buttons, inputs, cards, dialogs, tables and chips.
- `client/web/src/assets/scss/_variables.scss` owns matching SCSS tokens for styles that cannot consume the MUI theme directly.
- Shared components are extended in place. Feature styles consume shared tokens rather than defining parallel color systems.
- Existing routes, hooks, React Hook Form and Zod schemas, API clients, session behavior and permission checks remain unchanged.

No additional UI dependency is required.

## Screen treatments

### Application shell

The sidebar becomes a white surface on the warm canvas. The current gradient is removed. Navigation uses neutral text in its default state; the active item uses the warm supporting tint with `#789575` for the icon and emphasis. The header, sidebar and content regions use thin borders and comfortable spacing. Organization and branch selection, account actions and permission-filtered navigation keep their current behavior.

### Authentication

The two-column desktop layout and SalonOS illustration remain. The panel uses a white surface on a warm canvas without a gradient, large shadow or excessively rounded corners. The main action uses `#789575`, white text and a `5px` radius. The current single-column mobile layout remains.

### Administration and payroll codes

Role, assignment, feature and payroll screens share the same table, editor, dialog, loading, error and empty-state treatments. Panels are white with thin borders and `12px` corners. Create and save actions use the primary treatment. Edit, cancel and lower-priority actions use outlined or text treatments. Destructive actions retain an accessible semantic red treatment.

### Status

The status page adopts the same canvas, typography and card system. Service health continues to use semantic colors and text so color is not the only status signal.

## Responsive and accessibility requirements

- Preserve the existing breakpoints and responsive workflows.
- Preserve usable touch targets even though visual button corners are only `5px`.
- Ensure text and controls meet accessible contrast requirements; do not use `#789575` for small body text on light backgrounds.
- Provide visible hover, focus, selected, disabled and validation states.
- Do not communicate errors or service status through color alone.
- Avoid large marketing-style display typography, decorative avatars and accent panels inside operational screens.

## Reuse and scope boundaries

Reuse the existing MUI theme, shared form fields, modal, table, row action, language switch, brand and application-shell components. New shared components are permitted only when no existing component can own the required treatment without feature-specific coupling.

This work does not change backend projects, database schema, API contracts, authorization behavior, domain rules or form validation rules.

## Verification

The implementation is complete when:

- Every existing frontend screen uses the approved palette and shape system.
- All normal, hover, focus, selected, disabled, loading, empty, validation and error states remain legible.
- Desktop and compact/mobile layouts remain usable.
- Frontend type checking, linting and the production build pass.
- Existing automated frontend tests pass when present.
- A repository search confirms feature styles do not retain obsolete brand colors, gradients or unrelated large shadows without an explicit semantic reason.

