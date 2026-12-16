CREATE TABLE public.organizations (
    id uuid PRIMARY KEY,
    name text NOT NULL CHECK (name ~ '[^[:space:]]')
);

-- Accounts are global. Authentication credentials and provider identities belong to SOS-103.
CREATE TABLE public.accounts (
    id uuid PRIMARY KEY,
    email text NOT NULL UNIQUE CHECK (email = lower(btrim(email)) AND email <> '')
);

CREATE TABLE public.organization_members (
    organization_id uuid NOT NULL REFERENCES public.organizations (id),
    id uuid NOT NULL,
    account_id uuid NOT NULL REFERENCES public.accounts (id),
    is_active boolean NOT NULL DEFAULT true,
    is_initial_administrator boolean NOT NULL DEFAULT false,
    PRIMARY KEY (organization_id, id),
    UNIQUE (organization_id, account_id)
);

CREATE INDEX organization_members_account_idx ON public.organization_members (account_id);
-- Preserve the bootstrap identity for migration to scoped roles in SOS-104.
CREATE UNIQUE INDEX organization_initial_administrator_idx
    ON public.organization_members (organization_id) WHERE is_initial_administrator;

CREATE FUNCTION public.is_known_time_zone(zone_name text)
RETURNS boolean
LANGUAGE sql STABLE STRICT
AS $$
    SELECT EXISTS (
        SELECT 1 FROM pg_catalog.pg_timezone_names WHERE name = zone_name
    )
$$;

CREATE TABLE public.branches (
    organization_id uuid NOT NULL REFERENCES public.organizations (id),
    id uuid NOT NULL,
    name text NOT NULL CHECK (name ~ '[^[:space:]]'),
    time_zone text NOT NULL CHECK (public.is_known_time_zone(time_zone)),
    PRIMARY KEY (organization_id, id),
    UNIQUE (organization_id, name)
);

-- Both references share the same organization, including on updates and direct SQL writes.
CREATE TABLE public.branch_members (
    organization_id uuid NOT NULL,
    branch_id uuid NOT NULL,
    member_id uuid NOT NULL,
    PRIMARY KEY (organization_id, branch_id, member_id),
    FOREIGN KEY (organization_id, branch_id)
        REFERENCES public.branches (organization_id, id),
    FOREIGN KEY (organization_id, member_id)
        REFERENCES public.organization_members (organization_id, id)
);

CREATE INDEX branch_members_member_idx ON public.branch_members (organization_id, member_id);
