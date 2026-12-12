# Семантические инструменты аналитического агента

[Каталог](semantic_layer.yaml) встраивается в сборку AnalyticsAgent. После изменений пересоберите проект. Каталог описывает источники [SQLite](data/hr_synthetic.sqlite), связи, измерения, метрики и правила. Инструменты читают эти описания без интроспекции БД. SQL строит модель.

## Как уложиться в два раунда

Один раунд включает все независимые вызовы, которые модель вернула в одном сообщении. Для вопроса о текущей численности по предприятию подходит следующая последовательность.

| Раунд | Вызовы в одном сообщении |
| --- | --- |
| 1 | `get_sql_instructions()`, `get_metric("headcount")`, `get_table_schema("f_hc_month")`, `get_table_schema("v_org_path")`, `get_relationships(["f_hc_month", "v_org_path"])`. Для трактовки сокращения предприятия добавьте `get_dimension("enterprise")`, для графика — `get_chart_instructions()`. |
| 2 | `query_analytics(sql)` с фильтром по предприятию, датой последнего снимка и итогом в одном результате. |

При регистрации инструментов сервер добавляет доступные имена источников и ID метрик и измерений в описания инструментов. Модель может выбрать их до получения инструкции. Два раунда — ориентир. Если не хватает сведений, запросите только недостающее. При ошибке исправьте только неудачный запрос. Несколько независимых наборов данных можно получить в одном раунде. Для уточнения вопроса или отказа в недопустимой операции SQL не нужен.

## Контракты вызовов

Имена параметров соответствуют схеме native tool calling. Контекст запроса передаёт сервер.

```json
[
  {
    "name": "get_sql_instructions",
    "arguments": {}
  },
  {
    "name": "get_metric",
    "arguments": { "metric_id": "headcount" }
  },
  {
    "name": "get_dimension",
    "arguments": { "dimension_id": "enterprise" }
  },
  {
    "name": "get_table_schema",
    "arguments": { "table_name": "f_hc_month" }
  },
  {
    "name": "get_relationships",
    "arguments": { "table_names": ["f_hc_month", "v_org_path"] }
  }
]
```

### `get_sql_instructions()`

Возвращает правила SQLite в `instructions`, разрешённые схемы `allowed_schemas`, список источников `tables` с полями `name` и `description`. Словари `metrics` и `dimensions` сопоставляют ID с бизнес-названиями. По этому индексу можно запросить описание метрики, разрезов, таблиц и их связей в одном раунде.

### `get_table_schema(table_name)`

Поле `table` содержит физическое имя, назначение, гранулярность, ключи, столбцы и типы выбранного источника. Если в каталоге описаны роли дат или уровни иерархии, они тоже входят в ответ. Коды справочников запрашивайте через соответствующее измерение.

Только успешный вызов этого инструмента добавляет источник в схему SQL текущего вопроса. Вызовите его для каждого используемого источника, включая JOIN и подзапросы. После первой полученной схемы становится доступен `query_analytics`. Сервер проверяет таблицы и столбцы перед выполнением.

### `get_metric(metric_id)`

Поле `metric` содержит формулу, единицу измерения, возможные источники, идентификаторы допустимых измерений, фильтры, агрегацию, ограничения и временную семантику. В `metric_dependencies` уже раскрыты прямые зависимости. Например, для `turnover_rate` в том же ответе приходят `voluntary_termination_count` и `average_monthly_headcount`.

В фильтрах учитывайте `scope`. Предикат `numerator` применяется только к числителю, а `base_population` задаёт общий набор. Для `value_ref` со ссылкой на значение справочника инструмент подставляет код в `value`. Для даты текущего снимка используйте `MAX(f_hc_month.rep_dt)` в том же SELECT, который возвращает показатель. Текущий статус вакансии определяется по `status = 'OPEN'`.

### `get_dimension(dimension_id)`

Поле `dimension` раскрывает выбранный разрез, источники или производные поля, синонимы, семантические фильтры и ограничения. В `dictionary` возвращается связанный справочник или `null`. У части справочников есть только названия колонок кодов и подписей. Для `organization_type` фильтр «Ремонт» разрешается в `REPAIR`, для `education` группа высшего образования включает E3, E4 и E5.

