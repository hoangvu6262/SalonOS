CREATE TABLE public.payroll_codes (
    organization_id uuid NOT NULL REFERENCES public.organizations(id),
    id uuid NOT NULL,
    code varchar(64) NOT NULL CHECK (code = btrim(code) AND code <> ''),
    description varchar(512) NOT NULL,
    employment_type text NOT NULL CHECK (employment_type IN ('full_time', 'part_time')),
    is_active boolean NOT NULL DEFAULT true,
    version bigint NOT NULL DEFAULT 1 CHECK (version > 0),
    PRIMARY KEY (organization_id, id),
    UNIQUE (organization_id, id, employment_type)
);

CREATE UNIQUE INDEX payroll_codes_org_normalized_code_uidx
    ON public.payroll_codes (organization_id, upper(code));

CREATE TABLE public.payroll_code_revisions (
    organization_id uuid NOT NULL,
    payroll_code_id uuid NOT NULL,
    id uuid NOT NULL,
    employment_type text NOT NULL,
    effective_from date NOT NULL,
    currency varchar(3) NOT NULL CHECK (currency ~ '^[A-Z]{3}$'),
    monthly_amount numeric(19,4) CHECK (monthly_amount >= 0),
    hourly_amount numeric(19,4) CHECK (hourly_amount >= 0),
    overtime_amount_per_hour numeric(19,4) CHECK (overtime_amount_per_hour >= 0),
    commission_mode text NOT NULL CHECK (commission_mode IN ('none', 'fixed', 'percent')),
    commission_value numeric(19,4) CHECK (commission_value >= 0),
    PRIMARY KEY (organization_id, payroll_code_id, id),
    UNIQUE (organization_id, payroll_code_id, effective_from),
    FOREIGN KEY (organization_id, payroll_code_id, employment_type)
        REFERENCES public.payroll_codes(organization_id, id, employment_type) ON DELETE RESTRICT,
    CHECK (
        (employment_type = 'full_time' AND monthly_amount IS NOT NULL AND hourly_amount IS NULL)
        OR (employment_type = 'part_time' AND hourly_amount IS NOT NULL AND monthly_amount IS NULL)
    ),
    CHECK (
        (commission_mode = 'none' AND commission_value IS NULL)
        OR (commission_mode = 'fixed' AND commission_value IS NOT NULL)
        OR (commission_mode = 'percent' AND commission_value IS NOT NULL AND commission_value <= 100)
    )
);

INSERT INTO public.permissions (code, feature_code, display_key)
VALUES ('payroll.manage_codes', 'payroll', 'permissions.payroll.manage_codes');

INSERT INTO public.role_permissions (organization_id, role_id, permission_code)
SELECT DISTINCT assignment.organization_id, assignment.role_id, 'payroll.manage_codes'
FROM public.role_assignments AS assignment
JOIN public.role_permissions AS payroll
    ON payroll.organization_id = assignment.organization_id
    AND payroll.role_id = assignment.role_id
    AND payroll.permission_code = 'payroll.view_organization'
JOIN public.role_permissions AS catalog
    ON catalog.organization_id = assignment.organization_id
    AND catalog.role_id = assignment.role_id
    AND catalog.permission_code = 'catalogs.manage'
WHERE assignment.branch_id IS NULL
ON CONFLICT DO NOTHING;
