# Metron — стартовый пакет разработки (v0.1)

Статус: **проектный каркас**, не готовое приложение. Распакуйте в отдельный каталог, сравните с текущим репозиторием и перенесите в новую ветку. Не заменяйте существующий агент и README/AGENTS без ревью. Архив не содержит исходников агента, датасета, секретов, `.git`, bin/obj или фиктивных csproj. Пустые каталоги содержат `.gitkeep`; после появления кода удалите соответствующий маркер.

## С чего начать
1. Все: [требования](product/requirements.md), [архитектура](architecture/architecture.md), [контракты](contracts/contracts.md), [схема взаимодействия](architecture/service-interactions.md).
2. Разработчики: [распределение задач](planning/team-plan.md), [порядок работы](engineering/development.md), [кодстайл](engineering/code-style.md), корневой `AGENTS.md` и вложенные инструкции.
3. Сверить реальные пути существующего агента; если он уже в другом каталоге, не создавать второй экземпляр. Выбрать и зафиксировать физический layout перед созданием solution. Существующую библиотеку подключить к новому Host, не переписывать.
4. Согласовать draft контракта, создать solution/projects, добавить NuGet и frontend dependencies, зафиксировать версии, затем реализовать вертикальные срезы. Команды сборки появятся после создания проектов; пока их запуск не является проверкой готовности.

## Карта документов
- [База данных](architecture/database.md), [домен и инварианты](product/domain.md), [безопасность](architecture/security.md).
- [ADR](architecture/adr/README.md), [наблюдаемость](engineering/observability.md), [приёмка](engineering/testing.md), [источники](product/sources.md).
- [Запуск coding agents](engineering/agent-start.md), [roadmap](planning/roadmap.md), [журнал контрактов](contracts/contract-changes.md), [журнал ИИ](engineering/ai-usage.md).

Внешняя схема ЕВРАЗ и исходный агент остаются в текущем репозитории/стартовом пакете. Все новые DTO и таблицы App DB — предложения команды, не описание уже работающего API.
