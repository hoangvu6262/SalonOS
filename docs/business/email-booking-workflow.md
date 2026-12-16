# Creating appointments from email

[Discovery record](../superpowers/specs/2026-12-16-sos-101-design.md) · [Email samples](../tech/integrations/email-parsing.md)

## V1 workflow

1. An authorized member connects a branch or organization mailbox and enables the booking providers it should accept. The salon receives booking emails from Hot Pepper Beauty, Nailie, MINIMO and Nailbook.
2. Apply the [Gmail source rules](../tech/integrations/gmail-integration.md). Detect new bookings, changes and cancellations. Ignore unrelated mail and promotions.
3. Resolve the organization from the connection. Check the branch binding, provider store ID, salon name and address, then the employee’s eligible branches in that order. An employee alone can identify a branch only when the match is unique. Send ambiguous or contradictory evidence to authorized review before scheduling.
4. Extract the external reference, service, start time, duration, customer details, requested employee and quoted amounts. Use the branch time zone when interpreting local appointment times. Preserve missing fields for review.
5. Match the event to its booking. On a change or cancellation, update the existing booking only when the reference and event order are reliable. Route conflicting or unmatched updates to review.
6. Apply [appointment rules](appointment-management.md) and [capacity checks](appointment-conflict-rules.md). The default calendar shows pending bookings immediately. A manager reviews the prefilled form and selects an employee when needed.
7. Deliver [notifications](notification-settings.md) after a successful save. Keep staff informed of required manual updates on other platforms.

## External calendars

Staff block and reopen time on external platforms manually in V1. A saved SalonOS appointment does not update the source platform. For a move, cancellation or reassignment, review both the original and new availability. Preserve unrelated bookings and breaks. Record any staff acknowledgement separately from actual provider confirmation.

Automatic writes to provider calendars are deferred beyond V1. Before reconsidering them, verify access for each operation, account, branch and employee. Receiving email alone grants no booking write permissions.
