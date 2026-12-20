CREATE EXTENSION IF NOT EXISTS btree_gist;

CREATE TABLE public.organization_employee_counters (
    organization_id uuid PRIMARY KEY REFERENCES public.organizations(id) ON DELETE CASCADE,
    next_value bigint NOT NULL DEFAULT 1 CHECK (next_value > 0)
);

CREATE TABLE public.employees (
    organization_id uuid NOT NULL,
    id uuid NOT NULL,
    member_id uuid NOT NULL,
    employee_code varchar(32) NOT NULL,
    full_name varchar(160) NOT NULL CHECK (full_name = btrim(full_name) AND full_name <> ''),
    phone varchar(40) NOT NULL CHECK (phone = btrim(phone)),
    start_date date NOT NULL,
    termination_date date,
    version bigint NOT NULL DEFAULT 1 CHECK (version > 0),
    PRIMARY KEY (organization_id, id),
    UNIQUE (organization_id, member_id),
    UNIQUE (organization_id, employee_code),
    FOREIGN KEY (organization_id, member_id)
        REFERENCES public.organization_members(organization_id, id) ON DELETE RESTRICT,
    CHECK (termination_date IS NULL OR termination_date >= start_date)
);

CREATE TABLE public.employee_branch_assignments (
    organization_id uuid NOT NULL,
    id uuid NOT NULL,
    employee_id uuid NOT NULL,
    branch_id uuid NOT NULL,
    effective_from date NOT NULL,
    effective_to date,
    PRIMARY KEY (organization_id, id),
    FOREIGN KEY (organization_id, employee_id)
        REFERENCES public.employees(organization_id, id) ON DELETE RESTRICT,
    FOREIGN KEY (organization_id, branch_id)
        REFERENCES public.branches(organization_id, id) ON DELETE RESTRICT,
    CHECK (effective_to IS NULL OR effective_to >= effective_from),
    EXCLUDE USING gist (
        organization_id WITH =,
        employee_id WITH =,
        branch_id WITH =,
        daterange(effective_from, effective_to, '[]') WITH &&
    )
);

CREATE INDEX employee_branch_assignments_effective_idx
    ON public.employee_branch_assignments(organization_id, branch_id, effective_from, effective_to);

CREATE TABLE public.employee_compensation_assignments (
    organization_id uuid NOT NULL,
    id uuid NOT NULL,
    employee_id uuid NOT NULL,
    payroll_code_id uuid NOT NULL,
    payroll_rate_revision_id uuid NOT NULL,
    effective_from date NOT NULL,
    effective_to date,
    travel_allowance numeric(19,4) NOT NULL CHECK (travel_allowance >= 0),
    PRIMARY KEY (organization_id, id),
    FOREIGN KEY (organization_id, employee_id)
        REFERENCES public.employees(organization_id, id) ON DELETE RESTRICT,
    FOREIGN KEY (organization_id, payroll_code_id, payroll_rate_revision_id)
        REFERENCES public.payroll_code_revisions(organization_id, payroll_code_id, id) ON DELETE RESTRICT,
    CHECK (effective_to IS NULL OR effective_to >= effective_from),
    EXCLUDE USING gist (
        organization_id WITH =,
        employee_id WITH =,
        daterange(effective_from, effective_to, '[]') WITH &&
    )
);

CREATE INDEX employee_compensation_effective_idx
    ON public.employee_compensation_assignments(organization_id, employee_id, effective_from, effective_to);

CREATE TABLE public.employee_invitations (
    organization_id uuid NOT NULL,
    id uuid NOT NULL,
    employee_id uuid NOT NULL,
    account_id uuid NOT NULL REFERENCES public.accounts(id) ON DELETE RESTRICT,
    token_hash char(64) NOT NULL UNIQUE,
    expires_at timestamptz NOT NULL,
    created_at timestamptz NOT NULL,
    accepted_at timestamptz,
    revoked_at timestamptz,
    PRIMARY KEY (organization_id, id),
    FOREIGN KEY (organization_id, employee_id)
        REFERENCES public.employees(organization_id, id) ON DELETE RESTRICT,
    CHECK (expires_at > created_at),
    CHECK (accepted_at IS NULL OR revoked_at IS NULL)
);

CREATE UNIQUE INDEX employee_invitations_one_open_idx
    ON public.employee_invitations(organization_id, employee_id)
    WHERE accepted_at IS NULL AND revoked_at IS NULL;

INSERT INTO public.permissions(code, feature_code, display_key)
VALUES
    ('employees.view_compensation', 'employees', 'permissions.employees.view_compensation'),
    ('employees.edit_compensation', 'employees', 'permissions.employees.edit_compensation');

INSERT INTO public.role_permissions(organization_id, role_id, permission_code)
SELECT DISTINCT assignment.organization_id, assignment.role_id, 'employees.view_compensation'
FROM public.role_assignments assignment
JOIN public.role_permissions employee_view
  ON employee_view.organization_id = assignment.organization_id
 AND employee_view.role_id = assignment.role_id
 AND employee_view.permission_code = 'employees.view'
JOIN public.role_permissions payroll_view
  ON payroll_view.organization_id = assignment.organization_id
 AND payroll_view.role_id = assignment.role_id
 AND payroll_view.permission_code = 'payroll.view_organization'
WHERE assignment.branch_id IS NULL
ON CONFLICT DO NOTHING;

INSERT INTO public.role_permissions(organization_id, role_id, permission_code)
SELECT DISTINCT assignment.organization_id, assignment.role_id, 'employees.edit_compensation'
FROM public.role_assignments assignment
JOIN public.role_permissions employee_edit
  ON employee_edit.organization_id = assignment.organization_id
 AND employee_edit.role_id = assignment.role_id
 AND employee_edit.permission_code = 'employees.edit'
JOIN public.role_permissions payroll_manage
  ON payroll_manage.organization_id = assignment.organization_id
 AND payroll_manage.role_id = assignment.role_id
 AND payroll_manage.permission_code = 'payroll.manage_codes'
WHERE assignment.branch_id IS NULL
ON CONFLICT DO NOTHING;
