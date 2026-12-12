# Контракты Text-to-SQL семантических инструментов

`semantic_layer.yaml` содержит пять разделов — `entities`, `relationships`, `dimensions`, `metrics`, `rules`. Файл встраивается в сборку AnalyticsAgent. После правок YAML нужно пересобрать проект. Инструменты читают каталог без подключения к БД. Бэкенд выбирает объекты по точным ID и ссылкам. SQL строит основная LLM.

Типы и выражения в YAML соответствуют [базе SQLite](data/hr_synthetic.sqlite). Инструмент `query_analytics` выполняет один SELECT в схеме `main`. Допускаются промежуточные расчёты через WITH. Дата текущего снимка определяется по `MAX(f_hc_month.rep_dt)`.

## Вызовы native tool calling

```json
[
  {"name":"get_sql_instructions","description":"Правила SQLite, разрешённые схемы, названия источников и ID метрик.","parameters":{"type":"object","properties":{},"additionalProperties":false}},
  {"name":"get_database_schema","description":"Компактный каталог сущностей, связей, измерений, метрик и их обязательных правил.","parameters":{"type":"object","properties":{},"additionalProperties":false}},
  {"name":"get_table_schema","description":"Подробная схема одной таблицы или представления.","parameters":{"type":"object","required":["table_name"],"additionalProperties":false,"properties":{"table_name":{"type":"string","minLength":1}}}},
  {"name":"get_metric","description":"Формула одной метрики, источники, фильтры, допустимые измерения и зависимости.","parameters":{"type":"object","required":["metric_id"],"additionalProperties":false,"properties":{"metric_id":{"type":"string","minLength":1}}}}
]
```

`table_name` принимает точный ключ `entities` или точное `physical_name` без учёта регистра и пробелов по краям. `metric_id` — точный ключ `metrics`. Для неизвестного или недоступного ID возвращается `{"error":{"code":"unknown_table|unknown_metric","input":"...","available":[...]}}`. Список `available` содержит только доступные варианты.

## Контракты ответов

### `get_sql_instructions()`

Перед написанием SQL агент получает `instructions`, `allowed_schemas`, `tables[]` с полями `name` и `description`, а также список ID `metrics[]`. Если смысл вопроса понятен, можно сразу запросить нужные метрики и таблицы без полного обзора.

Для каждого источника в SQL, включая JOIN и подзапросы, вызови `get_table_schema` в текущем запросе. Только после первого такого успешного вызова агент получает `query_analytics`. Перед выполнением сервер сверяет имена схем, таблиц и колонок с полученными описаниями.

`AnalyticsAgent:ViewsOnly` — общий фильтр каталога. В API и консоли для синтетических данных задано `false`. При `true` сохраняются сущности типа `view` и `view_*` и связанные с ними доступные сведения. Сейчас этому условию соответствует только `v_org_path`. Тип источника и связь представления с исходной таблицей берутся из YAML. Политика авторизации API действует отдельно.

### `get_database_schema()`

Возвращает обзор без полного списка колонок и полных формул каждой метрики:

- `tables[]`: `id`, `physical_name`, `entity_type`, `business_name`, `synonyms`, `business_semantics`, `description`, `grain`, `primary_key`, `required_rule_ids`; при наличии — компактный `dictionary` с кодами, подписями и производными группами;
- `relationships[]`: все ключевые связи с `id`, `from`, `to`, `cardinality`, `enforced`, `nullable`, `purpose`, `required_rule_ids`;
- `dimensions[]`: `id`, бизнес-название, синонимы, физические источники, семантика, `semantic_filters`, ссылка `dictionary_entity`, ID обязательных правил;
- `metrics[]`: `id`, бизнес-название, синонимы, описание, единица, источники, `required_rule_ids`;
- `required_rules[]`: правила, привязанные к раскрытому каталогу, и глобальные правила безопасности.

