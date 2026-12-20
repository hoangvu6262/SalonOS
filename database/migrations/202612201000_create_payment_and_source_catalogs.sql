-- Check scale before any numeric(p,s) coercion could silently round a fee.
CREATE TABLE public.payment_methods (
    organization_id uuid NOT NULL REFERENCES public.organizations(id),
    id uuid NOT NULL,
    name varchar(64) NOT NULL CHECK (name = btrim(name) AND name <> ''),
    normalized_name text GENERATED ALWAYS AS (upper(name)) STORED,
    note varchar(512) NOT NULL DEFAULT '' CHECK (note = btrim(note)),
    percentage numeric NOT NULL CHECK (percentage BETWEEN 0 AND 100 AND scale(percentage) <= 4),
    is_active boolean NOT NULL DEFAULT true,
    version bigint NOT NULL DEFAULT 1 CHECK (version > 0),
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (organization_id, id)
);

CREATE UNIQUE INDEX payment_methods_org_normalized_name_uidx
    ON public.payment_methods (organization_id, normalized_name);

CREATE TABLE public.customer_sources (
    organization_id uuid NOT NULL REFERENCES public.organizations(id),
    id uuid NOT NULL,
    name varchar(64) NOT NULL CHECK (name = btrim(name) AND name <> ''),
    normalized_name text GENERATED ALWAYS AS (upper(name)) STORED,
    note varchar(512) NOT NULL DEFAULT '' CHECK (note = btrim(note)),
    percentage numeric NOT NULL CHECK (percentage BETWEEN 0 AND 100 AND scale(percentage) <= 4),
    fixed_fee numeric NOT NULL CHECK (fixed_fee BETWEEN 0 AND 999999999999999.9999 AND scale(fixed_fee) <= 4),
    currency varchar(3),
    CHECK ((fixed_fee = 0 AND currency IS NULL)
        OR (fixed_fee > 0 AND currency IS NOT NULL AND currency ~ '^[A-Z]{3}$')),
    is_active boolean NOT NULL DEFAULT true,
    version bigint NOT NULL DEFAULT 1 CHECK (version > 0),
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (organization_id, id)
);

CREATE UNIQUE INDEX customer_sources_org_normalized_name_uidx
    ON public.customer_sources (organization_id, normalized_name);
