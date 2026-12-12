# Metron — инструкции для Codex + Figma MCP

## Установка
1. Распакуй комплект в **корень существующего frontend** (в монорепозитории — папку frontend, если она существует). Не создавай второй проект. Объедини с существующими AGENTS.md и CSS, не перезаписывай их вслепую. Локальные AGENTS.md добавляй только к используемым директориям, не создавай пустые бизнес-слои.
2. В Codex app: Plugins → Figma → Install → Allow access. Или для CLI: `codex mcp add figma --url https://mcp.figma.com/mcp`, авторизуйся в Figma по запросу. Если сервер уже подключён, не добавляй второй.
3. Запусти новую сессию Codex из корня репозитория или из `web/`. Корневой `AGENTS.md` направляет задачи по фронтенду к `web/AGENTS.md`. Для меняемых папок прочитай применимые вложенные правила, а для темы задачи — гайды из `docs/web/`.
4. Подключи tokens.css и chart-tokens.css один раз в общей точке стилей; сверяй с Figma и существующим кодом. Это стартовые ресурсы, не готовое приложение.

## Первый промпт
Прочитай `web/AGENTS.md` и гайды из `docs/web/`. Проверь применимые локальные `AGENTS.md`. Изучи текущий репозиторий и через Figma MCP прочитай библиотеку компонентов, переменные и точные фреймы из `docs/web/figma-mcp.md`. Составь дерево будущих файлов, карту переиспользования Figma → React, план этапов, список расхождений и недоступных ресурсов. На этом этапе не меняй код или Figma. Не создавай второй проект. После согласования реализуй по этапам, проверяя архитектуру, типы, тесты, сборку и соответствие макету.

## Документация
- [Codex AGENTS.md](https://developers.openai.com/codex/guides/agents-md)
- [Figma MCP — установка](https://developers.figma.com/docs/figma-mcp-server/remote-server-installation/)
- [Figma MCP — правила](https://developers.figma.com/docs/figma-mcp-server/add-custom-rules/)
- [FSD](https://feature-sliced.design/docs/reference/layers)
- [Recharts](https://recharts.github.io/)
