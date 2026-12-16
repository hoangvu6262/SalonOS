# SalonOS V1 release plan

[Browse all six sprints and their tickets](../sprints/README.md)

V1 includes multi-source booking email ingestion, manual updates to external availability by salon staff, and advanced reporting. AWS deployment and a dedicated mobile app follow V1. The shared group accepts system notifications only. Real-time chat and user messaging are deferred.

## Proposed six-sprint schedule

The target is six two-week sprints. Reassess the twelve-week estimate as sample emails and financial examples become available. Include backend, frontend, SQL, bilingual UI and tests in each applicable feature.

| Sprint | Product work | Integration and reporting work |
| --- | --- | --- |
| [1](../sprints/sprint-01/README.md) | Authentication, organizations, branches, scoped permissions, shared layout and English/Vietnamese UI | Review provider evidence, confirmation policies and capacity rules. Track missing samples and reporting inputs |
| [2](../sprints/sprint-02/README.md) | Employees, payroll codes, payment methods, customer sources and customers | Connect multiple Gmail inboxes, configure source filters and parse the first platform |
| [3](../sprints/sprint-03/README.md) | Calendar, appointment changes, conflict checks, payments and work approval | Import multiple sources, reserve capacity and let managers assign employees and resolve conflicts |
| [4](../sprints/sprint-04/README.md) | Attendance, expenses, receipts, bulk review and shared notifications | Notify managers and employees by email, prompt manual provider updates and recover failed imports |
| [5](../sprints/sprint-05/README.md) | Payroll, commissions, allowances, advanced reports and exports | Reconcile reports against approved records and test conflicting updates, retries and duplicate emails |
| [6](../sprints/sprint-06/README.md) | End-to-end tests, salon acceptance testing, fixes and production deployment | Verify each provider and report against the release criteria before rollout |

## Proposed acceptance checks

- **Inbound bookings** — Process new bookings, changes and cancellations from at least two distinct booking platforms. Verify branch routing and replay each email without duplicating appointments or notifications.
- **External availability** — Staff manually block and reopen slots. Verify the reminder after assignment, schedule changes and cancellation. Automatic provider writes are deferred beyond V1.
- **Advanced reports** — Proposed reports compare revenue, expenses and commissions across periods, branches, employees and customer sources where applicable. Confirm formulas and sample totals before development. Verify filters, exports and access boundaries using the same records.

The target sources are Hot Pepper Beauty, Nailie, MINIMO and Nailbook. Track coverage per event in the [provider matrix](../tech/integrations/booking-providers.md). Passing the two-source minimum does not certify untested sources.

See the [booking workflow](../business/email-booking-workflow.md) and [open decisions](open-decisions.md).
