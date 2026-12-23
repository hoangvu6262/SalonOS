CREATE TABLE public.gmail_booking_sources (
    organization_id uuid NOT NULL,
    connection_id uuid NOT NULL,
    provider text NOT NULL CHECK (btrim(provider) <> ''),
    customer_source_id uuid NOT NULL,
    enabled boolean NOT NULL DEFAULT false,
    PRIMARY KEY (organization_id, connection_id, provider),
    FOREIGN KEY (organization_id, connection_id)
        REFERENCES public.gmail_connections(organization_id, id) ON DELETE CASCADE,
    FOREIGN KEY (organization_id, customer_source_id)
        REFERENCES public.customer_sources(organization_id, id)
);

CREATE TABLE public.gmail_branch_mappings (
    organization_id uuid NOT NULL,
    connection_id uuid NOT NULL,
    provider text NOT NULL,
    id uuid NOT NULL,
    branch_id uuid NOT NULL,
    store_id text,
    salon_name text,
    address text,
    PRIMARY KEY (organization_id, connection_id, provider, id),
    FOREIGN KEY (organization_id, connection_id, provider)
        REFERENCES public.gmail_booking_sources ON DELETE CASCADE,
    FOREIGN KEY (organization_id, branch_id) REFERENCES public.branches(organization_id, id),
    CHECK (coalesce(nullif(btrim(store_id), ''), nullif(btrim(salon_name), ''),
        nullif(btrim(address), '')) IS NOT NULL),
    CHECK (store_id IS NULL OR (store_id = btrim(store_id) AND store_id <> '')),
    UNIQUE (organization_id, connection_id, provider, store_id)
);

CREATE TABLE public.gmail_staff_aliases (
    organization_id uuid NOT NULL,
    connection_id uuid NOT NULL,
    provider text NOT NULL,
    employee_id uuid NOT NULL,
    alias text NOT NULL CHECK (btrim(alias) <> ''),
    normalized_alias text NOT NULL CHECK (btrim(normalized_alias) <> ''),
    PRIMARY KEY (organization_id, connection_id, provider, employee_id, normalized_alias),
    FOREIGN KEY (organization_id, connection_id, provider)
        REFERENCES public.gmail_booking_sources ON DELETE CASCADE,
    FOREIGN KEY (organization_id, employee_id) REFERENCES public.employees(organization_id, id)
);
