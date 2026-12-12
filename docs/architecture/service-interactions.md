# Схема взаимодействия — для разбора командой

Жёлтые — сервисы/модули, синие — контракты, зелёные — хранилища. API и Access Control — модули одного процесса. Dev 1–4 — предлагаемые владельцы.

## 1. Карта сервисов и контрактов
```mermaid
flowchart LR
  FE["Dev 1 · Frontend<br/>React · Chat · Table · Reports"]
  FAPI["REST POST /messages<br/>conversationId — диалог<br/>content — новый вопрос<br/>clientMessageId — идемпотентность<br/>Bearer JWT — идентификация"]
  API["Dev 3 · Application API<br/>MediatR · FluentValidation<br/>StartRun / CompleteRun / Reports"]
  AC["Dev 2 · Access Control<br/>JWT → userId<br/>role assignments → effective grants"]
  H["History Builder<br/>previous permitted Q/A pairs<br/>historyDataScope — область истории"]
  ADB[("Application DB<br/>users · roles · messages · runs<br/>results · reports · report_access")]
  C["Private HTTP / SSE<br/>AgentRequest: runId, question, history<br/>accessContext — grants + policyVersion<br/>historyDataScope — provenance истории"]
  AG["Dev 4 · Agent Host / AnalyticsAgent<br/>AgentCore · ToolRunner · Semantic Layer"]
  LC["LLM request: system + history + question + tools<br/>LLM response: tool calls / answer / chart<br/>Tool result: authorized schema / safe rows"]
  LLM["LLM Provider"]
  SEC["Secure Data Access<br/>authorized schema → SQL AST<br/>scope BEFORE aggregation → PrivacyGuard"]
  QC["Read-only SQL<br/>source / columns / org scope enforced<br/>DB returns typed columns + rows"]
  HR[("HR DB<br/>d_org · f_hc_month · f_assign<br/>f_move · f_vacancy · protected views")]
  R["AgentResponse · completed<br/>answer, intent, datasets + executedSql<br/>visualization, dataScope (trusted provenance)"]
  PUB["Public SSE: run_started / stage_changed<br/>completed: resultId + messageId<br/>GET result: rows / columns / chart / SQL"]
  REPORT["Report / Sharing<br/>resultId + viewConfig + title<br/>recipientId + permission viewer<br/>recheck ACL and full dataScope"]
  FE --> FAPI --> API
  API --> AC --> ADB
  API --> H --> ADB
  API -->|message + run| ADB
  AC -->|AccessContext| API
  H -->|History + provenance| API
  API --> C --> AG
  AG <--> LC <--> LLM
  AG --> SEC --> QC <--> HR
  SEC -->|safe rows and scope| AG
  AG --> R --> API
  API -->|atomic save result| ADB
  API --> PUB --> FE
  FE --> REPORT --> API
  REPORT --> AC
  classDef svc fill:#fff3a6,stroke:#b6a24d,color:#222
  classDef contract fill:#d6e5ff,stroke:#7295d0,color:#222
  classDef db fill:#d9eedc,stroke:#71a17a,color:#222
  class FE,API,AC,H,AG,LLM,SEC,REPORT svc
  class FAPI,C,LC,QC,R,PUB contract
  class ADB,HR db
```

