ALTER TABLE public.conversations
    ADD COLUMN is_archived boolean NOT NULL DEFAULT false;
