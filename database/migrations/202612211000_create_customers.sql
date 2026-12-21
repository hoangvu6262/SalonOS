CREATE TABLE public.customers (
    organization_id uuid NOT NULL,
    branch_id uuid NOT NULL,
    id uuid NOT NULL,
    customer_code bigint GENERATED ALWAYS AS IDENTITY,
    full_name text NOT NULL CHECK (full_name = btrim(full_name) AND full_name <> ''),
    phone text CHECK (phone = btrim(phone)),
    email text CHECK (email = btrim(email) AND email <> ''),
    normalized_phone text GENERATED ALWAYS AS (regexp_replace(phone, '[[:space:]().-]', '', 'g')) STORED,
    normalized_email text GENERATED ALWAYS AS (lower(email)) STORED,
    acquisition_source_id uuid,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (organization_id, branch_id, id),
    UNIQUE (organization_id, branch_id, customer_code),
    FOREIGN KEY (organization_id, branch_id) REFERENCES public.branches(organization_id, id),
    FOREIGN KEY (organization_id, acquisition_source_id) REFERENCES public.customer_sources(organization_id, id),
    CHECK (normalized_phone IS NOT NULL OR normalized_email IS NOT NULL),
    CHECK (normalized_phone ~ '^[+]?[0-9]+$')
);

CREATE UNIQUE INDEX customers_phone_uidx ON public.customers (organization_id, branch_id, normalized_phone)
    WHERE normalized_phone IS NOT NULL;
CREATE UNIQUE INDEX customers_email_uidx ON public.customers (organization_id, branch_id, normalized_email)
    WHERE normalized_email IS NOT NULL;

CREATE TABLE public.customer_employees (
    organization_id uuid NOT NULL,
    branch_id uuid NOT NULL,
    customer_id uuid NOT NULL,
    employee_id uuid NOT NULL,
    PRIMARY KEY (organization_id, branch_id, customer_id, employee_id),
    FOREIGN KEY (organization_id, branch_id, customer_id) REFERENCES public.customers(organization_id, branch_id, id),
    FOREIGN KEY (organization_id, employee_id) REFERENCES public.employees(organization_id, id)
);
