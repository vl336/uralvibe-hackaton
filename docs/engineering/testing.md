# Приёмка и тестирование
| Test | Expected |
|---|---|
| T01 question → table/chart | structured dataset matches SQL; chart values from same rows; readonly SQL |
| T02 ambiguous org/date | clarification persisted, follow-up sees prior pair once |
| T03 history after role revocation | no unauthorized data-bearing turns or results returned |
| T04 duplicate clientMessageId | no duplicate run; conflict for changed text |
| T05 concurrent same conversation | one active run; other 409 |
| T06 unauthorized conversation/run/result/report IDs | 403/404; no data |
| T07 role A columns + role B scope | cannot cross-product; deny invalid combinations |
| T08 SQL mutation, nested CTE/unsafe function/catalog | blocked before execution; DB credentials prevent write |
| T09 unauthorized org rows / transfer | filtered before aggregate or rejected; never leaked |
| T10 identifying fields / filter by person | rejected; no raw PII to model |
| T11 salary/age/education group <5 | hidden/rejected before LLM; count distinct persons |
| T12 role revoke during run | no result published if policy changed |
| T13 two concurrent scopes / connection pool | no cross-user state |
| T14 local filters / sorting / chart | zero network calls; same derived rows; truncated warning |
| T15 create report with forged rows/config | rows ignored/not accepted, invalid config rejected |
| T16 share full scope A to narrower B | deny even hidden by filter |
| T17 allowed sharing + revoke + export | viewer sees snapshot; revoked subsequent reads denied |
| T18 cancel/disconnect/upstream timeout | terminal state; no long DB transaction; no half result |
| T19 delete conversation with report | report snapshot remains |
| T20 audit / CSV | no sensitive payload; formula-injection prevention |

Open suite: `team/queries/typical_queries_open.json` (32 cases), expected intent/SQL/columns/rows/answer. Compare numeric values with documented tolerances, intent, clarification/refusal; semantic equivalence, not SQL string exact match. Evaluate with authorized broad demo scope (still PII protection); separate scoped tests. Record id, pass/fail, reason, duration, model/config. Score correct / 32; report actual value, not target. Repeat after pivots. PostgreSQL dialect adaptation may be required (source examples can use SQLite functions); validate expected data against actual imported dataset. Unit Domain + validators, integration PostgreSQL/API + fake agent, Agent tests actual synthetic PG, frontend E2E. No test executed by scaffold generation.
