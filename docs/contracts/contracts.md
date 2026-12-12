# Контракты v0.1 (draft)

JSON camelCase, UUID strings, UTC ISO 8601, enum lowercase strings, null только по схеме. API routes сохранены по согласованному дизайну; версия документа 0.1, breaking changes через журнал и согласование. Public API bearer JWT (refresh cookie HttpOnly/Secure/SameSite, CSRF для cookie endpoints). Private API service authentication, TLS; пользовательские права формирует API, не клиент. Agent endpoint `/api/analytics-agent/chat` существующий; целевой wire contract ниже несовместим с текущим — внедрять синхронно. HTTP ошибки ProblemDetails + `code`, `traceId`; 400 validation, 401 auth, 403/404 access, 409 duplicate conflict/concurrency, 503 upstream. После SSE headers — terminal event, не HTTP статус. IDs в примерах UUID.

## 1. Public API
| Method + path | Request | Response |
|---|---|---|
| POST /api/auth/register | email, password, name | 201 `{userId}`, сервер присваивает роль `user` |
| POST /api/auth/login | email, password | 200 `{accessToken,expiresIn}` + refresh cookie |
| POST /api/auth/refresh | refresh cookie | rotated access token + rotated cookie; повтор отозванного токена отзывает сессии |
| POST /api/auth/logout | refresh cookie | 204; refresh session отозвана |
| GET /api/users/me | bearer JWT | 200 `{id,email,name,role}` |
| GET /api/users?search= | search, cursor, limit | safe directory items(id,name), nextCursor; reports.share required |
| GET /api/conversations | cursor,limit | items(id,title,updatedAt),nextCursor |
| POST /api/conversations | title | 201 id,title |
| PATCH /api/conversations/{id} | title | 200 id,title |
| DELETE /api/conversations/{id} | — | 204 soft delete; cancel active run or 409 |
| GET /api/conversations/{id}/messages | cursor,limit | items(id,role,content,createdAt,resultId?,runId?),nextCursor; redact revoked history |
| POST /api/conversations/{id}/messages | content,clientMessageId | SSE public events |
| GET /api/runs/{id} | — | id,status,resultId?,messageId?,errorCode? |
| POST /api/runs/{id}/cancel | — | 202 cancel requested or 409 terminal |
| GET /api/results/{id} | — | ResultDto, owner or active report ACL + scope |
| POST /api/results/{id}/export | datasetId,viewConfig,format | Файл XLSX, CSV или SQL. См. [экспорт](#7-экспорт). |
| GET /api/reports?scope=owned/shared | cursor,limit | report summaries + capabilities |
| POST /api/reports | resultId,title,description?,viewConfig | 201 id,version |
| GET /api/reports/{id} | — | ReportDto |
| PATCH /api/reports/{id} | title?,description?,viewConfig?,version | 200 ReportDto; stale version 409 |
| DELETE /api/reports/{id} | — | 204 owner |
| GET /api/reports/{id}/access | — | userId,permission,grantedAt (owner) |
| POST /api/reports/{id}/access | userId,permission=viewer | 201 or idempotent 200 |
| DELETE /api/reports/{id}/access/{userId} | — | 204 |
| POST /api/reports/{id}/export | format,viewConfig? | Файл XLSX, CSV или SQL. См. [экспорт](#7-экспорт). |
| GET /api/admin/users | — | `{id,email,name,accountRole,assignments}` |
| GET /api/admin/roles | — | `{availablePermissions,roles:[{code,name,permissions,dataGrants}]}` |
| PUT /api/admin/users/{id}/roles | `{assignments:[{roleCode,allOrganizations,organizationScopes:[{organizationUnitId,includeChildren}]}]}` | 204, full replacement |
| PUT /api/admin/roles/{roleCode}/permissions | `{permissions:[code],dataGrants:[{sourceKey,allowedColumns,allowedMetrics,operation}]}` | 204, full replacement |

No execute-sql endpoint. Report scope=owned/shared lists exclude or redact unauthorized metadata. Pagination default 20 max 100 (proposal). Admin endpoints require the account role `admin`; capabilities are UX hints only and backend rechecks each call.

Администрирование доступа использует data-роли `HR_ANALYST`, `MANAGER`, `RECRUITER`; `ADMIN` из матрицы безопасности соответствует `user_accounts.role=admin`, которое открывает admin endpoints, но не даёт доступ к HR-данным. Ручки чтения пользователей и data-ролей нужны администратору для просмотра текущих назначений и выбора целей. Для data-роли задаются операции `analytics.execute` и `reports.share`, grants вида `{sourceKey,allowedColumns,allowedMetrics,operation}` (операция источника — `read`) и область подразделений для пользовательского назначения. Новые аккаунты не получают data-role автоматически. Сохранённые grants пока не применяются при выполнении аналитических запросов, поэтому аналитика и отчёты остаются закрытыми.

`POST /api/auth/*` requires an HTTPS `Origin` from `Identity:AllowedOrigins`. The refresh cookie is named `__Host-hr_refresh` and uses `HttpOnly`, `Secure`, `SameSite=Strict` and `Path=/` in all environments. Refresh tokens rotate and are stored as hashes. Analytics and report routes stay closed until query execution can enforce data grants and organization scopes.

## 2. Chat / SSE
`POST /api/conversations/{id}/messages`, header Authorization: Bearer, body:
```json
{"content":"А теперь по месяцам за 2025 год", "clientMessageId":"00000000-0000-4000-8000-000000000001"}
```
ConversationId from route, userId from validated JWT; no history/role/grants from browser. API transaction creates message+run, unique clientMessageId in conversation; duplicate same content returns existing run (SSE run_started and terminal if done, or 409 RUN_ACTIVE with runId in ProblemDetails); different content same ID → 409 IDEMPOTENCY_CONFLICT. One active run per conversation; GET run is recovery after disconnect, no blind retries.

Response `text/event-stream` UTF-8, browser fetch POST + incremental SSE parser, not EventSource. `event: ...` + `data: <JSON>` + blank line; heartbeat comments optional. Public events:
| event | payload | meaning |
|---|---|---|
| run_started | runId,messageId | persisted run + user message |
| stage_changed | runId,stage | schema_loading/query_execution/analyzing |
| completed | runId,resultId,messageId | committed result + assistant reply |
| clarification | runId,messageId,question | committed clarification, no resultId |
| error | runId,code,message | sanitized terminal error |
| cancelled | runId | terminal cancelled |

Exactly one terminal event if connection stays open. No raw text_delta, SQL/tool args or rows streamed to browser before validation. Result fetched after completed. On denied/refusal analytical answer can have empty datasets and intent text; persisted as completed only after safe checks.

## 3. API → Agent
`POST /api/analytics-agent/chat` (internal only, service identity). AgentRequest:
```json
{
  "runId":"00000000-0000-4000-8000-000000000010",
  "question":"А теперь по месяцам за 2025 год",
  "history":[{"question":"Покажи численность ТМК","answer":"Уточните период"}],
  "historyDataScope":{"sources":[],"classification":"internal","policyVersion":4},
  "accessContext":{
    "userId":"00000000-0000-4000-8000-000000000011",
    "policyVersion":4,
    "grants":[{
      "source":"analytics.headcount",
      "allowedColumns":["ou_id","rep_dt","hc"],
      "allowedMetrics":["headcount"],
      "orgScope":{"kind":"explicit","ouIds":[101,102]},
      "operations":["read"]
    }]
  }
}
```
| field | origin / meaning |
|---|---|
| runId | AnalyticsService creates and persists |
| question | current frontend content, ≤4000 chars (proposal) |
| history | HistoryBuilder: last ≤10 permitted completed pairs before message, token budget; ascending sequence |
| historyDataScope | union of proven scope of included answers; empty only if no data-bearing turns |
| accessContext.userId | authenticated user |
| policyVersion | current DB policy epoch |
| grants | effective source-column-metric-org tuples, no Cartesian expansion between roles |
| orgScope | kind explicit with nonempty ouIds; all only if explicitly granted, none omitted; historical expansion conservative |

Source keys are logical IDs mapped to protected views by Agent; example `analytics.headcount` is proposed, not existing DDL view. Unknown grants → deny. Agent validates service identity and contract; no privileges from tool arguments. Short-lived authenticated run context, bounded execution; final API rechecks current rights before publishing. Revocation during run: cancel/reject on policy change before subsequent access where feasible; see security.md for strict production requirements.

## 4. Agent → API
SSE internal events: `tool_started {id,name}`, `tool_completed {id,name,succeeded}`, `text_delta {text,round}` (buffer/discard on API), `completed` below, `error {code,message}`. Legacy `AgentSseStream` uses `dataSets` and `needsClarification`; migrate both sides to target `datasets` and `status`, don't mix contracts. Target completed:
```json
{
  "runId":"00000000-0000-4000-8000-000000000010",
  "status":"completed",
  "intent":"chart",
  "answer":"Численность в январе — 1240.",
  "datasets":[{
    "key":"hc_month","name":"Динамика численности",
    "columns":[{"key":"month","label":"Месяц","type":"date","unit":null},{"key":"headcount","label":"Численность","type":"integer","unit":"чел."}],
    "rows":[{"month":"2025-01-31","headcount":1240}],
    "executedSql":"SELECT rep_dt AS month, SUM(hc) AS headcount FROM analytics.headcount WHERE rep_dt >= '2025-01-01' AND rep_dt < '2026-01-01' GROUP BY rep_dt ORDER BY rep_dt",
    "truncated":false,"executionTimeMs":45
  }],
  "visualization":{"type":"line","datasetKey":"hc_month","xKey":"month","yKeys":["headcount"],"title":"Численность по месяцам"},
  "dataScope":{"sources":[{"source":"analytics.headcount","columns":["rep_dt","hc","ou_id"],"metrics":["headcount"],"orgScope":{"kind":"explicit","ouIds":[101,102]}}],"classification":"internal","policyVersion":4}
}
```
Example synthetic values. Executed SQL is exact validated statement (bound parameters redacted as needed; mandatory DB scope may be enforced outside SQL, expose scope description separately). Do not pretend these view names already exist. `needs_clarification` status: answer is question, datasets=[], visualization=null; scope reflects any history/data used in answer. API stores scope for message even without result. Error terminal is separate. Unknown/missing scope for data-bearing reply → fail closed.

Column type enum: string, integer (safe JS integer), number (finite), decimal (exact string), boolean, date (YYYY-MM-DD), datetime (ISO UTC). JSON null allowed for cells; keys must match columns. Decimal conversion only for chart if representable, no loss for display/export. Dataset size limits enforced. Visualization type table/bar/line/area/donut (table → null config), optional; validated x/y keys and compatible types. Model proposes chart; never supplies replacement rows. SQL provenance collected from executor, not model's answer. DataScope derived from trusted source accesses including filters/joins, all tool outputs used and history scope (conservative superset). No raw protected rows to LLM.

## 5. ResultDto API → Web
Same logical fields answer, intent, datasets, visualization; add `id` (resultId), `runId`, `createdAt`; each dataset has stable UUID `id` (mapping internal `key`), visualization `datasetId` (not datasetKey). Do not expose internal grants, raw tool calls or full DataScope; safe `scopeDescription`, `truncated` and source time may be shown. `GET /api/results/{id}` must check ownership or current active ACL via a report with that exact result + scope. For sharing model full snapshot is intentionally accessible, not just displayed slice. No access to owner's conversation via report.

## 6. ViewConfig and reports
```json
{
  "resultId":"00000000-0000-4000-8000-000000000020",
  "title":"Численность ТМК",
  "viewConfig":{
    "datasetId":"00000000-0000-4000-8000-000000000021",
    "filters":[{"column":"headcount","operator":"gte","value":300}],
    "sorting":[{"column":"headcount","direction":"desc"}],
    "visibleColumns":["month","headcount"],
    "viewMode":"chart",
    "chart":{"type":"line","xKey":"month","yKeys":["headcount"],"title":"Динамика"}
  }
}
```
Operators eq/neq/gt/gte/lt/lte/contains/in/between/isNull; AND between filters; between inclusive two values, contains case-insensitive ordinal, null only matches isNull, null sort last; typed comparison, no arbitrary code. Stable tie-break original row order. Validate allowed column keys/types, limits (20 filters, 5 sorts proposed), dataset belongs result, chart uses compatible data. UI local filtering and export server use same semantics/fixtures; graph and table use same derived rows. Do not recalculate non-additive metrics, original answer labeled as unfiltered; truncated warns local subset only. CSV escaping/formula-injection mitigation; exports recheck access.

ReportDto: id,owner{id,name},resultId,title,description?,viewConfig,version,createdAt,updatedAt,myPermission(owner/viewer),capabilities{canEdit,canShare,canExport}. POST access body `{ "userId": "<uuid>", "permission":"viewer" }`. Share only owner with reports.share and both sender/recipient grants cover entire result. Reject incompatible scope, don't filter snapshot. Viewer can change ephemeral view; no update persisted. All examples draft, no generated clients included yet.

## 7. Экспорт

Бэкенд должен формировать файлы по сохранённому результату. Для отчёта без `viewConfig` применяются сохранённые настройки отчёта. В запросе экспорта результата `datasetId` должен принадлежать этому результату и совпадать с `viewConfig.datasetId`. Бэкенд на каждом запросе проверяет право экспорта, актуальный ACL и доступ ко всему `DataScope`, затем валидирует `ViewConfig` по правилам раздела 6. Клиент передаёт идентификаторы и настройки представления.

| `format` | `Content-Type` | Содержимое |
| --- | --- | --- |
| `xlsx` | `application/vnd.openxmlformats-officedocument.spreadsheetml.sheet` | Книга Excel с заголовками и строками выбранного набора. Применяются фильтры, сортировка и порядок видимых столбцов. Сервер сохраняет точные десятичные значения, при необходимости записывая их как текст. |
| `csv` | `text/csv; charset=utf-8` | Те же заголовки и строки в UTF-8 с экранированием разделителей, кавычек и переводов строк. Текстовые ячейки и заголовки защищены от интерпретации как формулы. |
| `sql` | `application/sql; charset=utf-8` | Сохранённый выполненный запрос выбранного набора из SQL provenance с редактированием чувствительных параметров. Фильтры и сортировка интерфейса к запросу не дописываются. |

При успехе сервер отвечает `200` с телом файла и `Content-Disposition: attachment` с именем и расширением выбранного формата. CSV и XLSX строятся из сохранённого снимка, включая его ограничение по строкам при `truncated=true`. При отсутствии SQL provenance сервер возвращает `409` с кодом `SQL_EXPORT_UNAVAILABLE`. При неизвестном формате или некорректном наборе либо `ViewConfig` сервер возвращает `400`. Ошибки доступа используют `401`, `403` или `404` согласно правилам API.
