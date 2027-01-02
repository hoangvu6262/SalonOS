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

## SOS-206 source configuration and rollout

Stop older workers before applying [the routing migration](../../../database/migrations/202612221100_create_gmail_routing.sql) with the [dedicated migrator](../../../database/README.md). Deploy the matching API, Worker and web app. Existing and new connections start with no source enabled. The migration preserves credentials, history and checkpoints. Keep the old worker stopped during rollback. Use a corrective migration or a verified restore with matching keys.

1. Select **Gmail connections → Sources & Routing** on the mailbox. Shared routing requires organization-level `gmail.manage_routing`. A branch grant covers only its dedicated inboxes. Managing OAuth, sync or history requires `gmail.configure_connections` separately.
2. Select an active Customer Source from the organization's catalog and enable the provider. The operator needs the Catalogs feature and catalog access. Employee options require Employees and `employees.view`. Unsupported providers stay unavailable.
3. Add the provider's store ID, salon name or address and select the branch. Store IDs preserve leading zeros. For the observed SALON BOARD greeting, enter the full displayed salon name before 様, including any descriptive suffix. The available PDF has no reliable store ID or address fields. Only the greeting is extracted from this template. The routing rules can also consume IDs and addresses when supplied by a parser.
4. Map requested staff labels to employees. Check the employee's branch assignments on the visit date. Conflicting branches, an unknown store ID, ambiguous aliases or missing staff information require review. Explicit 指名なし allows an unassigned candidate when the branch is resolved.
5. Save the settings. A conflict means another change won. Reload to discard the current draft and inspect the latest configuration. Disabling a provider or deactivating its Customer Source stops new results. Changes do not reset the Gmail checkpoint or replay completed deliveries.

### SOS-301 service mapping and rollout

Pause the worker and apply the [permission migration](../../../database/migrations/202612230200_add_service_access.sql) and [service and schedule migration](../../../database/migrations/202612230300_create_services_and_availability.sql) with the dedicated migrator. Deploy the matching API and web app. For recovery, use a corrective migration or verified restore with compatible services.

