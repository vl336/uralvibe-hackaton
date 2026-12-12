# Документация Metron

## Текущее состояние

- [Карта проектов и зависимости](../ARCHITECTURE.md)
- [Локальный запуск](../README.md#локальный-запуск)
- [План фронтенда и границы FSD](web/architecture.md)
- [Текущий HTTP/SSE-контракт](web/integration.md)
- [Каталог отчётов и избранное](engineering/report-catalog.md)
- [Использование ассистента и оценка ответов](engineering/usage-dashboard.md)
- [Оценка агента на открытом наборе](engineering/evaluations.md)
- [Правила репозитория](../AGENTS.md) и [правила фронтенда](../src/Web/AGENTS.md)

## В разработке

- [Отчёты: модель, API, план разработки и промпт для бэкенда](report.md)

## Исходный план

Материалы из `metron_repo_scaffold.zip` отражают исходный план и статус на момент упаковки. В исходном плане предусмотрен отдельный Agent Host. В текущей реализации API вызывает библиотеку `AnalyticsAgent` в одном процессе.

Начните со [стартового пакета](start.md).

| Раздел | Содержание |
| --- | --- |
| [Продукт](product/) | [Требования](product/requirements.md), [домен](product/domain.md), [источники](product/sources.md). |
| [Архитектура](architecture/) | [Проекты и зависимости](architecture/architecture.md), [взаимодействия](architecture/service-interactions.md), [БД](architecture/database.md), [безопасность](architecture/security.md), [ADR](architecture/adr/README.md). |
| [Контракты](contracts/) | [Черновик API v0.1](contracts/contracts.md) и [журнал изменений](contracts/contract-changes.md). |
| [Разработка](engineering/) | [Рабочий процесс](engineering/development.md), [кодстайл](engineering/code-style.md), [наблюдаемость](engineering/observability.md), [приёмка и тестирование](engineering/testing.md), [журнал применения ИИ](engineering/ai-usage.md), [запуск агентов](engineering/agent-start.md). |
| [Планирование](planning/) | [Дорожная карта](planning/roadmap.md) и [план команды](planning/team-plan.md). |
| [Прогресс](progress/) | Исходные записи по [фронтенду](progress/frontend.md), [API](progress/backend.md), [доступу](progress/access.md) и [аналитическому агенту](progress/agent.md). |
| [Правила из архива](agent-guidance/) | Исторические версии `AGENTS.md` с именами по областям работы. |
