# SalonOS

The Operating System for Salons. SalonOS uses React, ASP.NET Core 10 with Clean Architecture, and PostgreSQL. The codebase follows a Database First approach and organizes features by use case.

## Local configuration

From the repository root, copy `.env.example` to `.env` if the file is missing. Use `cp .env.example .env` on macOS or Linux, or `Copy-Item .env.example .env` in PowerShell.

Set `SALONOS_DB_PASSWORD` and `SALONOS_APP_PASSWORD` to two different random values. Use a password manager to generate at least 32 characters each using letters, digits, `-` and `_`. Keep the existing passwords if you reuse a PostgreSQL volume. Never commit `.env`.

## Getting started with Docker Compose

Start Docker Engine or Docker Desktop. The first build requires access to the container image registry, npm, and NuGet.

```bash
docker compose config --quiet
docker compose up --build
```

For optional Gmail StreamingPull, follow the [per-machine setup](docs/tech/integrations/gmail-integration.md#local-docker-on-macos-and-windows).

Open the web app at http://localhost:3000. Check API liveness at http://localhost:5023/health/live and readiness at http://localhost:5023/health/ready. Local PostgreSQL runs at localhost:55432 with the database `salonos` and application account `salonos_app`. Its password is `SALONOS_APP_PASSWORD` in `.env`.

Compose starts PostgreSQL → SQL migrator → API → web. Liveness checks only the API. Readiness also checks database connectivity. The web app opens on the English/Vietnamese sign-in screen. [Provision an organization](server/README.md#provision-an-organization) and [set the account password](server/README.md#set-an-account-password) before signing in. The connection check remains available at [/status](http://localhost:3000/status).

Run `docker compose down` to stop the services and keep the data volume. Avoid volume removal options if you want to retain the database.

## Local development with Node and .NET

Use the Node version in `.nvmrc` and the .NET SDK version in `global.json`. Complete the [local configuration](#local-configuration) and run these commands from the repository root.

```bash
docker compose up --build -d postgres migrator
dotnet restore server/SalonOS.sln
```

Set `ConnectionStrings__SalonOS` in the API terminal using the database port and application password from `.env`. For Bash or Zsh, run

```bash
db_port=$(sed -n 's/^SALONOS_DB_PORT=//p' .env | tr -d '\r')
app_password=$(sed -n 's/^SALONOS_APP_PASSWORD=//p' .env | tr -d '\r')
export ConnectionStrings__SalonOS="Host=localhost;Port=$db_port;Database=salonos;Username=salonos_app;Password=$app_password"
```

For PowerShell, run

```powershell
$dbLines = Get-Content .env | Where-Object { $_ -match '^SALONOS_(DB_PORT|APP_PASSWORD)=' }
$dbSettings = ConvertFrom-StringData ($dbLines -join "`n")
$env:ConnectionStrings__SalonOS = "Host=localhost;Port=$($dbSettings.SALONOS_DB_PORT);Database=salonos;Username=salonos_app;Password=$($dbSettings.SALONOS_APP_PASSWORD)"
```

Start the API in that terminal. The launch profile uses port 5023 by default. Append `--urls http://localhost:PORT` to override it.

```bash
dotnet run --project server/src/SalonOS.Api --launch-profile SalonOS.Api
```

Open a second terminal.

```bash
cd client/web
npm ci
npm run dev
```

Vite proxies `/health`, `/api`, and `/hubs` to the backend. If you change ports, update the root `.env` and `client/web/.env.local` using `client/web/.env.example` as a guide. All `VITE_*` settings are public. Keep secrets out of them.

## Checks

```bash
dotnet build server/SalonOS.sln
dotnet test server/SalonOS.sln
npm --prefix client/web run lint
npm --prefix client/web run build
docker compose config --quiet
```

## Project structure

| Folder | Purpose |
| --- | --- |
| client/web | React frontend, MUI, regular SCSS, and shared component and utility folders directly under src |
| server/src | Api, Application, Domain, Infrastructure, Worker |
| server/tests | Use case and dependency boundary tests |
| server/tools | SQL migrator and organization provisioning CLI |
| database | SQL migrations, functions, views, seeds |
| docker | Dockerfiles, nginx, and local PostgreSQL initialization |
| docs | Requirements, architecture, and development rules |

## Current scope

The project includes health checks, PostgreSQL organization and branch data, administrator provisioning, sign-in with active organization membership checks, a worker host with no jobs, a SQL migrator with checksums, history and locking, and Docker Compose. Scoped permissions, branch switching, salon workflows and Gmail integration are still pending. The DocumentProcessing project will be needed once document export is implemented.

PostgreSQL is the default database. Local setup gives the migrator an administrator account. Production requires separate provisioning, restricted privileges, HTTPS, backup and restore procedures, and operational monitoring. Images and packages are pinned to baseline versions. Apply appropriate patches before production deployment.

See the [documentation](docs/README.md), [architecture](docs/tech/backend/clean-architecture.md), [Database First guide](database/README.md), and [development rules](AGENTS.md).
