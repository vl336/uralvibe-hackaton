-- Старым данным нельзя назначать текущие права владельца задним числом.
-- NULL означает неизвестную область и закрывает доступ до пересоздания результата.
ALTER TABLE public.conversations ADD COLUMN access_scope text;
ALTER TABLE public.analytics_results ADD COLUMN access_scope text;
ALTER TABLE public.reports ADD COLUMN access_scope text;
