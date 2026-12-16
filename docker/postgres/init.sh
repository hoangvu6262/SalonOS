#!/bin/sh
set -eu
# psql reads the runtime password from the container environment, not SQL literals.
psql --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" --set ON_ERROR_STOP=1 <<'SQL'
\getenv runtime_password SALONOS_APP_PASSWORD
SELECT format('CREATE ROLE salonos_app LOGIN PASSWORD %L', :'runtime_password') \gexec
GRANT CONNECT ON DATABASE salonos TO salonos_app;
GRANT USAGE ON SCHEMA public TO salonos_app;
ALTER DEFAULT PRIVILEGES IN SCHEMA public GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO salonos_app;
ALTER DEFAULT PRIVILEGES IN SCHEMA public GRANT USAGE, SELECT ON SEQUENCES TO salonos_app;
SQL
