-- Each replacement credential has a new ID. Removing the previous one revokes its sessions.
CREATE TABLE public.account_credentials (
    id uuid PRIMARY KEY,
    account_id uuid NOT NULL UNIQUE REFERENCES public.accounts (id) ON DELETE CASCADE,
    password_hash text NOT NULL CHECK (password_hash <> '')
);

CREATE TABLE public.login_sessions (
    token_hash text PRIMARY KEY CHECK (length(token_hash) = 64),
    credential_id uuid NOT NULL REFERENCES public.account_credentials (id) ON DELETE CASCADE,
    expires_at timestamptz NOT NULL
);

CREATE INDEX login_sessions_credential_idx ON public.login_sessions (credential_id);
CREATE INDEX login_sessions_expiry_idx ON public.login_sessions (expires_at);
