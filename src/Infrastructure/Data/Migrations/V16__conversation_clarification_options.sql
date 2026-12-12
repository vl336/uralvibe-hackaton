ALTER TABLE public.conversation_entries
    ADD COLUMN clarification_options text[] NOT NULL DEFAULT '{}'::text[];
