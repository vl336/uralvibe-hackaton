ALTER TABLE public.analytics_runs
    ADD COLUMN cache_hit boolean NOT NULL DEFAULT false,
    ADD COLUMN cached_from_run_id text NULL REFERENCES public.analytics_runs (id) ON DELETE SET NULL;

CREATE INDEX ix_analytics_runs_cached_from_run_id ON public.analytics_runs (cached_from_run_id)
    WHERE cached_from_run_id IS NOT NULL;
