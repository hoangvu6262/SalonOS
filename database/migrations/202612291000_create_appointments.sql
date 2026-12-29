CREATE TABLE public.appointments (
    organization_id uuid NOT NULL,
    branch_id uuid NOT NULL,
    id uuid NOT NULL,
    customer_id uuid NOT NULL,
    employee_id uuid NULL,
    status text NOT NULL CHECK (status IN ('pending_assignment', 'pending_confirmation', 'confirmed', 'cancelled')),
    start_at timestamptz NOT NULL,
    service_end_at timestamptz NOT NULL,
    cleanup_end_at timestamptz NOT NULL,
    duration_minutes integer NOT NULL CHECK (duration_minutes > 0),
    cleanup_minutes integer NOT NULL CHECK (cleanup_minutes >= 0),
    notes text NULL CHECK (notes IS NULL OR char_length(notes) <= 2000),
    request_id uuid NOT NULL,
    created_by_member_id uuid NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    version bigint NOT NULL DEFAULT 1 CHECK (version > 0),
    PRIMARY KEY (organization_id, branch_id, id),
    UNIQUE (organization_id, branch_id, request_id),
    FOREIGN KEY (organization_id, branch_id) REFERENCES public.branches (organization_id, id),
    FOREIGN KEY (organization_id, branch_id, customer_id) REFERENCES public.customers (organization_id, branch_id, id),
    FOREIGN KEY (organization_id, employee_id) REFERENCES public.employees (organization_id, id),
    FOREIGN KEY (organization_id, created_by_member_id) REFERENCES public.organization_members (organization_id, id),
    CHECK (
        (status = 'pending_assignment' AND employee_id IS NULL)
        OR (status IN ('pending_confirmation', 'confirmed') AND employee_id IS NOT NULL)
        OR status = 'cancelled'
    ),
    CHECK (service_end_at = start_at + make_interval(mins => duration_minutes)),
    CHECK (cleanup_end_at = service_end_at + make_interval(mins => cleanup_minutes)),
    EXCLUDE USING gist (
        organization_id WITH =,
        branch_id WITH =,
        employee_id WITH =,
        tstzrange(start_at, cleanup_end_at, '[)') WITH &&
    ) WHERE (status IN ('pending_confirmation', 'confirmed') AND employee_id IS NOT NULL)
);

CREATE INDEX appointments_active_branch_window_idx
    ON public.appointments (organization_id, branch_id, start_at, cleanup_end_at)
    WHERE status <> 'cancelled';

CREATE TABLE public.appointment_services (
    organization_id uuid NOT NULL,
    branch_id uuid NOT NULL,
    appointment_id uuid NOT NULL,
    service_id uuid NOT NULL,
    sort_order integer NOT NULL CHECK (sort_order >= 0),
    PRIMARY KEY (organization_id, branch_id, appointment_id, service_id),
    UNIQUE (organization_id, branch_id, appointment_id, sort_order),
    FOREIGN KEY (organization_id, branch_id, appointment_id)
        REFERENCES public.appointments (organization_id, branch_id, id) ON DELETE CASCADE,
    FOREIGN KEY (organization_id, branch_id, service_id)
        REFERENCES public.branch_services (organization_id, branch_id, service_id)
);

CREATE TABLE public.appointment_history (
    organization_id uuid NOT NULL,
    branch_id uuid NOT NULL,
    id uuid NOT NULL,
    appointment_id uuid NOT NULL,
    event_type text NOT NULL CHECK (event_type IN ('created', 'rescheduled', 'assigned', 'confirmed', 'cancelled')),
    actor_member_id uuid NOT NULL,
    occurred_at timestamptz NOT NULL DEFAULT now(),
    reason text NULL CHECK (reason IS NULL OR char_length(reason) <= 500),
    previous_status text NULL CHECK (
        previous_status IS NULL OR previous_status IN ('pending_assignment', 'pending_confirmation', 'confirmed', 'cancelled')
    ),
    new_status text NOT NULL CHECK (new_status IN ('pending_assignment', 'pending_confirmation', 'confirmed', 'cancelled')),
    previous_employee_id uuid NULL,
    new_employee_id uuid NULL,
    previous_start_at timestamptz NULL,
    new_start_at timestamptz NOT NULL,
    PRIMARY KEY (organization_id, branch_id, id),
    FOREIGN KEY (organization_id, branch_id, appointment_id)
        REFERENCES public.appointments (organization_id, branch_id, id),
    FOREIGN KEY (organization_id, actor_member_id)
        REFERENCES public.organization_members (organization_id, id),
    FOREIGN KEY (organization_id, previous_employee_id)
        REFERENCES public.employees (organization_id, id),
    FOREIGN KEY (organization_id, new_employee_id)
        REFERENCES public.employees (organization_id, id)
);

CREATE INDEX appointment_history_appointment_idx
    ON public.appointment_history (organization_id, branch_id, appointment_id, occurred_at, id);
