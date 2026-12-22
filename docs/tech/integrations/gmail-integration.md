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

SOS-205 uses [Gmail push notifications](https://developers.google.com/workspace/gmail/api/guides/push), [watch renewal](https://developers.google.com/workspace/gmail/api/reference/rest/v1/users/watch) and periodic reconciliation for missed events.

## SOS-205 setup and operations

The [connection design](../../superpowers/specs/2026-12-21-sos-205-design.md) covers SALON BOARD candidates. Sender and subject filters narrow downloads. They do not authenticate a booking. No appointment is created by this worker.

1. Configure a Google OAuth web client for the Gmail API. Register the exact external callback URL. Compose defaults to `http://localhost:3000/api/v1/gmail/oauth/callback`. For deployment use the public HTTPS origin that serves the web app and proxies the API. Use a dedicated test inbox and review [Google's consent flow](https://developers.google.com/identity/protocols/oauth2/web-server) and [read-only scope](https://developers.google.com/workspace/gmail/api/auth/scopes) before production.
2. Supply `GMAIL_CLIENT_ID`, `GMAIL_CLIENT_SECRET` and `GMAIL_REDIRECT_URI` to Compose through private configuration. Never commit the client secret. Set `GMAIL_RECONCILE_SECONDS` to adjust the default six-hour recovery interval. The worker checks the local durable queue every five seconds. A missing OAuth configuration leaves the worker idle. Native processes use the matching .NET configuration keys `Gmail__ClientId`, `Gmail__ClientSecret`, `Gmail__RedirectUri`, `Gmail__ReconcileSeconds` and `Gmail__KeyDirectory`.
3. Apply [the Gmail migration](../../../database/migrations/202612211100_create_gmail_connections.sql) through the [dedicated migrator](../../../database/README.md). Compose starts the API and worker after migration. Preserve the shared `gmail_keys` volume across restarts. Restrict its access, encrypt storage and protect backups separately from database backups. Loss of the key ring requires fresh authorization. Do not expose callback query strings in upstream request logs.
4. From Gmail connections select a scope and initial date, then consent with Google. Check sync history after the initial import or use Sync now. A disabled connection retains its credentials. Reconnect uses the original mailbox. Disconnect deletes local credentials and attempts revocation. If revocation fails, remove the grant in the Google account.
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

### Google Pub/Sub StreamingPull

Gmail Watch publishes mailbox changes to the topic. The always-on Worker consumes the subscription through [StreamingPull](https://cloud.google.com/pubsub/docs/pull). No incoming webhook or tunnel is required. The Gmail OAuth callback remains necessary for mailbox consent.

1. Enable Gmail and Pub/Sub APIs in the OAuth client's Google Cloud project. Keep the existing topic and grant `gmail-api-push@system.gserviceaccount.com` Pub/Sub Publisher on that topic. Keep other publishers restricted.
2. Create a **Pull** subscription on this topic. Use one subscription per independent environment or developer database. Replicas sharing a database should share the subscription. Grant the Worker's identity `roles/pubsub.subscriber` on that subscription.
3. Set `GMAIL_TOPIC=projects/PROJECT/topics/TOPIC` and `GMAIL_PULL_SUBSCRIPTION=projects/PROJECT/subscriptions/SUBSCRIPTION`. Native Worker configuration uses `Gmail__Topic` and `Gmail__PullSubscription`. Empty subscription disables the listener. Manual sync and six-hour recovery remain available.
4. Use [Application Default Credentials](https://cloud.google.com/docs/authentication/set-up-adc-local-dev-environment). For production attach a workload identity with subscription access. Never use the OAuth web client JSON as a Worker credential.

#### Local Docker on macOS and Windows

Use Docker Desktop with Linux containers. Run Google Cloud CLI and Python in the same environment as Compose. For native Windows use PowerShell. Authenticate once on each computer with `gcloud auth application-default login`. The optional subscription creation command also requires `gcloud auth login` and permission to list and create subscriptions and attach them to the topic. The script does not grant IAM roles.

On a fresh checkout, supply the full development topic. Replace PROJECT and TOPIC in the commands below. Omit `--create-subscription` when the subscription is already provisioned. Without that flag setup only changes local files.

```powershell
python scripts/setup-local.py --topic projects/PROJECT/topics/TOPIC --create-subscription
```

```bash
python3 scripts/setup-local.py --topic projects/PROJECT/topics/TOPIC --create-subscription
```

Setup reads the topic from `.env` on subsequent runs. It uses TOPIC-local on macOS and TOPIC-windows on Windows. Set a unique custom `GMAIL_PULL_SUBSCRIPTION` for additional independent databases. Setup detects the ADC file in the standard gcloud directory under the home directory on macOS and under APPDATA on Windows. Compose file lists use a colon on macOS and a semicolon on native Windows. If ADC is missing, authenticate and rerun setup. Custom Compose file lists need to include the overlay manually.

Supply Gmail OAuth settings separately on a new machine. Keep local database passwords, ADC files and key rings private. For a fresh stack run `docker compose up -d --build` and connect the mailbox in SalonOS. For an existing stack use the Worker commands below.

The [local overlay](../../../compose.gmail-local.yaml) mounts the file read-only in the Worker alone. Ensure its container user can read it. Keep this overlay out of production. Run from the repository root.

```sh
docker compose up -d --build --no-deps worker
docker compose logs -f worker
```

Check for listener startup and subsequent errors. A startup log alone does not confirm IAM access. Send a fresh test booking to an active inbox and verify an automatic run and the scoped notification without clicking Sync now. If Watch has never been registered, run one manual sync first. Remove the obsolete cloud push subscription only after verifying delivery and checking other consumers.

The Worker acknowledges valid deliveries after the scoped database update. A failed write requests redelivery. Malformed messages are discarded with a warning. A stale history ID or inactive connection requires no work. The Worker preserves checkpoints, renews watches daily and reconciles every `GMAIL_RECONCILE_SECONDS` (default 21600). Monitor subscription backlog and Worker warnings when troubleshooting.

Disable stops local processing and renewal immediately. A remote watch may remain registered until expiration, because a mailbox can be connected to multiple organizations. In the meantime pushes for inactive connections are ignored. Enable/reconnect registers a new watch and resumes the checkpoint. Disconnect retains history and revokes the grant as before. The six-hour interval is independent of the five-second database queue check.

Apply `202612221000_gmail_push_and_notifications.sql` through the migration runner before starting the updated services. The API listens for committed PostgreSQL recipient changes and sends SignalR invalidation hints. The browser reloads notification data through the current authenticated scope. The Gmail Connections workspace subscribes to authorized organization/branch invalidation hints and reloads the list and open history after connection or sync state changes. The bell shows the latest 50 notices and the total unread count for that scope. Parsed and review candidates produce localized notices for accounts with notifications.read at the actual connection scope. Reading a notice updates only that account. No email is sent by this feature. Live StreamingPull verification requires configured Google Cloud resources.
