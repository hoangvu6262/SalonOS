# SalonOS V1 release plan

[Browse all six sprints and their tickets](../sprints/README.md)

V1 includes multi-source booking email ingestion, outbound synchronization with external booking platforms, and advanced reporting. AWS deployment and a dedicated mobile app follow V1. The shared group accepts system notifications only. Real-time chat and user messaging are deferred.

## Proposed six-sprint schedule

The target is six two-week sprints. Reassess the twelve-week estimate after checking platform access in Sprint 1. Include backend, frontend, SQL, bilingual UI and tests in each applicable feature.

| Sprint | Product work | Integration and reporting work |
| --- | --- | --- |
| [1](../sprints/sprint-01/README.md) | Authentication, organizations, branches, scoped permissions, shared layout and English/Vietnamese UI | Select providers, obtain redacted email samples, verify authorized write paths and test accounts, and agree on report definitions |
| [2](../sprints/sprint-02/README.md) | Employees, payroll codes, payment methods, customer sources and customers | Connect Gmail, parse the first source, and validate an outbound operation in a test environment |
| [3](../sprints/sprint-03/README.md) | Calendar, appointment changes, conflict checks, payments and work approval | Import bookings from multiple sources, match external references and prevent duplicate processing |
| [4](../sprints/sprint-04/README.md) | Attendance, expenses, receipts, bulk review and shared notifications | Synchronize agreed changes back to target platforms and expose failures for review |
| [5](../sprints/sprint-05/README.md) | Payroll, commissions, allowances, advanced reports and exports | Reconcile reports against approved records and test conflicting updates, retries and duplicate emails |
| [6](../sprints/sprint-06/README.md) | End-to-end tests, salon acceptance testing, fixes and production deployment | Verify each provider and report against the release criteria before rollout |

## Proposed acceptance checks

- **Inbound bookings** — Process new bookings, changes and cancellations from at least two distinct booking platforms. Verify branch routing and replay each email without duplicating appointments or notifications.
- **Outbound synchronization** — For each agreed platform and operation, verify the remote booking after a change in SalonOS. Test rescheduling and cancellation where agreed. A local save or manual workaround alone cannot satisfy the requirement. Escalate missing provider access during Sprint 1 and revise the schedule if necessary.
- **Advanced reports** — Proposed reports compare revenue, expenses and commissions across periods, branches, employees and customer sources where applicable. Confirm formulas and sample totals before development. Verify filters, exports and access boundaries using the same records.

See the [booking workflow](../business/email-booking-workflow.md) and [open decisions](open-decisions.md).
