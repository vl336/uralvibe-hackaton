-- Снимок ответа живёт независимо от отчёта, который можно заменить или удалить.
ALTER TABLE public.analytics_results
    ADD COLUMN dashboard_data jsonb CHECK (jsonb_typeof(dashboard_data) = 'array');

-- До V20 сохранялись основной набор и данные графиков в снимке отчёта.
WITH latest AS (
    SELECT r.result_id, r.title, t.data_set_id, t.source_id, t.sql AS plan,
           s.columns, s.rows, s.truncated, s.charts
    FROM public.reports r
    JOIN public.analytics_results a ON a.id = r.result_id
        AND a.owner_id = r.owner_id AND a.access_scope = r.access_scope
    JOIN public.report_templates t ON t.report_id = r.id
    CROSS JOIN LATERAL (
        SELECT columns, rows, truncated, charts
        FROM public.report_snapshots WHERE report_id = r.id
        ORDER BY snapshot_no DESC LIMIT 1
    ) s
), sources AS (
    SELECT result_id, title, data_set_id, source_id, plan, columns, rows, truncated, -1 AS position
    FROM latest
    UNION ALL
    SELECT l.result_id, c.chart_spec->>'title', c.data_set_id, c.source_id, c.sql,
           to_jsonb(ARRAY(SELECT jsonb_object_keys(chart #> '{data,rows,0}'))),
           chart #> '{data,rows}', coalesce((chart #>> '{data,truncated}')::boolean, false), c.position
    FROM latest l
    CROSS JOIN LATERAL jsonb_array_elements(l.charts) chart
    JOIN public.result_charts c ON c.id = chart->>'id' AND c.result_id = l.result_id
    WHERE c.data_set_id <> l.data_set_id AND jsonb_typeof(chart #> '{data,rows,0}') = 'object'
), distinct_sources AS (
    SELECT DISTINCT ON (result_id, data_set_id) *
    FROM sources ORDER BY result_id, data_set_id, position
), payloads AS (
    SELECT result_id, jsonb_agg(jsonb_build_object(
        'name', title, 'columns', columns, 'rows', rows, 'truncated', truncated,
        'dataSetId', data_set_id, 'sourceId', source_id, 'sql', '', 'numericColumns', '[]'::jsonb,
        'refreshPlan', plan
    ) ORDER BY position, data_set_id) AS payload
    FROM distinct_sources GROUP BY result_id
)
UPDATE public.analytics_results a SET dashboard_data = p.payload
FROM payloads p WHERE a.id = p.result_id;
