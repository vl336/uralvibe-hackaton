ALTER TABLE public.analytics_results
    ADD COLUMN IF NOT EXISTS suggested_report_title text;