## 2. Жизненный цикл аналитического запроса
```mermaid
sequenceDiagram
  actor U as User
  participant F as Dev1 Web
  participant B as Dev3 API / MediatR
  participant P as Dev2 AccessControl
  participant D as App DB
  participant A as Dev4 Agent
  participant L as LLM
  participant H as HR DB
  U->>F: Новый вопрос
  F->>B: POST messages(content, clientMessageId), JWT
  B->>B: Authenticate, validate command, own conversation
  B->>P: Resolve current userId grants
  P->>D: Read assignments, sources, scopes, epoch
  D-->>P: Current policy
  P-->>B: AccessContext
  B->>D: Read previous completed turns, scopes
  D-->>B: Messages + provenance
  B->>B: HistoryBuilder filters permissions, token budget
  B->>D: Transaction 1: message + run
  B-->>F: SSE run_started(runId,messageId)
  B->>A: AgentRequest(question,history,grants,historyDataScope)
  Note over A: Per-run context, system prompt, semantic layer, tools
  A->>L: Messages + tool definitions
  loop Bounded tool rounds
    L-->>A: ToolCall
    alt get_schema
      A->>H: Get allowed source metadata
      H-->>A: Schema
      A->>L: Authorized schema + semantic descriptions
    else query_analytics
      A->>A: AST, policy, scope before aggregate
      A->>H: Restricted SELECT
      H-->>A: Query rows
      A->>A: PrivacyGuard + provenance
      A->>L: Safe tool result
    else clarification
      A->>A: Build question, preserve relevant scope
    end
    A-->>B: Safe stage signal
    B-->>F: stage_changed
  end
  L-->>A: Final answer / chart proposal if needed
  A-->>B: completed payload or sanitized error
  B->>P: Recheck policy epoch and full DataScope
  alt allowed and completed
    B->>D: Transaction 2: answer, result, datasets, run completed
    B-->>F: completed(resultId,messageId)
    F->>B: GET resultId
    B->>P: Recheck read permission
    B-->>F: ResultDto
  else clarification
    B->>D: Save permitted clarification + terminal status
    B-->>F: clarification(messageId,question)
  else denied / error / cancelled
    B->>D: Terminal state, no unsafe result
    B-->>F: error / cancelled
  end
```

## 3. Сохранение и sharing
```mermaid
sequenceDiagram
  actor O as Owner
  participant F as Frontend
  participant B as Report/Result Service
  participant P as Access Control
  participant D as App DB
  actor V as Viewer
  O->>F: Filter, sort, select chart locally
  Note over F: No agent call; original rows immutable
  F->>B: POST reports(resultId,title,viewConfig)
  B->>P: Verify result owner and full scope
  B->>D: INSERT report referencing existing result
  B-->>F: reportId, version
  F->>B: POST reports/id/access(userId,viewer)
  B->>P: Owner + share permission + recipient scope
  alt both cover entire snapshot
    B->>D: INSERT report_access + audit
    B-->>F: Granted
    V->>B: GET report then GET result
    B->>P: Current ACL + grants
    B-->>V: Snapshot + viewConfig if permitted
  else scope incompatible
    B-->>F: 403
  end
  O->>B: DELETE access/userId
  B->>D: Revoke ACL + audit
  V->>B: GET result
  B-->>V: 403/404 if no other valid grant
```

## 4. Обогащение запроса
| Поле | Источник | Кто добавляет | Где используется |
|---|---|---|---|
| content, conversationId, clientMessageId | UI | Web | API |
| userId | validated JWT | Auth | API/Agent |
| grants, policyVersion | App DB | AccessControl | Agent runtime, not LLM authority |
| history, historyDataScope | previous messages + provenance | HistoryBuilder | Agent/LLM (only safe content) |
| runId | App DB | StartRun handler | trace / all contracts |
| system prompt, semantic rules, tools | Agent code/config | AgentCore | LLM |
| authorized schema | HR metadata + policy | GetSchemaTool | LLM |
| SQL | LLM tool call | LLM | Validator/Executor |
| rows, columns, executedSql, provenance | restricted HR query | Executor/PrivacyGuard | Agent, then API |
| answer, chart proposal | safe data | LLM | API after validation |
| resultId, datasetId | persisted result | CompleteRun handler | Web |
| viewConfig | local filters / chart | Web | ReportService |
| reportId, ACL | App DB | Report/Sharing | API/Web |

**Key boundaries:** no frontend role claims, no raw tool data in public SSE, no SQL execution from UI, no agent on reports. Each saved result rechecked at reads and sharing. See contracts.md for precise field types and errors.
