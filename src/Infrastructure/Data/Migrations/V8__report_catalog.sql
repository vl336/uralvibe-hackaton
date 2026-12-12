CREATE TABLE public.report_favorites (
    user_id uuid NOT NULL REFERENCES public.user_accounts (id) ON DELETE CASCADE,
    report_id text NOT NULL REFERENCES public.reports (id) ON DELETE CASCADE,
    PRIMARY KEY (user_id, report_id)
);

CREATE INDEX ix_report_favorites_report_id ON public.report_favorites (report_id);

ALTER TABLE public.report_snapshots
    ADD COLUMN row_count integer GENERATED ALWAYS AS (jsonb_array_length(rows)) STORED;
