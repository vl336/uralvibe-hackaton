CREATE TABLE public.analytics_results (
    id text PRIMARY KEY,
    owner_id text NOT NULL,
    created_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX ix_analytics_results_owner_id ON public.analytics_results (owner_id);

CREATE TABLE public.result_charts (
    id text PRIMARY KEY,
    result_id text NOT NULL REFERENCES public.analytics_results (id) ON DELETE CASCADE,
    data_set_id text NOT NULL,
    chart_spec jsonb NOT NULL CHECK (jsonb_typeof(chart_spec) = 'object'),
    source_id text NOT NULL,
    sql text NOT NULL
);

CREATE INDEX ix_result_charts_result_id ON public.result_charts (result_id);

CREATE TABLE public.reports (
    id text PRIMARY KEY,
    owner_id text NOT NULL,
    title text NOT NULL CHECK (btrim(title) <> ''),
    created_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX ix_reports_owner_id ON public.reports (owner_id);

CREATE TABLE public.report_panels (
    id text PRIMARY KEY,
    report_id text NOT NULL REFERENCES public.reports (id) ON DELETE CASCADE,
    position integer NOT NULL CHECK (position >= 0),
    chart_spec jsonb NOT NULL CHECK (jsonb_typeof(chart_spec) = 'object'),
    source_id text NOT NULL,
    sql text NOT NULL,
    created_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UNIQUE (report_id, position)
);
