# База данных

## 1. Владение и типы
App DB работает на PostgreSQL. API читает и записывает данные через EF Core, схему меняет Evolve. Между App DB и HR DB нет внешних ключей. Идентификаторы аккаунтов имеют тип UUID, HR `ou_id` имеет целочисленный тип. [Миграция V1](../../src/Infrastructure/Data/Migrations/V1__identity_access.sql) создаёт `user_accounts` и `refresh_sessions`; [V2](../../src/Infrastructure/Data/Migrations/V2__analytics_results_and_reports.sql) создаёт таблицы результатов и отчётов. Остальные строки таблицы описывают будущие этапы.

## 2. Application DB
| Таблица (владелец) | Поля (NN по умолчанию) | Ограничения/индексы |
|---|---|---|
| user_accounts (Identity) | id uuid PK, email, display_name, password_hash, role, status, created_at | unique `lower(email)`, состояние `active/disabled`, роль `user/admin` |
| refresh_sessions (Identity) | id, user_id FK, token_hash, expires_at, revoked_at?, replaced_by_session_id?, created_at | unique token_hash; index `(user_id,expires_at)`; rotation and replay revocation |
| roles (Access) | id, code, name | unique code |
| permissions (Access) | id, code | unique code |
| user_roles (Access) | id, user_id FK, role_id FK, all_orgs bool | unique(user_id,role_id); all_orgs только явный grant |
| role_permissions (Access) | role_id FK, permission_id FK | composite PK |
| role_data_permissions (Access) | id, role_id FK, source_key, allowed_columns jsonb, allowed_metrics jsonb, operation | unique(role_id,source_key,operation); catalog mapping agent |
| user_role_scopes (Access) | user_role_id FK, ou_id int, include_children bool | composite PK; no HR FK; пустой scope != all |
| access_policy_state (Access) | id singleton, version bigint | bump атомарно при любом изменении grants/roles/scopes; версия не заменяет проверку |
| conversations (Chat) | id, owner_id FK, title, created_at, updated_at, deleted_at? | index(owner_id,updated_at); soft delete |
| messages (Chat) | id, conversation_id FK, sequence_no bigint, role, content, client_message_id?, reply_to_id?, data_scope jsonb?, created_at | unique(conversation_id,sequence_no); partial unique(conversation_id,client_message_id) where not null; assistant provenance обязательна для data-bearing ответа |
| analytics_runs (Analytics) | id, user_message_id FK, conversation_id FK, user_id FK, policy_version, status, error_code?, started_at, finished_at?, version bigint | partial unique(conversation_id) where status in ('pending','running'); unique user_message_id для MVP без retries |
| analytics_results (Results) | id, run_id FK, assistant_message_id FK, owner_id FK, intent, data_scope jsonb, suggested_view jsonb?, created_at | unique run_id, assistant_message_id; immutable |
| result_datasets (Results) | id, result_id FK, dataset_key, name, columns jsonb, rows jsonb, executed_sql, truncated bool, execution_time_ms | unique(result_id,dataset_key); limits at ingress |
| reports (Reporting) | id, result_id FK, owner_id FK, title, description?, view_config jsonb, version bigint, created_at, updated_at | index(owner_id,updated_at); optimistic concurrency |
| report_access (Reporting) | report_id FK, user_id FK, permission, granted_by FK, granted_at | composite PK; index user_id; Viewer only MVP |
| audit_logs (Audit) | id, actor_id?, action, resource_id?, outcome, trace_id, created_at, safe_metadata jsonb | append-only; index(created_at), no raw SQL/question/rows |

`?` = nullable. IDs, state checks, maximum lengths and cascade behavior must be explicit in EF mapping. Message content stores final answer (not duplicated in result); `ResultDto.answer` projected from assistant_message_id. Scope persisted per answer and result; protected history included. Report only references dataset ID inside its result; validate in handler.

