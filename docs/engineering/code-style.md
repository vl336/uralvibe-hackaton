# Кодстайл

## C# / .NET
- .NET 10, nullable enabled, implicit usings, file-scoped namespaces; 4 spaces, LF, UTF-8, braces on new line and on every control block. PascalCase public types/methods/properties; camelCase parameters/locals, `_camelCase` private fields (existing agent uses camelCase private fields; preserve locally, no mass reformat). Interfaces `I`, async methods suffix Async unless MediatR handler override. One main public type per file.
- `sealed` by default, records for immutable DTO/VO, `required`/constructor guards for required state, no `null!` except justified ORM materialization. Explicit UTC DateTimeOffset/TimeProvider, use ct in IO, no sync-over-async, avoid fire-and-forget.
- Vertical slice with named command, handler, validator, response; constructor DI, no service locator. Controllers map request → command and return; never EF/LLM/domain logic in controller. FluentValidation for shape, not auth; use async ValidateAsync behavior; validators sequential for shared DbContext. Domain entities private setters and methods; no EF/HTTP/FluentValidation/MediatR in Domain. Cross-aggregate refs IDs.
- Repository per aggregate as needed, no generic CRUD framework; read projections AsNoTracking. Save once per use case, short transaction; never hold across agent stream. Parameterize DB access; agent SQL special security pipeline only. No raw dynamic SQL for App DB.
- HTTP DTOs separate from EF/domain. JSON camelCase, stable error codes, no exceptions with sensitive content. Logs structured, safe fields only. Config via options; secrets via environment, not settings tracked in git.
- Use dependency injection and interface ports; typed HttpClient; no duplicate agent library. Pin packages centrally once solution exists; MediatR version/license must be approved before installing. Do not change agent singleton lifetime blindly; per-run context local.

## React / TypeScript
- React, TS strict, Vite, Recharts; FSD `app → pages → widgets → features → entities → shared`; same-level cross-slice imports only via agreed public API, no upward imports. `index.ts` explicit reexports. Components PascalCase `.tsx`, hooks `use...`, utilities camelCase; CSS Modules co-located; tokens shared/styles. One UI component/file.
- TanStack Query for server state, local state for ViewConfig; no HR payload or tokens in localStorage. Access token memory, refresh cookie; clear cache on logout/identity change and denied reads. UI hides actions via capabilities but not security. No hardcoded business roles in UI.
- API calls in entity read/feature mutation modules; shared HTTP client + SSE parser; use AbortController. Parse streaming chunks and multiline data robustly. Handle loading/empty/error/success, disconnect, clarification, truncated result, denied permission. Chart reads structured dataset, never parse Markdown or execute model code. SQL viewer readonly.
- Frontend mock fixtures derived from agreed contract; never commit personal data. Format/lint/typecheck/test scripts once initialized. Figma Final/Handoff visual reference; adapt readonly SQL and reports deliberately; do not modify Figma without authorization.

## Example slice
`Features/Reports/ShareReport/ShareReportCommand.cs`, `ShareReportCommandHandler.cs`, `ShareReportCommandValidator.cs`. Handler checks current actor and recipient scope, calls `Report.ShareWith`, commits UoW. Unit test domain invariants, integration test API and DB constraints.

## Review checklist
No unrelated formatting; no secrets/PII; no silent API drift; tests for happy path + negative authorization + edge input; updated docs/roadmap/progress. After projects exist: `dotnet format --verify-no-changes`, `dotnet build`, `dotnet test`; frontend `pnpm lint`, `pnpm typecheck`, `pnpm test`, `pnpm build` (scripts to be configured). Not runnable in skeleton.
