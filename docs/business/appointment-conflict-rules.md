# Appointment capacity and conflicts

## Confirmed rules

- A named pending appointment reserves that employee’s time. An unassigned pending appointment reserves one eligible place at the branch without choosing an employee.
- Evaluate the entire service interval, employee shifts, skills, existing holds and configured buffers. Use the service override, then branch setting, then organization default. The initial buffer is zero minutes.
- With zero buffer, an appointment ending at 11:30 permits another at 11:30. A 15-minute cleanup buffer moves the next start to 11:45.
- An assignment replaces its provisional hold. A cancellation releases only the affected hold. Changing an appointment must preserve the original reservation if the replacement fails.

## Proposed conflict handling

Check capacity in the same transaction as the scheduling change. Keep enough qualified staff available to cover every overlapping unassigned request. For example, if two employees are free but only one can perform gel extensions, two overlapping extension requests cannot both reserve a place.

| Situation | Expected outcome |
| --- | --- |
| Four eligible employees, two assigned bookings and one unassigned hold for the same interval | One place remains |
| One eligible employee and an unassigned hold | No free place remains. The manager still chooses the employee |
| Two simultaneous requests for the last place | Commit one hold. Preserve the other incoming request for review |
| External booking overlaps a named employee’s hold | Preserve both references. Flag the incoming request without displacing the existing hold |
| Manager resolves a conflict | Recheck availability and record the actor, decision and reason |

The salon still needs to decide whether anyone may approve overbooking. Keep that decision [open](../planning/pending-business-questions.md). Do not infer approval from a role name or from receipt of an external booking.
