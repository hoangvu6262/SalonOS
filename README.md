# SalonOS

The Operating System for Salons. SalonOS uses React, ASP.NET Core 10 with Clean Architecture, and PostgreSQL. The codebase follows a Database First approach and organizes features by use case.

## Getting started with Docker Compose

Start Docker Engine or Docker Desktop. The first build requires access to the container image registry, npm, and NuGet.

```bash
python3 scripts/setup-local.py
docker compose up --build
```

On Windows PowerShell use `python scripts/setup-local.py`. For optional Gmail StreamingPull, follow the [per-machine setup](docs/tech/integrations/gmail-integration.md#local-docker-on-macos-and-windows).

Open the web app at http://localhost:3000. Check API liveness at http://localhost:5023/health/live and readiness at http://localhost:5023/health/ready. Local PostgreSQL runs at localhost:55432 with the database `salonos` and application account `salonos_app`. The generated local `.env` file contains the password. Never commit it.

Compose starts PostgreSQL → SQL migrator → API → web. Liveness checks only the API. Readiness also checks database connectivity. The web app opens on the English/Vietnamese sign-in screen. [Provision an organization](server/README.md#provision-an-organization) and [set the account password](server/README.md#set-an-account-password) before signing in. The connection check remains available at [/status](http://localhost:3000/status).

Run `docker compose down` to stop the services and keep the data volume. Avoid volume removal options if you want to retain the database.

## Local development with Node and .NET

Use the Node version in `.nvmrc` and the .NET SDK version in `global.json`. Run these commands from the repository root.

```bash
python3 scripts/setup-local.py
docker compose up --build -d postgres migrator
dotnet restore server/SalonOS.sln
python3 scripts/dev-api.py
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
