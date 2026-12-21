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

## SOS-205 setup and operations

The [connection design](../../superpowers/specs/2026-12-21-sos-205-design.md) covers SALON BOARD candidates. Sender and subject filters narrow downloads. They do not authenticate a booking. No appointment is created by this worker.

1. Configure a Google OAuth web client for the Gmail API. Register the exact external callback URL. Compose defaults to `http://localhost:3000/api/v1/gmail/oauth/callback`. For deployment use the public HTTPS origin that serves the web app and proxies the API. Use a dedicated test inbox and review [Google's consent flow](https://developers.google.com/identity/protocols/oauth2/web-server) and [read-only scope](https://developers.google.com/workspace/gmail/api/auth/scopes) before production.
2. Supply `GMAIL_CLIENT_ID`, `GMAIL_CLIENT_SECRET` and `GMAIL_REDIRECT_URI` to Compose through private configuration. Never commit the client secret. Set `GMAIL_POLL_SECONDS` to adjust the default 60-second interval. A missing OAuth configuration leaves the worker idle. Native processes use the matching .NET configuration keys `Gmail__ClientId`, `Gmail__ClientSecret`, `Gmail__RedirectUri`, `Gmail__PollSeconds` and `Gmail__KeyDirectory`.
3. Apply [the Gmail migration](../../../database/migrations/202612211100_create_gmail_connections.sql) through the [dedicated migrator](../../../database/README.md). Compose starts the API and worker after migration. Preserve the shared `gmail_keys` volume across restarts. Restrict its access, encrypt storage and protect backups separately from database backups. Loss of the key ring requires fresh authorization. Do not expose callback query strings in upstream request logs.
4. From Gmail connections select a scope and initial date, then consent with Google. Check sync history after the first poll or use Sync now. A disabled connection retains its credentials. Reconnect uses the original mailbox. Disconnect deletes local credentials and attempts revocation. If revocation fails, remove the grant in the Google account.
5. Keep the worker stopped during recovery. Restore the matching database and key ring or apply a corrective migration. Preserve migration history. Resume from the last completed checkpoint. An [expired history cursor](https://developers.google.com/workspace/gmail/api/guides/sync) triggers a paginated scan from the configured start date with delivery deduplication.

The provisional parser reads UTF-8 plain text or simple HTML with Japanese field labels. Shared inboxes retain local visit times for branch review. Real MIME, authenticated sender rules and changes or cancellations still require redacted samples under [Q04 and Q05](../../planning/pending-business-questions.md). Treat test fixtures as synthetic evidence only.

### Local sender test

Set `GMAIL_WORKER_ENVIRONMENT=Development` and `GMAIL_TEST_SENDER` to one exact sender address in the private local `.env`, then run `docker compose up -d --build --no-deps worker`. This affects all inboxes handled by this local worker. Use synthetic data only. The From header is a filter, not proof of identity. Production ignores the override.

Send a new plain-text message from that address to the connected inbox with subject `新規予約 TEST-001` and the following body. Existing checkpoints do not replay earlier messages.

```text
予約番号：TEST-001
来店日時：2027年1月5日(火) 13:00
所要時間目安：1時間30分
メニュー：ジェルネイル
指名スタッフ：田中
```

Check sync history for a parsed branch booking or a shared inbox item requiring review. To disable, clear the sender, restore Production and recreate the worker using the same command.

Development also accepts inline forwards from that exact test sender with a subject containing `予約`, including `Fwd: 【ポイント利用明日】予約連絡`. Forward as a new message, not an attached .eml. The [redacted regression test](../../../server/tests/SalonOS.Application.Tests/Gmail/SalonBoardParserTests.cs) covers multiline labels, the coupon title, duration and totals from a forwarded example. The original MIME and sender authenticity remain unverified. No customer name or coupon description is stored.

Replaying a Gmail message ID skips it. After a booking is parsed, a different message with the same reference in that inbox goes to review so changes are retained. Other inboxes are evaluated independently.
