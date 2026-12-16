-- Foundation only. No business tables or sample customer data.
-- Roll forward with a new SQL file after this migration has been applied.
CREATE SCHEMA salonos_migrations;
REVOKE ALL ON SCHEMA salonos_migrations FROM PUBLIC;
CREATE TABLE salonos_migrations.schema_history (
    file_name text PRIMARY KEY,
    checksum text NOT NULL,
    applied_at timestamptz NOT NULL DEFAULT now(),
    duration_ms bigint NOT NULL
);