1. Check the [new grants](../../superpowers/specs/2026-12-23-sos-301-design.md#5-authorization-and-isolation). Existing active CEO templates with the complete prior catalog receive the new permissions. Review and grant access explicitly to other existing roles. New organizations use the updated templates.
2. Enable Services, Availability and Employees. Configure the organization catalog and cleanup default, then enable offerings and assign qualified employees at each branch. Check weekly hours and dated exceptions in the branch time zone.
3. Under **Gmail connections → Sources & Routing → Service mapping**, use an account with routing, catalog access and service read permission for the mailbox scope. Select the branch and map the exact parsed provider label to one or more enabled offerings. SALON BOARD may combine menu and coupon text. Save before resuming the updated worker.
4. Review new results under **Parsed emails**. Unknown labels, incomplete durations and unavailable requested staff require review. A corrected mapping applies to subsequent mail. Historical outcomes remain intact. SOS-306 owns replay, and SOS-302 owns booking writes and conflicts.

### Read parsed emails

Apply the [booking read permission migration](../../../database/migrations/202612230100_add_gmail_view_bookings.sql) with the routing migration. New CEO roles receive the full permission catalog. For existing roles the migration extends only active CEO templates that still hold every prior permission. Assign `gmail.view_bookings` separately to other readers. A branch grant covers its dedicated mailboxes. Shared inboxes require organization access even when a result maps to one branch.

Open **Gmail connections → ⋮ → Parsed emails**. Search by booking reference, filter by status and expand a result to see the appointment in salon time, the routing result, amounts and any review reason. The view reads stored results and never changes appointments. Existing records may lack routing fields. Internal employee and source names require their respective feature and read permissions.

Under `/api/v1/organizations/{organizationId}/gmail-connections`, `GET booking-inboxes` lists authorized mailboxes. `GET {id}/bookings` accepts a reference substring in `search`, optional `status` (`Parsed` or `NeedsReview`) and one-based `page` with 20 results per page. Use `branchId` for a branch scope. The response excludes raw mail and ignored messages.

### Production readiness

**Production imports are paused.** The forwarded PDF provides a subject and sender example, without the original authentication evidence. No production `ISalonBoardEvidence` adapter is registered. Watch renewal continues. A paused run records `Stopped` and preserves the last successful checkpoint. Before release, the mailbox administrator must provide redacted originals under [Q04–Q05](../../planning/pending-business-questions.md). Validate a trusted receiving-system verification adapter and the original template, then update the server capability and verify both acceptance and rejection with a dedicated mailbox. Never enable the synthetic evidence adapter used by tests.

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

First link and enable SALON BOARD under Sources & Routing. For the example above, map the synthetic alias 田中 to one eligible employee, or use 指名なし with a dedicated inbox. Check sync history for a parsed booking or a review outcome. To disable the local exception, clear the sender, restore Production and recreate the worker using the same command.

Development also accepts inline forwards from that exact test sender with a subject containing `予約`, including `Fwd: 【ポイント利用明日】予約連絡`. Forward as a new message, not an attached .eml. The [redacted regression test](../../../server/tests/SalonOS.Application.Tests/Gmail/SalonBoardParserTests.cs) covers multiline labels, the coupon title, duration and totals from a forwarded example. The original MIME and sender authenticity remain unverified. No customer name or coupon description is stored.

Replaying a Gmail message ID skips it. After a booking is parsed, a different message with the same reference in that inbox goes to review so changes are retained. Other inboxes are evaluated independently.

### Google Pub/Sub StreamingPull

Gmail Watch publishes mailbox changes to the topic. The always-on Worker consumes the subscription through [StreamingPull](https://cloud.google.com/pubsub/docs/pull). No incoming webhook or tunnel is required. The Gmail OAuth callback remains necessary for mailbox consent.

1. Enable Gmail and Pub/Sub APIs in the OAuth client's Google Cloud project. Keep the existing topic and grant `gmail-api-push@system.gserviceaccount.com` Pub/Sub Publisher on that topic. Keep other publishers restricted.
2. Create a **Pull** subscription on this topic. Use one subscription per independent environment or developer database. Replicas sharing a database should share the subscription. Grant the Worker's identity `roles/pubsub.subscriber` on that subscription.
3. Set `GMAIL_TOPIC=projects/PROJECT/topics/TOPIC` and `GMAIL_PULL_SUBSCRIPTION=projects/PROJECT/subscriptions/SUBSCRIPTION`. Native Worker configuration uses `Gmail__Topic` and `Gmail__PullSubscription`. Empty subscription disables the listener. Manual sync and six-hour recovery remain available.
4. Use [Application Default Credentials](https://cloud.google.com/docs/authentication/set-up-adc-local-dev-environment). For production attach a workload identity with subscription access. Never use the OAuth web client JSON as a Worker credential.

#### Local Docker on macOS and Windows

Complete the [local configuration](../../../README.md#local-configuration). Use Docker Desktop with Linux containers and run `gcloud auth application-default login` on the host. Use an account with subscriber access as described above.

If the development subscription does not exist, sign in with `gcloud auth login` using an account with permission to create subscriptions and attach them to the topic. Replace PROJECT, TOPIC and SUBSCRIPTION with your identifiers and run the command once. Grant subscriber access to the Worker identity.

```sh
gcloud pubsub subscriptions create projects/PROJECT/subscriptions/SUBSCRIPTION --topic=projects/PROJECT/topics/TOPIC
```

In the root `.env`, set the topic and subscription to their full resource names and uncomment the two mount settings. For macOS, replace the example path with the absolute path to your ADC file under `$HOME/.config/gcloud/`.

```dotenv
GMAIL_TOPIC=projects/PROJECT/topics/TOPIC
GMAIL_PULL_SUBSCRIPTION=projects/PROJECT/subscriptions/SUBSCRIPTION
GMAIL_ADC_FILE=/Users/NAME/.config/gcloud/application_default_credentials.json
COMPOSE_FILE=compose.yaml:compose.gmail-local.yaml
```

On native Windows, use the absolute path to `%APPDATA%\gcloud\application_default_credentials.json` with forward slashes and set `COMPOSE_FILE=compose.yaml;compose.gmail-local.yaml`. If you already use a custom Compose file list, append the overlay to that list. Run `docker compose config --quiet` to validate the configuration.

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
