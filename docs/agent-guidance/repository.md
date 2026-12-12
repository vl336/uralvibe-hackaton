# Project — Metron / HR Assistant

- Цель и scope: [requirements](../product/requirements.md); архитектура: [architecture](../architecture/architecture.md); инварианты: [domain](../product/domain.md); БД: [database](../architecture/database.md); границы: [contracts](../contracts/contracts.md).
- .NET 10, ASP.NET Core, MediatR + FluentValidation, DDD / Clean Architecture / CQRS, EF Core + PostgreSQL; React + TypeScript + Recharts. Agent — существующая отдельная библиотека с Host; API владеет состоянием.
- Начало работы: прочитай [workflow](../engineering/development.md), [team plan](../planning/team-plan.md), [roadmap](../planning/roadmap.md) и progress своего потока; затем вложенный AGENTS.md. Не перечитывай внешние репозитории без необходимости.
- Не меняй требования, права, контракт или зависимости молча. При споре фиксируй вопрос в progress; продолжай независимые задачи. Не выдавай draft за реализацию.
- Только синтетика; запрещено отправлять PII, токены, строки подключения, необработанные SQL-результаты в логи/LLM. Агент получает доверенный контекст только от API. Нет ручного SQL и публичных ссылок на отчёты.
- Не создавай второй агент, не перезаписывай существующие файлы, не вводи Redis/Kafka/S3/новый сервис без ADR. Соблюдай границы владения из team-plan; общие файлы меняет назначенный владелец после согласования.
- Один проверяемый этап за раз: тесты, миграции, контракт и progress. Не коммить `.env`, секреты, `bin/obj`, node_modules и пользовательские данные. Conventional Commits (`feat:`, `fix:`, `refactor:`, `test:`, `docs:`, `chore:`), локальные коммиты по завершении задачи; push/merge/rebase/deploy только с разрешения.
- Не утверждай, что тесты прошли, если не запускал. Укажи команды, результаты, блокеры и оставшиеся риски. Удаляй `.gitkeep` после появления содержимого.