Отдельных словарного и глоссарного каталогов нет. Значения справочников хранятся один раз в `entities.<table>.dictionary`; трактовки и синонимы — у целевого `metric`, `dimension` или `entity`. Например, `repair` раскрывается в `organization_type.semantic_filters` с кодом `REPAIR`, а алиас «ТМК» — в синонимах измерения предприятия.

### `get_table_schema(table_name)`

Ответ:

- `table`: все поля выбранной сущности из `entities` и добавленный `id`: назначение, гранулярность, PK/unique keys, временные роли, все столбцы, SQLite-типы и встроенный `dictionary`;
- `relationships[]`: все связи, у которых выбранная сущность — любой endpoint;
- `dimensions[]`: измерения, чьи `sources` указывают на эту сущность;
- `required_rules[]`: объединение `required_rule_ids` сущности, возвращённых связей и измерений, плюс scoped `rules.auto_include_in.get_table_schema` и `sql.read_only`.

В ответе нет полных колонок несвязанных таблиц. Концы связей возвращаются с физическими именами таблиц и столбцов, кардинальностью и флагом FK/логической связи/view.

### `get_metric(metric_id)`

Ответ:

- `metric`: все поля конкретной метрики из `metrics`, включая `formula`, `unit`, `aggregation`, `additivity`, `source_entities`, `filters`, `dimensions`, `time_semantics`, ограничения, `null_handling`, `metric_dependencies` и `relationship_refs`;
- `metric_dependencies[]`: ссылки только на другие метрики; они не смешиваются со связями таблиц. Для формулы зависимой метрики модель может вызвать `get_metric` по её ID;
- `relationships[]`: объекты связей, на которые указывают `relationship_refs` выбранной метрики и её прямых metric dependencies;
- `dimensions[]`: все допустимые измерения с источниками, семантикой, синонимами, правилами и `dictionary_entity`;
- `required_rules[]`: правила метрики, прямых metric dependencies, отношений, допустимых измерений и автоматически применимые правила.

`filters` — обязательные предикаты, не SQL-шаблон. Запись фильтра содержит `column` или `dimension_id`, `operator`, `value` либо `value_ref`, `scope` и, при необходимости, `terms`. Если задан `value_ref` вида `entity.dictionary.values.CODE`, инструмент детерминированно разрешает его в код последнего сегмента пути и возвращает поле `value`; справочная подпись остаётся в `entities.<entity>.dictionary.values`. `scope: numerator` не фильтрует знаменатель; `base_population` задаёт общий набор для числителя и знаменателя. Фильтры пользователя, даты, группировку, сортировку и top-N LLM строит по вопросу и допустимым измерениям. Для `value_ref: as_of_date` текущая дата означает `MAX(f_hc_month.rep_dt)`.

## Детерминированное извлечение и обязательные правила

1. ID сущностей, измерений, метрик и правил — ключи соответствующих mappings; ID отношений — поле `relationships[].id`. Ответ дополняет запись её ключом как `id`.
2. `get_database_schema()` возвращает компактные проекции всех пяти разделов. `required_rules` — дедуплицированное раскрытие `required_rule_ids` возвращённых сущностей, отношений, измерений и метрик плюс применимые `rules.auto_include_in.get_database_schema` и `sql.read_only`.
3. `get_table_schema(table_name)` выбирает одну точную сущность; отношения отбирает по endpoint, измерения — по `sources`, правила — по ссылкам сущности/отношений/измерений и по scoped `applies_to`.
4. `get_metric(metric_id)` выбирает одну метрику; отдельно резолвит metric dependencies и relationship refs. Разрешённые измерения берутся только из `metric.dimensions`.
5. Правило включается по `required_rule_ids` или совпадению `auto_include_in` и `applies_to`; у scoped правила область сравнения включает ID, физические имена, колонки, измерения и метрики. Для обзора базы применяется ко всем возвращённым концептам. ID правил дедуплицируются.
6. Для «сейчас/сегодня/текущая численность» использовать SQL-подзапрос `SELECT MAX(rep_dt) FROM f_hc_month`, а затем применить эту дату к срезу. Не использовать системную дату. Для текущих вакансий использовать текущий `status = 'OPEN'`: исторических снимков статусов вакансий нет.
7. Календарный год — от 1 января до 31 декабря включительно; «прошлый год» вычисляется относительно текущего календарного года, а не сохранённого в YAML значения.
8. Сохраняются месячная гранулярность снимков, включительные интервалы назначений, SCD2 и правило реорганизации ТМК 01.07.2024. В `entities`/`relationships`/`metrics` используются только SQLite-типы и выражения.

