# Запуск coding agents
Открыть корень существующего репозитория после merge scaffold. Промпты для Codex/других coding agents:

**Dev 1:** Работай только над Web по AGENTS.md и вложенным правилам, team-plan/roadmap/frontend progress. Реализуй первый незавершённый срез по Figma и контрактам, тесты и progress. API не меняй.

**Dev 2:** Работай над Identity & Access, scoped grants и тестами по security.md. Согласуй общие DTO/миграции с Dev 3; не меняй агент или Web. Обновляй access progress.

**Dev 3:** Владелец API/интеграции/контрактов. Реализуй вертикальный сценарий от StartRun до ResultDto, затем reports/sharing. Используй fake agent только в тестах; координируй migrations, обнови backend progress и contract-changes.

**Dev 4:** Работай с существующей библиотекой агента, не создавай новую. Реализуй AccessContext, безопасную схему, enforcement, privacy, provenance и контракт, тесты 32 запросов. Обнови agent progress. Не меняй публичный API без Dev 3.

Для продолжения повторить промпт потока. Никаких push/deploy без разрешения. Не утверждать успех без проверок.
