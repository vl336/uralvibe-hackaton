ALTER TABLE public.conversations
    ADD COLUMN title varchar(120) NULL,
    ADD COLUMN deleted_at timestamptz NULL;
