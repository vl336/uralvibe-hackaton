CREATE TABLE public.analytics_runs (
    id text PRIMARY KEY,
    conversation_id uuid NOT NULL REFERENCES public.conversations (id) ON DELETE CASCADE,
    result_id text NULL REFERENCES public.analytics_results (id) ON DELETE SET NULL,
    status text NOT NULL CHECK (status IN ('running', 'completed', 'needs_clarification', 'failed', 'cancelled')),
    error_message text NULL,
    started_at timestamptz NOT NULL,
    finished_at timestamptz NULL
);

CREATE INDEX ix_analytics_runs_conversation ON public.analytics_runs (conversation_id, started_at);

ALTER TABLE public.reports
    ADD COLUMN status text NOT NULL DEFAULT 'saved' CHECK (status IN ('draft', 'saved')),
    ADD COLUMN conversation_id uuid NULL REFERENCES public.conversations (id) ON DELETE SET NULL,
    ADD COLUMN source_run_id text NULL REFERENCES public.analytics_runs (id) ON DELETE SET NULL,
    ADD COLUMN result_id text NULL REFERENCES public.analytics_results (id) ON DELETE SET NULL,
    ADD COLUMN suggested_title text NULL,
    ADD COLUMN source_text text NOT NULL DEFAULT '',
    ADD COLUMN view_mode text NOT NULL DEFAULT 'text' CHECK (view_mode IN ('text', 'table', 'chart')),
    ADD COLUMN chart_spec jsonb NULL,
    ADD COLUMN view_config jsonb NOT NULL DEFAULT '{}'::jsonb,
    ADD COLUMN data_scope jsonb NULL,
    ADD COLUMN version bigint NOT NULL DEFAULT 1,
    ADD COLUMN updated_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP;

CREATE UNIQUE INDEX ux_reports_result_id
    ON public.reports (result_id)
    WHERE result_id IS NOT NULL;

CREATE TABLE public.report_templates (
    id text PRIMARY KEY,
    report_id text NOT NULL UNIQUE REFERENCES public.reports (id) ON DELETE CASCADE,
    data_set_id text NOT NULL,
    source_id text NOT NULL,
    sql text NOT NULL,
    chart_spec jsonb NULL,
    created_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE public.report_snapshots (
    id text PRIMARY KEY,
    report_id text NOT NULL REFERENCES public.reports (id) ON DELETE CASCADE,
    snapshot_no integer NOT NULL CHECK (snapshot_no > 0),
    columns jsonb NOT NULL,
    rows jsonb NOT NULL,
    truncated boolean NOT NULL DEFAULT false,
    sql text NOT NULL,
    created_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UNIQUE (report_id, snapshot_no)
);

CREATE TABLE public.report_access (
    report_id text NOT NULL REFERENCES public.reports (id) ON DELETE CASCADE,
    user_id text NOT NULL,
    permission text NOT NULL DEFAULT 'viewer' CHECK (permission IN ('viewer')),
    granted_by text NOT NULL,
    granted_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (report_id, user_id)
);

CREATE INDEX ix_report_access_user ON public.report_access (user_id);