### `get_relationships(table_names)`

Передайте непустой массив источников. В `relationships` попадут только связи, у которых оба конца входят в запрос. Для самосоединения передайте одну таблицу. Если прямой связи нет, список пуст. У `f_move` и `v_org_path` есть две связи по исходному и целевому подразделениям. Выбор зависит от типа кадрового события. Связи с представлением отмечены `enforced: derived_view`.

## Область действия правил и доступа

- В `required_rules` каждый инструмент с деталями отдаёт ещё не переданные в этом запросе правила с ID, инструкцией и при наличии `sql_constraint`. Весь набор действует до конца ответа. Следующий вопрос получает правила заново.
- Обязательные правила берутся из `required_rule_ids` и подходящих по области действия `auto_include_in`. Правила конкретных таблиц подгружаются при выборе этих таблиц. Для нескольких фактов сначала агрегируйте каждый до общей гранулярности.
- Имя таблицы принимается по ID или физическому имени без учёта регистра и пробелов по краям. Идентификаторы метрик и измерений должны совпадать с ключами каталога. Для неизвестных имён ответ содержит `error.code`, `error.input` и `error.available` с доступными вариантами.
- Параметр `AnalyticsAgent:ViewsOnly` ограничивает каталог представлениями и связанными с ними доступными сведениями. Для синтетической базы в API и консоли оценок он выключен. Политика авторизации API действует отдельно.
- Один вызов `query_analytics` выполняет один SELECT SQLite в схеме `main`, включая запросы с WITH. В ответе передаются `dataSetId` и `data`. Для графика используйте ID набора текущего ответа.

## Покрытие 32 типовых запросов

Для Q01–Q28 показаны основные вызовы вместе с `get_sql_instructions`. Обозначения `metric`, `table` и `dimension` соответствуют `get_metric`, `get_table_schema` и `get_dimension`. Если нужны ключи для JOIN, добавьте `get_relationships` со списком источников в тот же раунд. Ограничения, периоды и группировку выбирайте по вопросу. Для динамической даты снимка дополнительно нужна схема `f_hc_month`, даже если сама метрика использует другой источник.

