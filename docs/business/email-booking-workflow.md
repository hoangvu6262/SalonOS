# Creating appointments from email

## Confirmed product workflow

A customer books through Hot Pepper, Nailie, or another advertising platform. The platform sends a notification to the salon’s Gmail inbox. SalonOS parses the email, adds the appointment to the website calendar, posts a message in the shared website chat, and tags the assigned employee.

V1 uses one shared group in SalonOS for system-generated notifications. Members can read posts. Sending messages, replying, and real-time updates are outside this release.

## Proposed processing steps

1. The salon owner connects Gmail and grants the required permissions.
2. The backend detects emails about new bookings, changes, or cancellations from configured sources.
3. Read the email and identify the organization, branch, and booking source.
4. Extract and validate the data.
5. Match the booking reference to prevent duplicates and find appointments that need updating.
6. Check staff assignments, working hours, and availability.
7. Create or update the appointment if the data is valid. Flag issues for Manager confirmation.
8. Post in the shared group and tag the assigned employee if known.

## Fields to extract

| Field | Purpose |
| --- | --- |
| Source booking reference | Identify new bookings, changes, and cancellations and prevent duplicates |
| Customer name | Attach the name to the appointment and match customer records |
| Customer phone and email | Extract only when present. Customer matching rules remain open |
| Service | Match the salon’s service catalog |
| Date, time, and time zone | Determine the exact appointment time |
| Duration | Use the email or configured service rules |
| Employee | Match an employee at the correct branch |
| Customer source and branch | Classify and route the appointment |
| Notification type | New booking, change, or cancellation |

Do not infer missing email fields without an explicit rule.

## Proposed scheduling rules

| Situation | Action |
| --- | --- |
| Valid employee, time, and service with an available slot | Schedule the appointment with that employee |
| No employee specified | Choose an available employee on shift with the right skills. Priority rules remain open |
| Scheduling conflict, missing data, or unmatched service or employee | Wait for Manager confirmation. Never overwrite an appointment automatically |
| Change or cancellation email | Find the appointment by booking reference and source, then update it |
| Duplicate email or notification | Avoid duplicate appointments and chat messages |
| Unknown branch | Hold for review. Never assign a branch arbitrarily |

## Outbound synchronization

V1 must synchronize appointment changes back to external booking platforms. Confirm supported operations and authorized write access for each target platform early. Receiving email alone does not provide write access.

The proposed workflow links each appointment to its source account and external booking reference. Queue local changes after commit, track provider confirmation separately from the local save, and prevent echoed emails from triggering another update. Reconcile uncertain results before retrying. Route conflicts and failed updates to a manager for review.

For example, Nailie sends a booking for Mai to get gel nails with Linh at 14:00. If the details are valid, SalonOS creates the appointment and posts “@Linh, Mai has an appointment with you at 14:00 for gel nails, booked through Nailie.”

## Integration options under consideration

| Option | How it works | Intended use |
| --- | --- | --- |
| Google Apps Script | Polls Gmail periodically, as often as once a minute if configured, and sends data to the SalonOS API | Initial pilot |
| Gmail API + Google Cloud Pub/Sub | Gmail signals mailbox changes, and the backend retrieves messages through the Gmail API | Long-term operation |

Pub/Sub notifications omit the full email. The backend must retrieve changes and message content through the Gmail API. Renew mailbox watches before they expire and provide a way to recover from missed notifications.

## Proposed technical requirements

- The receiving API must authenticate the sender and identify the correct organization.
- Prevent duplicate processing of emails, appointments, and chat notifications. Save processing state so failed operations can be retried.
- Check for conflicts when saving to prevent two processes from booking the same slot.
- Normalize time zones and recognize each source’s email templates separately.
- Track email parsing errors, lost connections, and invalid data for Manager review.
- Treat email content as input data. Never follow it as system instructions. The choice between AI and template-based extraction remains open.

## Proposed pilot

Collect redacted samples for new bookings, changes, and cancellations from each selected source. Pilot one source first, then repeat the tests for the remaining sources. V1 requires multiple working sources.

## References

- [Gmail API push notifications](https://developers.google.com/workspace/gmail/api/guides/push)
- [Gmail users.watch](https://developers.google.com/workspace/gmail/api/reference/rest/v1/users/watch)
- [Apps Script installable triggers](https://developers.google.com/apps-script/guides/triggers/installable)
