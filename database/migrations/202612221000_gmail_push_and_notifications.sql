ALTER TABLE public.gmail_connections
    ADD COLUMN watch_expires_at timestamptz,
    ADD COLUMN push_history_id numeric(20,0);

CREATE TABLE public.notifications (
    organization_id uuid NOT NULL REFERENCES public.organizations(id),
    id uuid NOT NULL,
    branch_id uuid,
    event_type text NOT NULL,
    connection_id uuid,
    message_id text,
    created_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (organization_id,id),
    FOREIGN KEY (organization_id,branch_id) REFERENCES public.branches(organization_id,id),
    FOREIGN KEY (organization_id,connection_id,message_id)
        REFERENCES public.gmail_messages(organization_id,connection_id,message_id),
    UNIQUE (organization_id,connection_id,message_id,event_type)
);

CREATE TABLE public.notification_recipients (
    organization_id uuid NOT NULL,
    notification_id uuid NOT NULL,
    account_id uuid NOT NULL,
    read_at timestamptz,
    PRIMARY KEY (organization_id,notification_id,account_id),
    FOREIGN KEY (organization_id,notification_id) REFERENCES public.notifications(organization_id,id) ON DELETE CASCADE,
    FOREIGN KEY (organization_id,account_id) REFERENCES public.organization_members(organization_id,account_id)
);
CREATE INDEX notification_recipient_account_idx ON public.notification_recipients(organization_id,account_id,read_at);

-- PostgreSQL delivers these invalidations only after the enclosing transaction commits.
CREATE FUNCTION public.notify_notification_recipient_change() RETURNS trigger
LANGUAGE plpgsql AS $$
BEGIN
    PERFORM pg_notify('notification_recipient_changed', NEW.account_id::text);
    RETURN NEW;
END;
$$;
CREATE TRIGGER notification_recipient_change
AFTER INSERT OR UPDATE OF read_at ON public.notification_recipients
FOR EACH ROW EXECUTE FUNCTION public.notify_notification_recipient_change();

