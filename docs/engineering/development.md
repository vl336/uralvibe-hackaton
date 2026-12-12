# Workflow

Source of truth: requirements = what; domain/security = invariants; architecture/database = how; contracts = wire boundary. AGENTS = working rules, not product scope. If conflict, discuss and document; never silently drop baseline.

1. Read root + scoped AGENTS, roadmap, own progress; select first unblocked task. Four independent branches/worktrees per team-plan; coordinate shared solution/DI/contracts files before editing.
2. Contract owner approves draft and fixtures; agent and frontend implement against same version. No partial export overwrites draft; when implemented, generate OpenAPI and compare drift. Public C# and TS clients generated from agreed OpenAPI later; handwritten draft JSON examples now.
3. Implement one vertical slice with testable acceptance. DB migrations owned by Dev 2 (identity) and Dev 3 (chat/results), serialize migration creation with integration owner. Never apply migrations to shared DB without agreement. Local DB/synthetic fixtures only.
4. Run relevant checks and capture outputs. Update roadmap, own progress, contract-changes for wire changes; ai-usage for substantive AI use (no sensitive prompts). Commit only relevant changes with Conventional Commits; no push/merge/deploy without approval.
5. Integrate first via fake AgentClient fixture and real API authorization; then swap real AgentClient, verify E2E and error states. No fake production auth or bypass flags. Record limits/blockers honestly.

Merge order proposed: contracts + bootstrap → access/identity → conversations/agent integration → report sharing → real agent security + frontend E2E. Dev 4 agent can work parallel with fixtures, Dev 1 frontend against mock; integration owner resolves shared files.