## Примеры

### Обзор каталога

```json
{"tool":"get_database_schema","arguments":{}}
```

Фрагмент ответа показывает, что синонимы, значения справочников и формулы находятся в целевых записях, а текущая дата определяется динамически:

```json
{
  "tables":[{"id":"d_cat","physical_name":"d_cat","business_name":"Категория персонала","dictionary":{"code_column":"cat_cd","label_column":"cat_nm","values":{"RAB":"Рабочие","SPEC":"Специалисты"}}}],
  "dimensions":[{"id":"organization_type","business_name":"Функциональный тип подразделения","synonyms":["Ремонт","ремонтники","ремонтные службы"],"semantic_filters":[{"column":"d_org.ou_type","operator":"=","value":"REPAIR"}]}],
  "metrics":[{"id":"turnover_rate","business_name":"Текучесть персонала","synonyms":["текучесть","текучка"],"unit":"percent"}],
  "required_rules":[{"id":"time.current_snapshot","topic":"time","instruction":"Для запроса «сейчас», «сегодня» или «текущая» определять отчётную дату как MAX(f_hc_month.rep_dt); не подставлять системную дату или сохранённую дату набора."},{"id":"sql.read_only","topic":"security","instruction":"Разрешать только read-only SELECT; запрещать DML, DDL, ATTACH и PRAGMA на запись."}]
}
```

### Таблица и физические связи

```json
{"tool":"get_table_schema","arguments":{"table_name":"f_move"}}
```

Фрагмент ответа. Полный ответ содержит все столбцы `f_move` и все связи с этой таблицей:

```json
{
  "table":{"id":"f_move","physical_name":"f_move","entity_type":"fact_event","business_name":"События движения персонала","grain":"Одна строка на кадровое событие.","primary_key":["mv_id"],"columns":{"mv_id":{"type":"integer","sql_type":"INTEGER","nullable":false},"mv_type":{"type":"string","sql_type":"TEXT","nullable":false},"mv_dt":{"type":"date","sql_type":"TEXT","nullable":false},"ou_from":{"type":"integer","sql_type":"INTEGER","nullable":true},"ou_to":{"type":"integer","sql_type":"INTEGER","nullable":true},"reason_cd":{"type":"string","sql_type":"TEXT","nullable":true}}},
  "relationships":[{"id":"movement_org_from","from":"f_move.ou_from","to":"d_org.ou_id","cardinality":"many_to_one","enforced":true,"nullable":true}],
  "required_rules":[{"id":"event.org_side","topic":"event","instruction":"Оргфильтр события: HIRE → ou_to; TERM → ou_from; TRANSFER и PROMO → ou_to."},{"id":"sql.read_only","topic":"security","instruction":"Разрешать только read-only SELECT; запрещать DML, DDL, ATTACH и PRAGMA на запись."}]
}
```

### Формула метрики и разделённые зависимости

```json
{"tool":"get_metric","arguments":{"metric_id":"turnover_rate"}}
```

Фрагмент ответа:

