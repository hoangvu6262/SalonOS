ALTER TABLE public.appointments ADD COLUMN booking_source_id uuid,
  ADD FOREIGN KEY (organization_id, booking_source_id)
    REFERENCES public.customer_sources (organization_id, id);

CREATE TABLE public.work_submissions (
  organization_id uuid NOT NULL,
  branch_id uuid NOT NULL,
  appointment_id uuid NOT NULL,
  revision bigint NOT NULL CHECK (revision > 0),
  appointment_version bigint NOT NULL CHECK (appointment_version > 0),
  actor_member_id uuid NOT NULL,
  employee_id uuid NOT NULL,
  start_at timestamptz NOT NULL,
  service_end_at timestamptz NOT NULL CHECK (service_end_at > start_at),
  submitted_at timestamptz NOT NULL DEFAULT now(),
  request_id uuid NOT NULL,
  request_identity text NOT NULL,
  currency varchar(3) NOT NULL CHECK (currency ~ '^[A-Z]{3}$'),
  points numeric NOT NULL CHECK (points BETWEEN 0 AND 999999999999999.9999 AND scale(points) <= 4),
  discount numeric NOT NULL CHECK (discount BETWEEN 0 AND 999999999999999.9999 AND scale(discount) <= 4),
  notes text,
  source_id uuid NOT NULL,
  source_name varchar(64) NOT NULL CHECK (btrim(source_name) <> ''),
  source_fixed_fee numeric NOT NULL CHECK (source_fixed_fee BETWEEN 0 AND 999999999999999.9999 AND scale(source_fixed_fee) <= 4),
  source_currency varchar(3),
  source_percentage numeric NOT NULL CHECK (source_percentage BETWEEN 0 AND 100 AND scale(source_percentage) <= 4),
  CHECK ((source_fixed_fee = 0 AND source_currency IS NULL) OR
         (source_fixed_fee > 0 AND source_currency IS NOT NULL AND source_currency ~ '^[A-Z]{3}$')),
  PRIMARY KEY (organization_id, branch_id, appointment_id, revision),
  UNIQUE (organization_id, branch_id, request_id),
  FOREIGN KEY (organization_id, branch_id, appointment_id) REFERENCES public.appointments,
  FOREIGN KEY (organization_id, actor_member_id) REFERENCES public.organization_members,
  FOREIGN KEY (organization_id, employee_id) REFERENCES public.employees,
  FOREIGN KEY (organization_id, source_id) REFERENCES public.customer_sources
);

CREATE TABLE public.work_payments (
  organization_id uuid NOT NULL,
  branch_id uuid NOT NULL,
  appointment_id uuid NOT NULL,
  revision bigint NOT NULL,
  sort_order integer NOT NULL CHECK (sort_order >= 0),
  method_id uuid NOT NULL,
  method_name varchar(64) NOT NULL CHECK (btrim(method_name) <> ''),
  method_percentage numeric NOT NULL CHECK (method_percentage BETWEEN 0 AND 100 AND scale(method_percentage) <= 4),
  amount numeric NOT NULL CHECK (amount > 0 AND amount <= 999999999999999.9999 AND scale(amount) <= 4),
  PRIMARY KEY (organization_id, branch_id, appointment_id, revision, sort_order),
  FOREIGN KEY (organization_id, branch_id, appointment_id, revision) REFERENCES public.work_submissions,
  FOREIGN KEY (organization_id, method_id) REFERENCES public.payment_methods
);
