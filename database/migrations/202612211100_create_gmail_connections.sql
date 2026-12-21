CREATE TABLE public.gmail_connections (
    organization_id uuid NOT NULL REFERENCES public.organizations(id),
    id uuid NOT NULL,
    branch_id uuid,
    email text,
    start_date date NOT NULL,
    status text NOT NULL CHECK (status IN ('Authorizing','Active','Disabled','ReconnectRequired','Disconnected')),
    version bigint NOT NULL DEFAULT 1,
    nonce uuid,
    expires_at timestamptz,
    checkpoint text,
    last_success timestamptz,
    failure text,
    attempts integer NOT NULL DEFAULT 0,
    next_poll timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (organization_id,id),
    FOREIGN KEY (organization_id,branch_id) REFERENCES public.branches(organization_id,id),
    CHECK ((status = 'Authorizing') = (email IS NULL))
);
CREATE UNIQUE INDEX gmail_mailbox_uidx ON public.gmail_connections (organization_id, lower(email));
CREATE INDEX gmail_poll_idx ON public.gmail_connections (next_poll) WHERE status = 'Active';

CREATE TABLE public.gmail_credentials (
    organization_id uuid NOT NULL,
    connection_id uuid NOT NULL,
    protected_token text NOT NULL,
    token_expires_at timestamptz,
    PRIMARY KEY (organization_id,connection_id),
    FOREIGN KEY (organization_id,connection_id) REFERENCES public.gmail_connections(organization_id,id) ON DELETE CASCADE
);

CREATE TABLE public.gmail_sync_runs (
    organization_id uuid NOT NULL,
    connection_id uuid NOT NULL,
    id uuid NOT NULL,
    manual boolean NOT NULL DEFAULT false,
    status text NOT NULL DEFAULT 'Queued' CHECK (status IN ('Queued','Running','Completed','Failed','Stopped')),
    queued_at timestamptz NOT NULL DEFAULT now(),
    started_at timestamptz,
    finished_at timestamptz,
    lease uuid,
    lease_until timestamptz,
    scanned integer NOT NULL DEFAULT 0,
    parsed integer NOT NULL DEFAULT 0,
    ignored integer NOT NULL DEFAULT 0,
    review integer NOT NULL DEFAULT 0,
    failed integer NOT NULL DEFAULT 0,
    failure text,
    PRIMARY KEY (organization_id,connection_id,id),
    FOREIGN KEY (organization_id,connection_id) REFERENCES public.gmail_connections(organization_id,id) ON DELETE CASCADE
);
CREATE UNIQUE INDEX gmail_active_run_uidx ON public.gmail_sync_runs (organization_id,connection_id)
    WHERE status IN ('Queued','Running');
CREATE INDEX gmail_history_idx ON public.gmail_sync_runs (organization_id,connection_id,queued_at DESC);

CREATE TABLE public.gmail_messages (
    organization_id uuid NOT NULL,
    connection_id uuid NOT NULL,
    message_id text NOT NULL,
    status text NOT NULL CHECK (status IN ('Pending','Parsed','NeedsReview','Ignored','Failed')),
    result jsonb,
    processed_at timestamptz NOT NULL,
    attempts integer NOT NULL DEFAULT 0,
    PRIMARY KEY (organization_id,connection_id,message_id),
    FOREIGN KEY (organization_id,connection_id) REFERENCES public.gmail_connections(organization_id,id) ON DELETE CASCADE
);
