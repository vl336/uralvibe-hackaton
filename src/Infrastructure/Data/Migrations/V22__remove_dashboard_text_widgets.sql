-- Убираем только текстовые виджеты. Ответы агента, координаты и порядок остальных карточек сохраняются.
UPDATE public.dashboards AS d
SET widgets = COALESCE((
        SELECT jsonb_agg(widget ORDER BY position)
        FROM jsonb_array_elements(d.widgets) WITH ORDINALITY AS w(widget, position)
        WHERE NOT EXISTS (
            SELECT 1 FROM jsonb_array_elements(d.sources) AS s(source)
            WHERE source->>'kind' = 'text' AND source->>'id' = widget->>'sourceId'
        )
    ), '[]'::jsonb),
    sources = jsonb_path_query_array(d.sources, '$[*] ? (@.kind != "text")'),
    version = d.version + 1
WHERE d.sources @> '[{"kind":"text"}]'::jsonb;
