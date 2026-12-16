# Appointment assignment and confirmation

[Booking intake](email-booking-workflow.md) · [Capacity rules](appointment-conflict-rules.md)

## Confirmation settings

The organization sets a default and an authorized branch can override it.

| Policy | Behavior |
| --- | --- |
| Review before publication | Keep requests in the manager queue until confirmed |
| Conditional confirmation | Automatically confirm a valid assigned booking when capacity permits. Review everything else |
| Show pending bookings immediately (default) | Display provisional bookings in the shared calendar and require manager confirmation |

Visibility and capacity are separate. A valid pending request holds capacity even when the calendar hides it. An overdue review triggers a reminder after the configured interval. It never releases capacity automatically.

## Manager workflow

- For a specified employee, resolve the branch-specific provider identity and validate availability. An unresolved name requires review. Preserve the customer’s original choice.
- For an unassigned booking, show the request in the unassigned queue. The manager chooses an employee even when only one person is eligible. Hold one eligible place until the manager makes a selection.
- Prefill the appointment editor with source, reference, branch, customer, service, time, duration, quoted price and points. Explain why unavailable staff cannot be selected. Recheck availability when saving.
- Store confirmed assignment and the appointment decision separately from work completion, payment and work approval. Keep booking estimates separate from actual payments.

## Proposed state transitions

An unassigned request starts in `PendingAssignment`. A valid employee selection transfers the existing hold to that employee. Use `PendingConfirmation` until confirmation, or confirm in the same operation if authorized. A verified cancellation releases the relevant hold once. Preserve the history of every decision.
