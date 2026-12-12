CREATE TABLE public.conversations (
    id uuid PRIMARY KEY,
    owner_id uuid NOT NULL REFERENCES public.user_accounts (id) ON DELETE CASCADE,
    updated_at timestamptz NOT NULL
);

CREATE INDEX ix_conversations_owner_updated
    ON public.conversations (owner_id, updated_at DESC, id);

CREATE TABLE public.conversation_entries (
    conversation_id uuid NOT NULL REFERENCES public.conversations (id) ON DELETE CASCADE,
    position integer NOT NULL CHECK (position > 0),
    result_id text NOT NULL UNIQUE REFERENCES public.analytics_results (id) ON DELETE CASCADE,
    question text NOT NULL CHECK (btrim(question) <> ''),
    answer text NOT NULL,
    needs_clarification boolean NOT NULL,
    executed_sql text[] NOT NULL,
    PRIMARY KEY (conversation_id, position)
);

-- У графиков до появления истории нет исходной позиции в ответе.
ALTER TABLE public.result_charts
    ADD COLUMN position integer CHECK (position >= 0);
