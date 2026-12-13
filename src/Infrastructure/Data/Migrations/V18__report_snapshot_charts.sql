ALTER TABLE public.report_snapshots
    ADD COLUMN charts jsonb NULL CHECK (jsonb_typeof(charts) = 'array');
