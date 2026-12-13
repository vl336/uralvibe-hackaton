CREATE TABLE public.report_share_links (
    id text PRIMARY KEY,
    report_id text NOT NULL REFERENCES public.reports (id) ON DELETE CASCADE,
    token text NOT NULL UNIQUE,
    created_by text NOT NULL,
    created_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
    revoked_at timestamptz NULL
);

CREATE UNIQUE INDEX ux_report_share_links_active_report
    ON public.report_share_links (report_id)
    WHERE revoked_at IS NULL;

ALTER TABLE public.report_access
    ADD COLUMN share_link_id text NULL REFERENCES public.report_share_links (id) ON DELETE CASCADE;

CREATE INDEX ix_report_access_share_link_id
    ON public.report_access (share_link_id)
    WHERE share_link_id IS NOT NULL;
