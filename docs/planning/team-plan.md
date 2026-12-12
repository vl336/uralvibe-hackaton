# План команды: 4 разработчика

## Кто за что отвечает
| Dev | Зона и файлы | Что сдаёт |
|---|---|---|
| 1 — Frontend | `src/HrAssistant.Web/`, frontend progress | Auth UI, чат SSE, результаты и readonly SQL, локальные фильтры, отчёты/sharing, error/empty/truncated states; Figma handoff |
| 2 — Backend Identity / Security | Domain/Identity, Application Auth/AccessControl/Users, Infrastructure/Identity + identity mappings, admin endpoints | JWT/refresh, RBAC+scoped grants, AccessContextProvider, DataAccessPolicy, admin assignment, authorization tests |
| 3 — Backend Application / Integration | Domain Conversations/Analytics/Reporting, Application corresponding Features, API chat/report, persistence, agent HTTP client, Contracts, deploy | CQRS handlers/behaviors, DB schema/migrations coordination, history builder, SSE orchestration, reports + ACL + export, integration |
| 4 — Agent / HR data | existing AnalyticsAgent, Agent.Host, agent tests, HR schema/security and semantic layer | secure Text-to-SQL, source-grant enforcement before aggregation, protected metrics, provenance, datasets/SQL/chart, quality eval |

Dev 3 — integration/contract owner (changes with affected developers), Dev 2 — security sign-off, Dev 4 — secure SQL sign-off, Dev 1 — UI acceptance. This allocation is a proposal; Dev 3 is heavy, Dev 2 may take sharing policy/tests, Dev 4 can prepare HR fixtures; split further if needed.

## Milestones (24-hour hackathon, relative priorities not guarantees)
| Stage | Deliverable | Dependencies |
|---|---|---|
| M0 / contract freeze | IDs, DTOs, SSE events, synthetic test fixture, paths, package versions; solution skeleton | all 4 agree |
| M1 / independent vertical slices | UI against mocks; identity/grants; App DB and chat with fake agent; real agent authorized schema + SELECT | M0 |
| M2 / integration | real API→Agent SSE→persisted ResultDto→chart/table; login + two scopes | M1, secure execution |
| M3 / reports | filter, save, reopen, share, revoke, export; no LLM on report operations | M2 snapshot, Dev 2 policy |
| M4 / hardening | 32-case benchmark, forbidden SQL/PII/scope, IDOR, stale permissions, cancellation, deployment, defense artifacts | M2/M3 |

## Demo script for all four
1. Admin assigns Manager to scope A, another to B; Dev 2 shows AccessContext grants not from browser.
2. Dev 1 asks "Покажи численность ТМК" then "за 2025 год по месяцам"; Dev 3 shows stored history and runId in trace.
3. Dev 4 shows schema → SQL (rep_dt, ou_id, hc) → restricted DB execution → safe dataset; no raw PII. Compare one value with SQL result.
4. Dev 1 filters dataset locally, saves report; Dev 3 shows same resultId and new ViewConfig, no agent request.
5. Share within authorized scope, deny recipient with narrower/different scope, revoke and verify 403/404. Attempt forbidden salary small group and mutation; blocked.
6. Show measured correctness, actual latency, unresolved limitations, AI usage log.

## Handoff rules
Dev 3 publishes shared contract version and test fixtures first. Dev 2 delivers `IAccessContextProvider`, `IDataAccessPolicy` and policy epoch semantics. Dev 4 implements matching source catalog and `AgentResponse`; Dev 1 binds to public ResultDto, never agent internals. Joint acceptance of exact error codes and SSE terminal states. No one rewrites shared contracts without agreement.