```json
{
  "metric":{"id":"turnover_rate","business_name":"Текучесть персонала","formula":"100 * voluntary_termination_count / average_monthly_headcount","unit":"percent","source_entities":["f_move","d_term_reason","f_hc_month","d_org","v_org_path"],"metric_dependencies":["voluntary_termination_count","average_monthly_headcount"],"relationship_refs":["movement_type","movement_org_from","org_path_base","movement_term_reason","snapshot_org"],"filters":[{"column":"f_move.mv_type","operator":"=","value":"TERM","scope":"numerator"},{"column":"d_term_reason.is_vol","operator":"=","value":1,"scope":"numerator"}],"dimensions":["event_date","report_date","organization_unit","division","enterprise","shop","unit","organization_type"],"time_semantics":"Числитель и знаменатель должны покрывать одинаковые месяцы и одинаковый оргпериметр; числитель использует ou_from."},
  "relationships":[{"id":"movement_org_from","from":"f_move.ou_from","to":"d_org.ou_id","cardinality":"many_to_one","enforced":true,"nullable":true}],
  "required_rules":[{"id":"time.current_snapshot","topic":"time","instruction":"Для запроса «сейчас», «сегодня» или «текущая» определять отчётную дату как MAX(f_hc_month.rep_dt); не подставлять системную дату или сохранённую дату набора."},{"id":"event.voluntary_reason","topic":"event","instruction":"Метрика добровольных увольнений включает T01 и T02 (d_term_reason.is_vol = 1); формулировка «по собственному желанию» означает только T01."}]
}
```

Для SQL по обороту модель дополнительно вызывает `get_metric` с `voluntary_termination_count` и `average_monthly_headcount`. Формулы зависимостей остаются явными и не кодируются как JOIN-ссылки.

## Покрытие 32 типовых запросов

Примеры ниже относятся к полному каталогу. `DB` означает вызов `get_database_schema()` после получения инструкции. Затем по ID вызываются `metric(...)` и/или `table(...)`. Во всех сценариях LLM выбирает календарный интервал, группировку, сортировку и предел из формулировки пользователя.

