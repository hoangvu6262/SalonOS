ALTER TABLE public.organization_members
    ADD CONSTRAINT organization_members_identity_unique UNIQUE (organization_id, id, account_id);

CREATE TABLE public.features (
    code text PRIMARY KEY,
    display_key text NOT NULL UNIQUE CHECK (display_key <> ''),
    is_toggleable boolean NOT NULL
);

CREATE TABLE public.permissions (
    code text PRIMARY KEY,
    feature_code text NOT NULL REFERENCES public.features (code),
    display_key text NOT NULL UNIQUE CHECK (display_key <> ''),
    CHECK (code LIKE feature_code || '.%')
);

CREATE TABLE public.organization_features (
    organization_id uuid NOT NULL REFERENCES public.organizations (id),
    feature_code text NOT NULL REFERENCES public.features (code),
    is_enabled boolean NOT NULL,
    version bigint NOT NULL DEFAULT 1 CHECK (version > 0),
    PRIMARY KEY (organization_id, feature_code)
);

CREATE TABLE public.roles (
    organization_id uuid NOT NULL REFERENCES public.organizations (id),
    id uuid NOT NULL,
    name text NOT NULL CHECK (name = btrim(name) AND name <> ''),
    normalized_name text NOT NULL CHECK (normalized_name = lower(btrim(normalized_name)) AND normalized_name <> ''),
    template_code text NULL CHECK (template_code IN ('ceo', 'manager', 'staff')),
    is_active boolean NOT NULL DEFAULT true,
    version bigint NOT NULL DEFAULT 1 CHECK (version > 0),
    PRIMARY KEY (organization_id, id),
    UNIQUE (organization_id, normalized_name),
    UNIQUE (organization_id, template_code)
);

CREATE TABLE public.role_permissions (
    organization_id uuid NOT NULL,
    role_id uuid NOT NULL,
    permission_code text NOT NULL REFERENCES public.permissions (code),
    PRIMARY KEY (organization_id, role_id, permission_code),
    FOREIGN KEY (organization_id, role_id) REFERENCES public.roles (organization_id, id)
);

CREATE TABLE public.role_assignments (
    organization_id uuid NOT NULL,
    id uuid NOT NULL,
    member_id uuid NOT NULL,
    role_id uuid NOT NULL,
    branch_id uuid NULL,
    version bigint NOT NULL DEFAULT 1 CHECK (version > 0),
    PRIMARY KEY (organization_id, id),
    FOREIGN KEY (organization_id, member_id)
        REFERENCES public.organization_members (organization_id, id),
    FOREIGN KEY (organization_id, role_id)
        REFERENCES public.roles (organization_id, id),
    FOREIGN KEY (organization_id, branch_id)
        REFERENCES public.branches (organization_id, id),
    FOREIGN KEY (organization_id, branch_id, member_id)
        REFERENCES public.branch_members (organization_id, branch_id, member_id)
);

CREATE UNIQUE INDEX role_assignments_organization_scope_idx
    ON public.role_assignments (organization_id, member_id) WHERE branch_id IS NULL;
CREATE UNIQUE INDEX role_assignments_branch_scope_idx
    ON public.role_assignments (organization_id, member_id, branch_id) WHERE branch_id IS NOT NULL;

CREATE TABLE public.permission_audit_events (
    id uuid PRIMARY KEY,
    organization_id uuid NOT NULL REFERENCES public.organizations (id),
    occurred_at timestamptz NOT NULL,
    actor_account_id uuid NOT NULL REFERENCES public.accounts (id),
    actor_member_id uuid NOT NULL,
    action_code text NOT NULL CHECK (action_code <> ''),
    target_type text NOT NULL CHECK (target_type <> ''),
    target_id text NOT NULL CHECK (target_id <> ''),
    before_state jsonb NULL,
    after_state jsonb NULL,
    correlation_id text NOT NULL CHECK (correlation_id <> ''),
    FOREIGN KEY (organization_id, actor_member_id, actor_account_id)
        REFERENCES public.organization_members (organization_id, id, account_id)
);

CREATE INDEX permission_audit_events_page_idx
    ON public.permission_audit_events (organization_id, occurred_at DESC, id DESC);

INSERT INTO public.features (code, display_key, is_toggleable) VALUES
('appointments_tasks', 'features.appointments_tasks', true),
('timekeeping', 'features.timekeeping', true),
('payroll', 'features.payroll', true),
('customers', 'features.customers', true),
('expenses', 'features.expenses', true),
('employees', 'features.employees', true),
('catalogs', 'features.catalogs', true),
('statistics', 'features.statistics', true),
('gmail', 'features.gmail', true),
('notifications', 'features.notifications', true),
('administration', 'features.administration', false);

