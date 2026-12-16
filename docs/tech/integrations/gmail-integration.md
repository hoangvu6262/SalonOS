# Gmail integration

## Connection and source settings

Allow authorized members to connect, reconnect, disable and disconnect multiple Gmail accounts per organization. Bind each account to a branch or use shared routing. Show the configured scope, enabled sources, connection status, last successful import and actionable errors. Keep incoming and outgoing permissions separate.

Use Google OAuth and request only the permissions required for enabled features. Do not collect Gmail passwords. The [Gmail scopes](https://developers.google.com/workspace/gmail/api/auth/scopes) distinguish reading, metadata and sending. Read access for message bodies extends beyond a sender filter. Explain this at consent and prefer a dedicated booking inbox. Check Google verification requirements before production.

## Proposed processing safeguards

1. Apply the enabled source list to [Gmail message queries](https://developers.google.com/workspace/gmail/api/reference/rest/v1/users.messages/list) before downloading bodies. A label or sender match is only a candidate.
2. Validate sender authenticity, event template and expected identifiers. Treat mail as untrusted data. A forwarded subject or quoted sender alone is insufficient. Exclude unrelated mail and marketing.
3. Apply [branch routing](../../business/email-booking-workflow.md). Isolate mailboxes and mapping rules by organization. Quarantine ambiguous events for authorized review.
4. Deduplicate retries by connection and message ID. Reconcile copies across inboxes by organization, provider account, external booking reference and event identity. Preserve legitimate updates to the same booking.
5. Persist processing results and retry transient failures with backoff. Resume from the last successful checkpoint after reconnecting. Exclude secrets, raw messages and customer details from routine logs.

Choose polling or [Gmail push notifications](https://developers.google.com/workspace/gmail/api/guides/push) in SOS-205. With push delivery, plan for [watch renewal](https://developers.google.com/workspace/gmail/api/reference/rest/v1/users/watch) and recovery after missed events.
