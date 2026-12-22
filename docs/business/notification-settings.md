# Booking notifications

## Configuration

Organizations set defaults by event and channel. Authorized branches can override them. Individuals can adjust personal delivery within those limits. Personal preferences affect their own notifications and cannot suppress the shared group for other members.

Configure the sending identity independently of the mailbox used for intake. Support an authorized branch Gmail account, an organization Gmail account or the SalonOS sender. Prefer the configured branch sender, then organization, then system when no override exists. Report a broken configured connection instead of silently impersonating another sender.

## Delivery rules

- Post appointment announcements to one read-only group within the organization. Restrict history to the authorized scope and mention the assigned employee when known. V1 excludes user chat. The personal notification bell receives real-time refresh hints via SignalR, tracks read state per account and applies current organization/branch permissions.
- Notify the responsible manager of requests that need assignment, overdue review or conflict resolution. Send employee email only after identifying an authorized recipient. Avoid sharing unnecessary customer data.
- Use English or Vietnamese resources for system text. Link to the scoped booking in SalonOS. Recheck permissions when the recipient opens it.
- Record delivery work with the booking change. A retry must avoid duplicate announcements or emails. A failed delivery leaves the appointment intact.

Confirm the exact default events, recipients for reassignments and reminder intervals with the salon in [SOS-106](../sprints/sprint-01/SOS-106.md).