INSERT INTO public.permissions (code, feature_code, display_key) VALUES
('appointments_tasks.view_own', 'appointments_tasks', 'permissions.appointments_tasks.view_own'),
('appointments_tasks.view_branch', 'appointments_tasks', 'permissions.appointments_tasks.view_branch'),
('appointments_tasks.view_organization', 'appointments_tasks', 'permissions.appointments_tasks.view_organization'),
('appointments_tasks.create', 'appointments_tasks', 'permissions.appointments_tasks.create'),
('appointments_tasks.edit', 'appointments_tasks', 'permissions.appointments_tasks.edit'),
('appointments_tasks.cancel', 'appointments_tasks', 'permissions.appointments_tasks.cancel'),
('appointments_tasks.confirm', 'appointments_tasks', 'permissions.appointments_tasks.confirm'),
('appointments_tasks.assign', 'appointments_tasks', 'permissions.appointments_tasks.assign'),
('appointments_tasks.update_assigned_task', 'appointments_tasks', 'permissions.appointments_tasks.update_assigned_task'),
('timekeeping.record_own', 'timekeeping', 'permissions.timekeeping.record_own'),
('timekeeping.view_own', 'timekeeping', 'permissions.timekeeping.view_own'),
('timekeeping.view_branch', 'timekeeping', 'permissions.timekeeping.view_branch'),
('timekeeping.view_organization', 'timekeeping', 'permissions.timekeeping.view_organization'),
('timekeeping.adjust', 'timekeeping', 'permissions.timekeeping.adjust'),
('timekeeping.approve', 'timekeeping', 'permissions.timekeeping.approve'),
('payroll.view_own', 'payroll', 'permissions.payroll.view_own'),
('payroll.view_branch', 'payroll', 'permissions.payroll.view_branch'),
('payroll.view_organization', 'payroll', 'permissions.payroll.view_organization'),
('payroll.calculate', 'payroll', 'permissions.payroll.calculate'),
('payroll.approve', 'payroll', 'permissions.payroll.approve'),
('payroll.export', 'payroll', 'permissions.payroll.export'),
('customers.view', 'customers', 'permissions.customers.view'),
('customers.add', 'customers', 'permissions.customers.add'),
('customers.edit', 'customers', 'permissions.customers.edit'),
('customers.export', 'customers', 'permissions.customers.export'),
('expenses.submit_own', 'expenses', 'permissions.expenses.submit_own'),
('expenses.view_own', 'expenses', 'permissions.expenses.view_own'),
('expenses.view_branch', 'expenses', 'permissions.expenses.view_branch'),
('expenses.view_organization', 'expenses', 'permissions.expenses.view_organization'),
('expenses.approve', 'expenses', 'permissions.expenses.approve'),
('expenses.view_reports', 'expenses', 'permissions.expenses.view_reports'),
('employees.view', 'employees', 'permissions.employees.view'),
('employees.add', 'employees', 'permissions.employees.add'),
('employees.edit', 'employees', 'permissions.employees.edit'),
('catalogs.view', 'catalogs', 'permissions.catalogs.view'),
('catalogs.manage', 'catalogs', 'permissions.catalogs.manage'),
('statistics.view', 'statistics', 'permissions.statistics.view'),
('statistics.export', 'statistics', 'permissions.statistics.export'),
('gmail.configure_connections', 'gmail', 'permissions.gmail.configure_connections'),
('gmail.manage_routing', 'gmail', 'permissions.gmail.manage_routing'),
('notifications.read', 'notifications', 'permissions.notifications.read'),
('notifications.configure', 'notifications', 'permissions.notifications.configure'),
('administration.manage_access', 'administration', 'permissions.administration.manage_access'),
('administration.manage_members', 'administration', 'permissions.administration.manage_members'),
('administration.manage_branches', 'administration', 'permissions.administration.manage_branches'),
('administration.manage_features', 'administration', 'permissions.administration.manage_features'),
('administration.view_audit', 'administration', 'permissions.administration.view_audit');

INSERT INTO public.organization_features (organization_id, feature_code, is_enabled)
SELECT o.id, f.code, true
FROM public.organizations o
CROSS JOIN public.features f
WHERE f.is_toggleable;

INSERT INTO public.roles (organization_id, id, name, normalized_name, template_code)
SELECT o.id, gen_random_uuid(), template.name, template.code, template.code
FROM public.organizations o
CROSS JOIN (VALUES ('ceo', 'CEO'), ('manager', 'Manager'), ('staff', 'Staff')) AS template(code, name);

INSERT INTO public.role_permissions (organization_id, role_id, permission_code)
SELECT r.organization_id, r.id, p.code
FROM public.roles r
CROSS JOIN public.permissions p
WHERE r.template_code = 'ceo';

INSERT INTO public.role_permissions (organization_id, role_id, permission_code)
SELECT r.organization_id, r.id, p.code
FROM public.roles r
JOIN public.permissions p ON p.code = ANY (ARRAY[
    'appointments_tasks.view_branch', 'appointments_tasks.create', 'appointments_tasks.edit',
    'appointments_tasks.cancel', 'appointments_tasks.confirm', 'appointments_tasks.assign',
    'appointments_tasks.update_assigned_task', 'timekeeping.record_own', 'timekeeping.view_own',
    'timekeeping.view_branch', 'timekeeping.adjust', 'timekeeping.approve', 'customers.view',
    'customers.add', 'customers.edit', 'expenses.submit_own', 'expenses.view_own',
    'expenses.view_branch', 'expenses.approve', 'employees.view', 'catalogs.view',
    'notifications.read'
]::text[])
WHERE r.template_code = 'manager';

INSERT INTO public.role_permissions (organization_id, role_id, permission_code)
SELECT r.organization_id, r.id, p.code
FROM public.roles r
JOIN public.permissions p ON p.code = ANY (ARRAY[
    'appointments_tasks.view_own', 'appointments_tasks.create',
    'appointments_tasks.update_assigned_task', 'timekeeping.record_own', 'timekeeping.view_own',
    'customers.view', 'customers.add', 'expenses.submit_own', 'expenses.view_own',
    'catalogs.view', 'notifications.read'
]::text[])
WHERE r.template_code = 'staff';

INSERT INTO public.role_assignments (organization_id, id, member_id, role_id, branch_id)
SELECT m.organization_id, gen_random_uuid(), m.id, r.id, NULL
FROM public.organization_members m
JOIN public.roles r ON r.organization_id = m.organization_id AND r.template_code = 'ceo'
WHERE m.is_initial_administrator;

DROP INDEX public.organization_initial_administrator_idx;
ALTER TABLE public.organization_members DROP COLUMN is_initial_administrator;
