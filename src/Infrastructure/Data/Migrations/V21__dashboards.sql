CREATE TABLE public.dashboards (
    id text PRIMARY KEY,
    owner_id uuid NOT NULL REFERENCES public.user_accounts (id) ON DELETE CASCADE,
    conversation_id uuid NOT NULL REFERENCES public.conversations (id) ON DELETE CASCADE,
    access_scope text NOT NULL,
    title varchar(120) NOT NULL CHECK (btrim(title) <> ''),
    widgets jsonb NOT NULL CHECK (jsonb_typeof(widgets) = 'array'),
    widget_count integer GENERATED ALWAYS AS (jsonb_array_length(widgets)) STORED,
    sources jsonb NOT NULL CHECK (jsonb_typeof(sources) = 'array'),
    version bigint NOT NULL CHECK (version > 0),
    updated_at timestamptz NOT NULL,
    share_token text
);

CREATE INDEX ix_dashboards_owner_scope_updated
    ON public.dashboards (owner_id, access_scope, updated_at DESC, id);

CREATE INDEX ix_dashboards_conversation_id ON public.dashboards (conversation_id);