```mermaid
erDiagram
 USERS ||--o{ USER_ROLES : assigned
 ROLES ||--o{ USER_ROLES : role
 ROLES ||--o{ ROLE_PERMISSIONS : permits
 PERMISSIONS ||--o{ ROLE_PERMISSIONS : permission
 ROLES ||--o{ ROLE_DATA_PERMISSIONS : grants
 USER_ROLES ||--o{ USER_ROLE_SCOPES : scopes
 USERS ||--o{ CONVERSATIONS : owns
 CONVERSATIONS ||--o{ MESSAGES : contains
 MESSAGES ||--o| ANALYTICS_RUNS : starts
 ANALYTICS_RUNS ||--o| ANALYTICS_RESULTS : produces
 ANALYTICS_RESULTS ||--o{ RESULT_DATASETS : contains
 ANALYTICS_RESULTS ||--o{ REPORTS : reused_by
 USERS ||--o{ REPORTS : owns
 REPORTS ||--o{ REPORT_ACCESS : grants
 USERS ||--o{ REPORT_ACCESS : receives
```

## 3. HR Database (реальные поля стартового пакета)
| Объект | Ключи и важные поля | Grain/ограничение |
|---|---|---|
| d_org | ou_id PK, ou_code, ou_name, ou_lvl, ou_type, parent_ou_id, dt_beg, dt_end, is_actual | историческая запись подразделения |
| v_org_path | ou_id, shop_ou_id/shop_name, ent_ou_id/ent_name, div_ou_id/div_name | путь иерархии, учитываем дату и историю |
| d_emp | emp_id PK, tab_num, fio, sex, birth_dt, hire_dt, term_dt, term_reason_cd, edu_cd, city, email | PII, не выдавать individual rows |
| f_assign | asg_id PK, emp_id, ou_id, pos_id, grade_cd, emp_type, rate, salary, dt_beg, dt_end, is_actual | назначение, salary только защищённые агрегаты |
| f_move | mv_id PK, emp_id, mv_dt, mv_type, ou_from, ou_to, pos_from, pos_to, reason_cd | событие; обе стороны перевода учитываются политикой |
| f_hc_month | PK(rep_dt,ou_id,cat_cd,grade_cd,sex), hc, fte, avg_sal, hired_cnt, term_cnt, term_vol_cnt | месячный snapshot; не суммировать разные месяцы как численность |
| f_vacancy | vac_id PK, ou_id, pos_id, grade_cd, open_dt, close_dt, status, src, days_to_close | вакансия |
| справочники | d_ou_type,d_cat,d_grade,d_pos,d_term_reason,d_edu,d_mv_type,d_emp_type,d_vac_status,d_vac_src | allowlist |

Источник: `team/dataset/ddl_postgres.sql`. DDL создаёт базовые таблицы и view; существующий Agent ожидает schema analytics + ViewsOnly. Подготовить защищённые views/functions и ограниченные DB credentials. Не копировать PII в App DB. Не использовать обычное owner-view как доказательство RLS: проверять effective privileges и view security_invoker, где доступно; restricted role без BYPASSRLS. См. security.md.

Метрики: HC = SUM(hc) на rep_dt, по умолчанию 2026-11-30 для синтетики; FTE SUM(fte); ССЧ AVG месячных SUM(hc); текучесть добровольные увольнения/ССЧ×100; средний оклад AVG(salary) активных назначений на дату, k≥5 distinct employees; фонд SUM(salary*rate), без премий; закрытие вакансий CLOSED по close_dt. Не усреднять avg_sal без корректных весов. REPAIR = ou_type; ТМК реорганизация 01.07.2024; одноимённые подразделения уточнять. Полная методика — исходный §6–9, не заменять догадками.

## 4. Retention и транзакции
Start: атомарно message + run; completion: answer + result/datasets + terminal status; sharing: ACL + audit. Удаление диалога soft-delete, история скрывается, снимок сохраняется пока есть отчёт. GC результатов только при отсутствии живого диалога и отчётов; FK не должны cascade-удалять используемый snapshot. TTL проекта: access 15 мин, refresh 7 дней, audit 90 дней — предложения, не требования кейса. Данные в браузере только in-memory; на logout очистить query cache. Backup/restore и retention для production согласовать.
