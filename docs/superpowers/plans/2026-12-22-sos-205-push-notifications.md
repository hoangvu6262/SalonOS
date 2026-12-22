# SOS-205 Gmail push and notification center implementation plan

> Execute directly on `sprint-2/feat/SOS-205` with the executing-plans skill. Track implementation with the checkboxes below.

**Goal:** Replace minute-by-minute Gmail scans with authenticated push-triggered imports and display durable account-specific notifications in the workspace.

**Architecture:** Google Pub/Sub schedules work through the existing PostgreSQL Gmail queue. The Worker registers and renews Gmail watches and retains checkpoint-based recovery. Notification content and recipient read state are saved in the same transaction as a new candidate. The API rechecks current recipient access and SignalR sends refresh hints to connected sessions.

**Tech Stack:** .NET 10, PostgreSQL, EF Core, Google Gmail/Pub/Sub, React, MUI, SignalR.

## Constraints

Follow SOS-205 lifecycle, tenant boundaries and synthetic evidence requirements. Use the current branch, no automatic commits or sprint status changes. Keep appointment creation and email sending outside this change. Existing notifications.read and notifications feature govern bell visibility. Candidate events are limited to parsed/review outcomes for the actual connection scope. Keep broader audience settings in SOS-404/Q13.

## Task 1 — Push scheduling

- [x] Add `database/migrations/202612221000_gmail_push_and_notifications.sql` with watch expiration, push history hint and notification tables. Synchronize EF models.
- [x] Extend `GmailReader`, `GoogleOAuthClient`, `SyncJob`, `SyncQueue` and `GmailStore` with watch renewal, six-hour recovery, bounded retry and a durable pending-history hint. Retain the checkpoint when a scan fails. Push hints received during a run must schedule another run if the committed history does not cover them.
- [x] Add a dedicated anonymous Pub/Sub endpoint with mandatory verified Google OIDC signature, issuer, audience, service account and subscription. Exempt only this endpoint from the browser request marker. Map verified mailbox addresses to active enabled connections and acknowledge only after database work succeeds.
- [x] Check watch registration, reuse of an unexpired watch, duplicate/out-of-order notifications, revoked grants, retry backoff and concurrent finish/push using targeted Gmail tests.

## Task 2 — Durable notification center

- [x] Add notification content and recipient persistence with tenant-aware foreign keys and unique message-event identity. Save event and eligible recipients together with the candidate in `SyncQueue.RecordAsync`.
- [x] Add Application list/read handlers and Infrastructure store. Respect notifications.read, feature availability, organization membership, actual branch scope and recipient identity on every read and mutation. Read timestamps are per account. Support newest-first bounded history, unread count, single and all read actions.
- [x] Add the scoped notifications controller and SignalR refresh endpoint. Worker and API are separate processes, so use durable database changes as the source for refresh signals. Send only invalidation hints; clients reload through authorized HTTP endpoints. Recheck sessions and scope when reconnecting.

## Task 3 — Workspace

- [x] Add NotificationBell to AppShell using MUI Badge, IconButton and Menu, existing API client and language resources. Show unread count, read state, empty/loading/error, mark one/all read and link to the authorized Gmail page when permitted. Reset on scope/account changes.
- [x] Subscribe to refresh invalidation with SignalR and refresh after reconnect and mutation. Preserve per-account read status across devices and tabs.
- [x] Add focused backend and frontend tests for scope, read state, push races and live refresh. Document Google topic, service account, subscription and HTTPS setup in `docs/tech/integrations/gmail-integration.md`.
- [x] Record final verification of the migration, targeted Gmail tests, frontend typecheck/lint/format/build and Compose configuration.
- [ ] Verify actual Google Pub/Sub delivery in a configured test project with an HTTPS endpoint.

## Verification results

- PostgreSQL 17.7 disposable database, migration account and restricted runtime account: migration APPLY on first run and SKIP on second run.
- Gmail tests: 7 Application tests and 16 Infrastructure tests passed, with no skips. The integration tests cover persisted history hints, duplicate delivery, retry backoff, PostgreSQL recipient invalidation, account-specific read state and API tenant/branch isolation.
- Playwright: 6 Gmail/notification tests passed, including mocked SignalR invalidation and read-all/scope change.
- Frontend typecheck, lint and production build passed. All changed frontend files pass Prettier. Full format check reports four pre-existing files outside the change: Administration.scss, AppShell.scss, LanguageSwitch.scss and theme.ts.
- Compose configuration passed. Native .NET checks used the installed 10.0.402 SDK directly because global.json pins the unavailable 10.0.302 SDK.
- Production Google OAuth and Pub/Sub delivery still need a configured project and public HTTPS callback. Appointment creation and broader notification audiences remain in their existing ticket scope.

## Gmail workspace refresh follow-up

The Gmail page now subscribes to the existing SignalR hub for authorized organization or branch scope. Connection lifecycle, queue and run completion changes publish PostgreSQL invalidations after commit. The page refreshes its list and open sync history from the API when notified. Initial load, user actions, browser focus and reconnect also refresh the authorized data. The previous 15-second list timer has been removed. This uses the existing database schema and needs no additional migration.

Verification: 23 Gmail tests passed against a disposable PostgreSQL database. Seven Gmail and notification browser tests passed, including a simulated 16-second idle interval with no list requests and a SignalR event that refreshed the list.
