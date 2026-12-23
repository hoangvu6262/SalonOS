CREATE TABLE public.services (
 organization_id uuid REFERENCES public.organizations(id), id uuid,
 code text NOT NULL CHECK (btrim(code) <> ''), name text NOT NULL CHECK (btrim(name) <> ''),
 default_minutes integer CHECK (default_minutes > 0), is_active boolean NOT NULL,
 version bigint NOT NULL DEFAULT 1 CHECK (version > 0), PRIMARY KEY (organization_id,id)
);
CREATE TABLE public.branch_services (
 organization_id uuid, branch_id uuid, service_id uuid, enabled boolean NOT NULL,
 duration_minutes integer CHECK (duration_minutes > 0), buffer_minutes integer CHECK (buffer_minutes >= 0),
 version bigint NOT NULL DEFAULT 1 CHECK (version > 0),
 PRIMARY KEY (organization_id,branch_id,service_id),
 FOREIGN KEY (organization_id,branch_id) REFERENCES public.branches,
 FOREIGN KEY (organization_id,service_id) REFERENCES public.services
);
CREATE TABLE public.employee_services (
 organization_id uuid, branch_id uuid, service_id uuid, employee_id uuid,
 PRIMARY KEY (organization_id,branch_id,service_id,employee_id),
 FOREIGN KEY (organization_id,branch_id,service_id) REFERENCES public.branch_services,
 FOREIGN KEY (organization_id,employee_id) REFERENCES public.employees
);
CREATE TABLE public.organization_booking_settings (
 organization_id uuid PRIMARY KEY REFERENCES public.organizations(id),
 buffer_minutes integer NOT NULL DEFAULT 0 CHECK (buffer_minutes >= 0),
 version bigint NOT NULL DEFAULT 1 CHECK (version > 0)
);
CREATE TABLE public.branch_booking_settings (
 organization_id uuid, branch_id uuid, buffer_minutes integer CHECK (buffer_minutes >= 0),
 version bigint NOT NULL DEFAULT 1 CHECK (version > 0),
 schedule_version bigint NOT NULL DEFAULT 1 CHECK (schedule_version > 0),
 PRIMARY KEY (organization_id,branch_id),
 FOREIGN KEY (organization_id,branch_id) REFERENCES public.branches
);

CREATE TABLE public.employee_working_hours (
 organization_id uuid, branch_id uuid, employee_id uuid, weekday integer CHECK (weekday BETWEEN 0 AND 6),
 start_minute integer, end_minute integer NOT NULL,
 PRIMARY KEY (organization_id,branch_id,employee_id,weekday,start_minute),
 FOREIGN KEY (organization_id,branch_id) REFERENCES public.branches,
 FOREIGN KEY (organization_id,employee_id) REFERENCES public.employees,
 CHECK (0 <= start_minute AND start_minute < end_minute AND end_minute <= 1440),
 EXCLUDE USING gist (organization_id WITH =, branch_id WITH =, employee_id WITH =,
   weekday WITH =, int4range(start_minute,end_minute,'[)') WITH &&)
);
CREATE TABLE public.employee_schedule_exceptions (
 organization_id uuid, branch_id uuid, employee_id uuid, day date, day_off boolean NOT NULL,
 PRIMARY KEY (organization_id,branch_id,employee_id,day),
 FOREIGN KEY (organization_id,branch_id) REFERENCES public.branches,
 FOREIGN KEY (organization_id,employee_id) REFERENCES public.employees
);
CREATE TABLE public.employee_schedule_exception_periods (
 organization_id uuid, branch_id uuid, employee_id uuid, day date,
 start_minute integer, end_minute integer NOT NULL,
 PRIMARY KEY (organization_id,branch_id,employee_id,day,start_minute),
 FOREIGN KEY (organization_id,branch_id,employee_id,day) REFERENCES public.employee_schedule_exceptions ON DELETE CASCADE,
 CHECK (0 <= start_minute AND start_minute < end_minute AND end_minute <= 1440),
 EXCLUDE USING gist (organization_id WITH =, branch_id WITH =, employee_id WITH =,
   day WITH =, int4range(start_minute,end_minute,'[)') WITH &&)
);

CREATE TABLE public.gmail_service_mappings (
 organization_id uuid, connection_id uuid, provider text, branch_id uuid, id uuid,
 label text NOT NULL CHECK (btrim(label) <> ''),
 normalized_label text NOT NULL CHECK (btrim(normalized_label) <> ''),
 PRIMARY KEY (organization_id,connection_id,provider,branch_id,id),
 UNIQUE (organization_id,connection_id,provider,branch_id,normalized_label),
 FOREIGN KEY (organization_id,connection_id,provider) REFERENCES public.gmail_booking_sources ON DELETE CASCADE,
 FOREIGN KEY (organization_id,branch_id) REFERENCES public.branches
);
CREATE TABLE public.gmail_service_mapping_items (
 organization_id uuid, connection_id uuid, provider text, branch_id uuid, mapping_id uuid, service_id uuid,
 PRIMARY KEY (organization_id,connection_id,provider,branch_id,mapping_id,service_id),
 FOREIGN KEY (organization_id,connection_id,provider,branch_id,mapping_id)
   REFERENCES public.gmail_service_mappings ON DELETE CASCADE,
 FOREIGN KEY (organization_id,branch_id,service_id) REFERENCES public.branch_services
);