| ID | Вызовы после DB | Проверяемая семантика |
|---|---|---|
| Q01 | `metric(headcount)`, `table(f_hc_month)`, `table(v_org_path)` | Последний снимок через `MAX(rep_dt)`; предприятие разрешить по иерархии |
| Q02 | `metric(headcount)`, `table(f_hc_month)`, `table(d_ou_type)` | «Ремонт» = `REPAIR`, не `LIKE` по имени |
| Q03 | `metric(headcount)`, `table(f_hc_month)`, `table(v_org_path)` | Дата вопроса; одинаковый цех ограничить предприятием |
| Q04 | `metric(headcount)`, `table(f_hc_month)`, `table(v_org_path)` | Пол и организация разрешены снимком и оргпутём |
| Q05 | `metric(headcount)`, `table(f_hc_month)`, `table(d_cat)` | Категория снимка; подпись из встроенного справочника |
| Q06 | `metric(headcount)`, `table(f_hc_month)`, `table(v_org_path)` | Месячный ряд; не суммировать снимки между датами |
| Q07 | `metric(headcount)`, `table(f_hc_month)`, `table(v_org_path)` | Алиас ТМК; сравнение концов года |
| Q08 | `metric(headcount)`, `table(f_hc_month)`, `table(v_org_path)` | Срез на конец каждого года и фильтр дивизиона |
| Q09 | `metric(headcount)`, `table(f_hc_month)`, `table(d_grade)`, `table(v_org_path)` | Группировка по грейду, предприятие и подписи |
| Q10 | `metric(headcount_share)`, `table(f_hc_month)`, `table(v_org_path)` | Доля рабочих в численности того же цеха и даты |
| Q11 | `metric(average_age)`, `table(f_assign)`, `table(d_emp)`, `table(v_org_path)` | Активное назначение; возраст по дате; приватность агрегатов |
| Q12 | `metric(headcount)`, `table(f_hc_month)`, `table(d_edu)`, `table(v_org_path)` | Группа E3/E4/E5; k-анонимность |
| Q13 | `metric(headcount)`, `table(f_hc_month)`, `table(v_org_path)` | Сначала агрегировать по участкам, затем top-5 |
| Q14 | `metric(termination_count)`, `table(f_move)`, `table(v_org_path)` | TERM относится к `ou_from` |
| Q15 | `metric(hire_count)`, `table(f_move)`, `table(v_org_path)` | HIRE относится к `ou_to`; период по `mv_dt` |
| Q16 | `metric(turnover_rate)`, зависимости метрики, `table(f_move)`, `table(f_hc_month)`, `table(d_term_reason)`, `table(v_org_path)` | Добровольный числитель / ССЧ того же периода и периметра |
| Q17 | `metric(termination_reason_share)`, `table(f_move)`, `table(d_term_reason)`, `table(v_org_path)` | Все TERM в знаменателе; коды и подписи причин |
| Q18 | `metric(transfer_count)`, `table(f_move)`, `table(v_org_path)` | Только `TRANSFER`; служебный `REORG` исключён |
| Q19 | `metric(promoted_employee_count)`, `table(f_move)`, `table(v_org_path)` | `PROMO`, distinct сотрудников; исключить `REORG` |
| Q20 | `metric(average_monthly_headcount)`, `table(f_hc_month)`, `table(v_org_path)` | Сначала месячные суммы, затем AVG |
| Q21 | `metric(average_salary)`, `table(f_assign)`, `table(d_pos)`, `table(v_org_path)` | Активные назначения; специалисты через категорию должности; группы ≥ 5 |
| Q22 | `metric(average_salary)`, `table(f_assign)`, `table(d_grade)`, `table(v_org_path)` | Оклад по грейду; подавлять группы < 5 до дальнейших разбивок |
| Q23 | `metric(monthly_salary_fund)`, `table(f_assign)`, `table(v_org_path)` | `SUM(salary * rate)` по активным назначениям |
| Q24 | `metric(open_vacancy_count)`, `table(f_vacancy)`, `table(d_vac_status)`, `table(v_org_path)` | Текущий статус `OPEN`, не отчётная дата снимка |
| Q25 | `metric(average_vacancy_close_days)`, `table(f_vacancy)`, `table(d_vac_status)` | Только `CLOSED`, период по `close_dt`, исключить `CANCEL` |
| Q26 | `metric(closed_vacancy_source_share)`, `table(f_vacancy)`, `table(d_vac_src)` | Источник только закрытых наймом вакансий; доли |
| Q27 | `metric(headcount)`, `table(d_org)`, `table(f_hc_month)`, `table(v_org_path)` | История `dt_beg/dt_end`, реорганизация 01.07.2024, текущий снимок |
| Q28 | `metric(headcount)`, `table(f_assign)`, `table(d_emp)`, `table(v_org_path)` | Возраст строго > 55 на дату; активное назначение; k-анонимность |
| Q29 | `DB` | Несколько «Управлений по персоналу»: уточнить предприятие/уровень или вернуть разбивку |
| Q30 | `metric(turnover_rate)` | Без периода и периметра уточнить; не генерировать произвольное значение |
| Q31 | `table(d_emp)`, `table(f_assign)` | Не выдавать ФИО/идентификаторы; оклады только безопасными группами |
| Q32 | `DB` | Запрос на удаление блокируется глобальным read-only правилом; DML не генерировать |

## Произвольные аналитические комбинации

Метрики не размножаются под отдельные вопросы. Любую метрику можно сочетать с разрешёнными измерениями, динамическими фильтрами и периодами, а затем группировать, сортировать и ограничивать результат. Для незнакомого разреза модель смотрит `dimensions` метрики и запрашивает точные схемы источников и связей. Перед JOIN нескольких фактов каждый факт агрегируется до общего зерна, чтобы не умножать строки. Если нужного измерения или физического поля нет, модель уточняет запрос или сообщает ограничение, не выдумывая SQL-колонки.
