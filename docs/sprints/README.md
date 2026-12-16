# V1 sprint backlog

[Release plan](../planning/v1-plan.md) · [Open decisions](../planning/open-decisions.md) · [Documentation](../README.md)

The six two-week sprints are a proposed sequence. Each folder contains six planned tickets. Ticket counts do not estimate effort. Reassess capacity as sample messages and financial rules become available.

| Sprint | Focus | Exit demonstration |
| --- | --- | --- |
| [1](sprint-01/README.md) | Foundation and access | Sign in, switch branches and demonstrate that permissions and language settings follow the active context. |
| [2](sprint-02/README.md) | People, catalogs and provider setup | Create an employee and customer, configure mailbox sources and demonstrate a filtered import. |
| [3](sprint-03/README.md) | Appointments and multi-source imports | Run a booking from manual entry or email through the calendar, payment and review flow. |
| [4](sprint-04/README.md) | Daily operations and notifications | Demonstrate approvals, email and group notifications, and manual updates to external availability. |
| [5](sprint-05/README.md) | Payroll and advanced reporting | Reconcile a complete pay period and export the approved comparison reports. |
| [6](sprint-06/README.md) | Acceptance and production release | Collect evidence for each V1 requirement and make an explicit release decision. |

## Definition of done

- Record each acceptance result and link relevant tests, review notes or redacted provider evidence. Track unresolved decisions with an owner and date.
- Follow the [coding conventions](../tech/coding-conventions.md) and [architecture](../tech/backend/clean-architecture.md). Review existing implementations and callers before adding shared code.
- Include versioned SQL, Infrastructure mappings and real database tests for persistence changes. Verify permissions, feature availability and organization boundaries on the backend.
- Verify English and Vietnamese, validation, loading, empty and failure states for UI changes. Follow the [frontend rules](../tech/frontend/README.md).
- Run applicable build, type, lint and test checks. Document migration or recovery steps for operational changes.

Ticket details are proposed acceptance criteria. Confirm open business rules with the salon before treating examples as defaults.
