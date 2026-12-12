ALTER TABLE public.analytics_runs
    ADD COLUMN topic text,
    ADD COLUMN judge_calls integer NOT NULL DEFAULT 0 CHECK (judge_calls BETWEEN 0 AND 1),
    ADD COLUMN judge_started_at timestamptz,
    ADD COLUMN judge_finished_at timestamptz,
    ADD COLUMN is_correct boolean;

CREATE INDEX ix_analytics_runs_usage_period ON public.analytics_runs (started_at);
CREATE INDEX ix_analytics_runs_pending_judgment ON public.analytics_runs (started_at, id)
    WHERE status = 'completed' AND topic IS NOT NULL AND NOT cache_hit
      AND result_id IS NOT NULL AND judge_calls = 0 AND is_correct IS NULL;
CREATE INDEX ix_analytics_runs_judgment_date ON public.analytics_runs (judge_started_at)
    WHERE judge_started_at IS NOT NULL;
