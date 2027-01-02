# SalonOS Server

The server is a .NET 10 modular monolith built with Clean Architecture. Application groups use cases by feature. The server supports health checks, organization provisioning and account sessions.

| Project | Dependencies |
| --- | --- |
| Domain | No other projects |
| Application | Domain |
| Infrastructure | Application, Domain |
| Api | Application and Infrastructure at the composition root |
| Worker | Application, Infrastructure |
| DatabaseMigrator | Npgsql, runs separately with a schema management account |
| ProvisionOrganization | Application and Infrastructure at the composition root |

The health controller stays thin. Readiness calls an Application abstraction, and Infrastructure checks connectivity through EF Core. Domain depends on neither EF nor HTTP. DbContext never calls EnsureCreated or Migrate.

From the repository root, run `dotnet build server/SalonOS.sln` and `dotnet test server/SalonOS.sln`. Follow the [local API setup](../README.md#local-development-with-node-and-net) to prepare the database and run the API. For Gmail processing, see the [Worker setup](../docs/tech/integrations/gmail-integration.md#local-docker-on-macos-and-windows).

## Provision an organization

Run the [SQL migrations](../database/README.md) first. An operator sets `SALONOS_PROVISION_CONNECTION` to an Npgsql connection string for the intended database using a protected environment variable. The local runtime account has the required data permissions. Keep credentials out of arguments and source control.

Choose a new organization UUID once and retain it for retries. Replace the example values with the organization ID, organization name, first branch name, IANA time zone and administrator email.

```bash
dotnet run --project server/tools/SalonOS.ProvisionOrganization -- 04f15524-a870-4494-9177-f58c96df9f7e "Example Salon" "Main" Asia/Tokyo admin@example.com
```

The CLI prints the organization, branch, account and membership IDs after one atomic save. The same transaction creates enabled V1 feature settings, editable CEO, Manager and Staff role templates, and the creator's organization-scope CEO assignment. A duplicate organization ID fails without replacing its administrator. An account with the same trimmed, lowercased email is reused across organizations. Check the address with the owner before provisioning.

Existing credentials stay intact. Never authorize a request by email or a role display name. Organization administration is defined by the current organization-scope `administration.manage_access` permission.

## Set an account password

Use the same protected `SALONOS_PROVISION_CONNECTION` as above. A trusted operator must verify the account owner's identity and the exact account UUID before enrollment or recovery. Use the **administrator account UUID** printed by the CLI. A membership or organization UUID will fail. A shared account uses the same password across all organizations. Adding another membership does not require a password reset.

```bash
dotnet run --project server/tools/SalonOS.ProvisionOrganization -- --set-password <account-uuid>
```

Replace the placeholder with the actual UUID. Enter 15–256 characters at the hidden prompt. For automation, pass one line over protected standard input. Keep secrets out of shell arguments and logs. The CLI stores an ASP.NET Identity password hash. Repeating the operation replaces the credential and revokes all its sessions in one transaction. There is no public enrollment endpoint or default password.

## Account sessions

Serve the web app and API on the same origin. Use HTTPS in production. The cookie is HttpOnly, SameSite Strict and Secure outside local HTTP development. Use the Vite or Compose proxy locally. The shared Axios client sets `X-SalonOS-Request: 1` for the same-origin API. The server requires this header on unsafe HTTP methods. Keep cross-origin credentialed access disabled.

| Endpoint | Behavior |
| --- | --- |
| `POST /api/auth/login` | Accepts email and password as JSON. Requires an active membership, replaces the current browser session and returns the session snapshot in the common success envelope. Invalid credentials or absent memberships produce an error envelope with 401. The API allows 30 attempts per remote IP per minute per process, then returns 429. |
| `GET /api/auth/session` | Returns the account ID, email, absolute expiry and current organization IDs, names and membership IDs in the common success envelope. Missing, expired or revoked sessions and accounts without active memberships produce 401. |
| `POST /api/auth/logout` | Revokes the presented session, clears its cookie and returns a nullable-data success envelope with 200 even if the session has already ended. |

Sessions have a fixed eight-hour lifetime. The browser receives an opaque random token. PostgreSQL holds only its SHA-256 digest, credential reference and expiry. New sign-ins prune expired sessions. Protected requests check expiry and active memberships against PostgreSQL before reaching controllers. Health endpoints remain public. Organization-specific endpoints must still check the requested organization and applicable permissions. Behind a proxy, configure per-client limits at the trusted edge because the API may see a shared proxy address.

See [database verification](../database/README.md#verify-organization-storage) and [Clean Architecture](../docs/tech/backend/clean-architecture.md).

## Scoped authorization

After selecting an organization and optional branch, call `GET /api/v1/organizations/{organizationId}/access`. The response lists current enabled features, effective permissions and source assignments. Role, assignment, feature and permission-audit administration APIs live under the same organization-scoped V1 route. They read the actor from the verified session and never accept an account ID from the request body.

Application use cases must call the shared access evaluator with the actual organization, branch, feature, permission and resource owner. The API response is suitable for hiding unavailable interface elements, but it is not proof of authorization; every operation rechecks PostgreSQL state. Role, assignment and feature mutations use expected versions, serialize administrator-affecting writes and write their audit event in the same transaction.

### Workspace and assignment reads

Both routes use the `/api/v1/organizations/{organizationId}` prefix and the common response envelope.

| Route | Response and access |
| --- | --- |
| `GET /my-branches` | Returns branch ID, name and time zone for links to the current active member. An organization role alone does not add branches. |
| `GET /role-assignment-options` | Returns active member IDs, emails and eligible branches. Requires organization-scope `administration.manage_access`. Members without roles or branches remain eligible for organization assignments. |

## Payroll code catalog

The organization-scoped prefix is `/api/v1/organizations/{organizationId}/payroll-codes`. The API requires Payroll to be enabled and `payroll.manage_codes` at organization scope. It uses the existing business response and validation envelopes.

| Request | Behavior |
| --- | --- |
| `GET /payroll-codes?search=...` | List active and retired codes and their latest configured terms. |
| `POST /payroll-codes` | Create a code and its first revision in one transaction. |
| `GET /payroll-codes/{id}/revisions` | Read immutable rates in descending effective-date order. |
| `PUT /payroll-codes/{id}` | Update description using the expected code version. |
| `POST /payroll-codes/{id}/revisions` | Append later-dated rates using the expected code version. |
| `POST /payroll-codes/{id}/retire` | Retire a code using the expected code version and retain history. |

Apply `202612171200_create_payroll_codes.sql` with the standalone SQL migrator. It registers the management permission and starts the catalog empty for every organization. Money and percentage fields use decimal strings on the wire. Employee assignments in SOS-202 must retain organization ID, payroll code ID and rate revision ID to keep prior terms intact.