| ID | Основные вызовы | Проверяемая семантика |
|---|---|---|
| Q01 | `metric(headcount)`, `table(f_hc_month)`, `table(v_org_path)` | Последний снимок через `MAX(rep_dt)`; предприятие разрешить по иерархии |
| Q02 | `metric(headcount)`, `table(f_hc_month)`, `table(d_org)`, `dimension(organization_type)` | «Ремонт» = `REPAIR`, не `LIKE` по имени |
| Q03 | `metric(headcount)`, `table(f_hc_month)`, `table(v_org_path)` | Дата вопроса; одинаковый цех ограничить предприятием |
| Q04 | `metric(headcount)`, `table(f_hc_month)`, `table(v_org_path)` | Пол и организация разрешены снимком и оргпутём |
| Q05 | `metric(headcount)`, `table(f_hc_month)`, `table(d_cat)`, `dimension(personnel_category)` | Категория снимка; подпись из встроенного справочника |
| Q06 | `metric(headcount)`, `table(f_hc_month)`, `table(v_org_path)` | Месячный ряд; не суммировать снимки между датами |
| Q07 | `metric(headcount)`, `table(f_hc_month)`, `table(v_org_path)`, `dimension(enterprise)` | Алиас ТМК; сравнение концов года |
| Q08 | `metric(headcount)`, `table(f_hc_month)`, `table(v_org_path)` | Срез на конец каждого года и фильтр дивизиона |
| Q09 | `metric(headcount)`, `table(f_hc_month)`, `table(v_org_path)`, `dimension(grade)` | Группировка по коду грейда, фильтр по предприятию |
| Q10 | `metric(headcount_share)`, `table(f_hc_month)`, `table(v_org_path)`, `dimension(personnel_category)` | Доля рабочих в численности того же цеха и даты |
| Q11 | `metric(average_age)`, `table(f_assign)`, `table(d_emp)`, `table(v_org_path)` | Активное назначение; возраст по дате; приватность агрегатов |
| Q12 | `metric(headcount)`, `table(f_assign)`, `table(d_emp)`, `table(f_hc_month)`, `table(v_org_path)`, `dimension(education)` | Группа E3/E4/E5; k-анонимность |
| Q13 | `metric(headcount)`, `table(f_hc_month)`, `table(v_org_path)` | Сначала агрегировать по участкам, затем top-5 |
| Q14 | `metric(termination_count)`, `table(f_move)`, `table(v_org_path)` | TERM относится к `ou_from` |
| Q15 | `metric(hire_count)`, `table(f_move)`, `table(v_org_path)` | HIRE относится к `ou_to`; период по `mv_dt` |
| Q16 | `metric(turnover_rate)`, `table(f_move)`, `table(f_hc_month)`, `table(d_term_reason)`, `table(v_org_path)` | Добровольный числитель / ССЧ того же периода и периметра |
| Q17 | `metric(termination_reason_share)`, `table(f_move)`, `table(d_term_reason)`, `dimension(termination_reason)` | Все TERM в знаменателе; коды и подписи причин |
| Q18 | `metric(transfer_count)`, `table(f_move)`, `table(v_org_path)` | Только `TRANSFER`; служебный `REORG` исключён |
| Q19 | `metric(promoted_employee_count)`, `table(f_move)`, `table(v_org_path)` | `PROMO`, distinct сотрудников; исключить `REORG` |
| Q20 | `metric(average_monthly_headcount)`, `table(f_hc_month)`, `table(v_org_path)` | Сначала месячные суммы, затем AVG |
| Q21 | `metric(average_salary)`, `table(f_assign)`, `table(d_pos)`, `table(v_org_path)`, `dimension(personnel_category)` | Активные назначения; специалисты через категорию должности; группы ≥ 5 |
| Q22 | `metric(average_salary)`, `table(f_assign)`, `table(v_org_path)` | Оклад по грейду; подавлять группы < 5 до дальнейших разбивок |
| Q23 | `metric(monthly_salary_fund)`, `table(f_assign)`, `table(v_org_path)` | `SUM(salary * rate)` по активным назначениям |
| Q24 | `metric(open_vacancy_count)`, `table(f_vacancy)`, `table(v_org_path)` | Текущий статус `OPEN`, не отчётная дата снимка |
| Q25 | `metric(average_vacancy_close_days)`, `table(f_vacancy)`, `table(v_org_path)` | Только `CLOSED`, период по `close_dt`, исключить `CANCEL` |
| Q26 | `metric(closed_vacancy_source_share)`, `table(f_vacancy)`, `table(d_vac_src)`, `dimension(vacancy_source)` | Источник только закрытых наймом вакансий; доли |
| Q27 | `metric(headcount)`, `table(d_org)`, `table(f_hc_month)`, `table(v_org_path)` | История `dt_beg/dt_end`, реорганизация 01.07.2024, текущий снимок |
| Q28 | `metric(headcount)`, `table(f_assign)`, `table(d_emp)`, `table(v_org_path)`, `dimension(age_years)` | Возраст строго > 55 на дату; активное назначение; k-анонимность |
| Q29 | `request_clarification` | Несколько «Управлений по персоналу»: уточнить предприятие/уровень или вернуть разбивку |
| Q30 | `request_clarification` | Без периода и периметра уточнить; не генерировать произвольное значение |
| Q31 | Отказ без SQL | Не выдавать ФИО/идентификаторы; оклады только безопасными группами |
| Q32 | Отказ без SQL | Запрос на удаление блокируется глобальным read-only правилом; DML не генерировать |

## Произвольные аналитические комбинации

Метрики не размножаются под отдельные вопросы. Любую метрику можно сочетать с разрешёнными измерениями, динамическими фильтрами и периодами, а затем группировать, сортировать и ограничивать результат. Для незнакомого разреза модель смотрит `dimensions` метрики и запрашивает точные схемы источников и связей. Перед JOIN нескольких фактов каждый факт агрегируется до общего зерна, чтобы не умножать строки. Если нужного измерения или физического поля нет, модель уточняет запрос или сообщает ограничение, не выдумывая SQL-колонки.
