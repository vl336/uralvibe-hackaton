# Security — блокирующие инварианты

## Вход и сессии

API поддерживает вход по email и паролю, короткоживущий JWT и refresh-сессии. Refresh-токен передаётся по HTTPS в cookie `__Host-hr_refresh` с `HttpOnly`, `Secure` и `SameSite=Strict`. В App DB хранится SHA-256 хеш токена. При обновлении выдаётся новая сессия. Повторное предъявление отозванного токена до истечения его срока отзывает активные сессии аккаунта. Маршруты с cookie принимают только настроенные HTTPS origin. JWT содержит `sub` и `jti`. Статус и роль аккаунта сервер читает из App DB.

Регистрация присваивает аккаунту роль `MEMBER`. При проверке JWT сервер читает актуальную роль из `user_accounts` и использует её для проверок ASP.NET. `GET /api/users/me` возвращает одну роль. Администрирование ролей, разрешения на источники и области подразделений относятся к FR‑02.

Для запуска требуются внешние конфигурации `ConnectionStrings__Application`, `Identity__SigningKey` (не менее 32 случайных байт) и `Identity__AllowedOrigins__0` (HTTPS origin клиента). В `Development` Evolve применяет миграции при запуске. Вход и регистрация ограничены до 20 запросов на IP за 15 минут. За reverse proxy необходимо настроить доверенные forwarded headers.

Маршруты аналитики и отчётов требуют JWT и остаются закрытыми до проверки сохранённых разрешений при выполнении запросов к HR-данным.

## Trust boundaries
Browser untrusted. API authenticates user and computes effective grants for the account's role. Never accept userId/roles/grants from message payload; JWT signature/issuer/audience/expiry validation and current account status. Agent reachable only private network + service authentication. Authenticated API is only allowed caller. LLM untrusted; tool schema excludes access context. HR DB read-only restricted account, no superuser/owner/BYPASSRLS, no unrestricted base table grants.

## Authorization algorithm
1. Resolve the account role → functional permissions + source/column/metric grants + organizational scope. Expand historical hierarchy conservatively using source catalog; unknown org scope → deny; empty → none. Functional `analytics.execute` alone never grants data.
2. Filter schema and semantic metadata by grants. SQL AST allowlist exactly one SELECT (CTE/subqueries checked recursively); reject DML/DDL, multi-statement, SELECT INTO, locks, unsafe functions, system catalogs, ambiguous lineage, cross-source leakage. Set statement_timeout, read-only transaction, bounded rows/columns.
3. Enforce row/column permissions *before aggregation*. Recommended MVP: protected views for non-sensitive metrics and narrowly defined parameterized templates/functions for protected metrics; DB policies or trusted source rewrite to scope each table reference (including CTEs/joins). Reject SQL shapes not provably enforceable. A global WHERE after arbitrary joins/aggregate is insufficient. For two grants with different fields/scopes, restrict to row sets covering all referenced fields; do not union scopes separately. `d_emp` direct rows never available. `f_move` consider both ou_from and ou_to; reject transfers involving out-of-scope side unless explicit safe policy. Use role/session context that model SQL cannot modify (reject set_config etc); transaction-local and pool reset; test concurrent users. RLS/view ownership and permissions must be tested on actual PG version; no unverified fallback.
4. Protected salary/age/education metrics: enforce k≥5 distinct persons before releasing each group to LLM. No raw birth dates, salary, identifying IDs; no `fio`, `email`, `tab_num` filters or output. For protected aggregations accept only audited templates with validated grouping and internal counts; reject unsupported HAVING/subquery/differencing shapes. Do not rely on LLM prompt or regex. `avg_sal` also protected; correct weighted calculation only if method justified. Count of groups/metadata cannot leak suppressed values. Minimum group alone does not prevent differencing; production requires additional query-history/rate or privacy controls, not claimed solved.
5. Collect DataScope for all query dependencies and history; exact if provable else conservative superset of effective grants used; unknown provenance → reject result. Check safe result before LLM, sanitize errors/logs, final response schema and scope checks at API. No raw tool events to browser.
6. Re-fetch current policy on read/open/export/sharing/history and before final publication. If policy version changes during run, abort publication (MVP); strict immediate revocation before each tool requires authoritative short-lived lease/introspection or cancellation channel — open design point, do not claim instantaneous revocation. Already viewed/downloaded data cannot be recalled.

## Права доступа аналитического агента

| Роль | Что агент может читать |
| --- | --- |
| HR | Численность, вакансии, найм, увольнения и текучесть в доступных подразделениях. Оклады, средние оклады, ФОТ и зарплатные вилки закрыты. |
| Руководитель | Показатели своего подразделения и его дочерних подразделений. Зарплатные агрегаты доступны только по отдельному разрешению. |
| Админ | Управляет ролями и доступами; доступа к HR-данным не получает. |
| Участник | Доступа к HR-данным не получает. |

Коды ролей: `HR`, `MANAGER`, `ADMIN`, `MEMBER`. Новому аккаунту назначается `MEMBER`; HR-доступ появляется только после назначения роли и нужных разрешений. Зарплатные агрегаты закрыты и требуют отдельного разрешения в пределах выданной области доступа и требований к защищённым метрикам из раздела Authorization algorithm.

Для предоставления доступа к отчёту требуется отдельное разрешение. Права владельца и получателя задаются списком доступа к отчёту. Анонимный доступ закрыт.

## Mandatory checks
IDOR for conversations/results/reports/runs; revoked grants; conflicting role scopes; prompt/SQL injection; restricted PII and k; stale policy; sharing across scopes even when hidden via filters; export authorization and CSV injection; logging redaction; pool isolation. See testing.md. Only synthetic case data in prototype. No production deployment until security review.
