# ADR index — proposed
| ADR | Decision | Trade-off |
|---|---|---|
| 001 | modular ASP.NET backend + isolated Agent Host | independent agent, avoid many microservices |
| 002 | DDD + CQRS + MediatR + FluentValidation | clear use cases, one DB |
| 003 | REST + SSE; short start/complete transactions | simple streaming, explicit reconnect handling |
| 004 | scoped grant tuples + DB enforcement + privacy guard | fail closed, limited query shapes |
| 005 | immutable snapshots JSONB + report ViewConfig + ACL | reproducible; full-scope sharing only |
| 006 | local filters, readonly SQL | no repeated LLM; cannot expand granularity |
| 007 | two logical PG databases, Docker Compose | minimal infra; no S3/Redis/queues until justified |

Status: design proposal v0.1. Record accepted/rejected/superseded and consequences with team review. Open issues in requirements/security.
