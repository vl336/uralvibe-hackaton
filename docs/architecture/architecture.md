# Архитектура

## Контейнеры и зависимости
```mermaid
flowchart LR
  Web[React Web] <-->|REST + SSE| Api[ASP.NET Core API]
  Api --> App[(Application DB)]
  Api <-->|Private HTTP + SSE| Host[Agent Host]
  Host --> Agent[AnalyticsAgent library]
  Agent <-->|Tool calling| LLM[LLM provider]
  Agent -->|Read-only| HR[(HR DB)]
```
Web не знает адреса Agent/HR DB. API владеет пользователями, историей, ролями, запусками, результатами и отчётами. Agent stateless, хранит лишь per-run контекст, семантику в конфигурации. Две базы могут жить на одном PostgreSQL, но имеют отдельные credentials; агент не читает App DB.

```mermaid
flowchart TD
  Api --> Application
  Api --> Infrastructure
  Application --> Domain
  Application --> Contracts
  Infrastructure --> Application
  Infrastructure --> Domain
  Infrastructure --> Contracts
  AgentHost --> AnalyticsAgent
  AnalyticsAgent --> Contracts
```
Стрелки — ProjectReference. Domain не зависит от EF, HTTP, MediatR или FluentValidation. Contracts содержит только транспортные DTO, не доменные объекты. Infrastructure реализует порты Application. API — composition root. Agent не зависит от Application/Domain API. Agent Host регистрирует библиотеку через существующий `AddAnalyticsAgent(agentConfig,llmConfig,databaseConfig,...)`, добавляет контроллеры из сборки и service auth.

## Backend
- DDD bounded contexts Identity & Access, Conversations, Analytics, Reporting. CQRS в одном App DB, без event sourcing; Vertical Slice: `Features/<Context>/<UseCase>/{Command|Query, Handler, Validator, Response}`.
- Pipeline: authentication middleware → controller → ISender → logging/performance/validation behaviors → handler → authorization + domain → repository → UnitOfWork. FluentValidation — только форма; правила доступа в policies, инварианты в Domain. Query читает DTO через read repository/AsNoTracking.
- StartRunCommand сохраняет message+run короткой транзакцией; возвращает PreparedRun (внутренний, не HTTP DTO). AnalyticsStreamService вызвает AgentClient, пропускает только safe progress. CompleteRunCommand проверяет актуальные права и сохраняет ответ, result/datasets, terminal status атомарно; только после commit SSE completed. Fail/Cancel — отдельные команды.
- Никакой общей transaction behavior для длительного SSE. CancellationToken до DB и HttpClient; терминальный статус при disconnect — отдельный короткий scope/token. Stale running после рестарта маркируется Failed; без автоматического повторного SQL. Уникальность clientMessageId и активного run на conversation — DB constraints.
- Report aggregate владеет ACL и ViewConfig; Result immutable. Не копируем таблицу из браузера, сохраняем `resultId + viewConfig`.

## Агент: текущий код и изменения
| Сейчас (архив) | Целевое изменение |
|---|---|
| `StreamAnalyticsRequest(Question,History)` | `AgentRequest` с runId, accessContext и scope истории |
| `AgentCore.CreateMessages` system + pairs + question | Добавить семантику, ограничение токенов, не дублировать question |
| `ToolExecutionContext.Schema` | Доверенный immutable AccessContext + per-run provenance |
| `ToolRegistry` скрывает context от LLM; query доступен после schema | Сохранить; проверять каждый вызов |
| `GetSchemaTool`, `SqlQueryValidator`, `SqlQueryExecutor` | Авторизованная схема, enforcing policy до агрегации, PrivacyGuard |
| `QueryDataSet(Name,Columns,Rows,Truncated)` | Ключ набора, типы, SQL, provenance, структурированный chart |
| `AiAgentResult(Answer,NeedsClarification,Model,DataSets)` | Status, scope, intent, visualization; контракт согласовать |
| `AgentSseStream` транслирует text_delta | Не транслировать raw deltas наружу; финальный проверенный текст |
| Singleton регистрации | Ни одного mutable user/run поля singleton; context на запуск |
| `AllowedSchemas=[analytics]`, `ViewsOnly=true` | DDL пакета создаёт public tables; подготовить restricted views в analytics, не отключать защиту для удобства |
| OpenAI SDK, default gpt-5.2 | GigaChat adapter или обоснование альтернативы; проверить совместимость tool calling |

## Deployment
Docker Compose: reverse proxy с HTTPS (SSE buffering off), Web, Api, Agent Host, PostgreSQL; наружу только proxy. App DB read/write user, HR restricted read-only user; миграции App DB запускаются отдельным шагом. Секреты через окружение/secret store. LLM доступен только агенту. Health/readiness без выдачи секретов. Без Redis, очереди, S3, Kubernetes в MVP.

Подробные последовательности — [service-interactions](service-interactions.md); security boundary — [security](security.md).
