# Metron — инструкции для Codex + Figma MCP

## Установка
1. Фронтенд расположен в `src/HrAssistant.Web/`. Для запуска и сборки используй [команды из README репозитория](../../README.md#локальный-запуск).
2. В Codex app: Plugins → Figma → Install → Allow access. Или для CLI: `codex mcp add figma --url https://mcp.figma.com/mcp`, авторизуйся в Figma по запросу. Если сервер уже подключён, не добавляй второй.
3. Запусти новую сессию Codex из корня репозитория или из `src/HrAssistant.Web/`. Корневой `AGENTS.md` направляет задачи по фронтенду к [локальным правилам](AGENTS.md). Для меняемых папок прочитай применимые вложенные правила и гайды из `docs/web/`.
4. `tokens.css` и `chart-tokens.css` подключены один раз в `src/app/styles/index.css`. При работе с макетами сверяй значения с Figma.

## Первый промпт
Прочитай `src/HrAssistant.Web/AGENTS.md` и гайды из `docs/web/`. Проверь применимые локальные `AGENTS.md`. Изучи текущий репозиторий и через Figma MCP прочитай библиотеку компонентов, переменные и точные фреймы из `docs/web/figma-mcp.md`. Составь дерево будущих файлов, карту переиспользования Figma → React, план этапов, список расхождений и недоступных ресурсов. На этом этапе не меняй код или Figma. После согласования реализуй по этапам, проверяя архитектуру, типы, тесты, сборку и соответствие макету.

## Документация
- [Codex AGENTS.md](https://developers.openai.com/codex/guides/agents-md)
- [Figma MCP — установка](https://developers.figma.com/docs/figma-mcp-server/remote-server-installation/)
- [Figma MCP — правила](https://developers.figma.com/docs/figma-mcp-server/add-custom-rules/)
- [FSD](https://feature-sliced.design/docs/reference/layers)
- [Recharts](https://recharts.github.io/)
