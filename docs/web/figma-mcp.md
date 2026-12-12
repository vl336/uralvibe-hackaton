# Codex + Figma MCP: design-to-code

## Обязательный порядок
- Изучить существующий React-код, компоненты, стили и правила архитектуры; найти совпадающие реализации до создания новых.
- Для точного node ID вызвать `get_design_context`. Если ответ большой/обрезан — `get_metadata`, затем читать небольшие узлы по отдельности. Не запрашивать весь огромный файл.
- Вызвать `get_screenshot` для целевого состояния. Для цветов, размеров и типографики запросить `get_variable_defs`; сравнить значения Paper/White, использовать существующие CSS-токены. Если режимы не возвращаются полностью — проверить соответствующие фреймы, отметить недоступные значения.
- Если доступен `get_code_connect_map`, проверить связь Figma с существующими React-компонентами. Code Connect — опционально; при отсутствии сопоставить вручную. Не публиковать mappings без запроса.
- После контекста и скриншота скачать нужные исходные SVG/PNG через доступный MCP asset workflow. Сохранить в `shared/assets` или у владельца; не использовать временные ссылки в production. Не генерировать изображения взамен оригиналов.
- Составить карту Figma component/variant → существующий React component/props → путь к файлу. Variables → CSS custom properties; modes → один компонент, разные темы. Auto Layout → flex/grid. Не вставлять весь экран картинкой.
- Перевести пример React/Tailwind от MCP в соглашения проекта. Не импортировать сгенерированный экран целиком; не создавать гигантский TSX. Не добавлять Tailwind только потому, что его вернул MCP.
- Реализовать узел небольшими модулями. Проверить локальный UI в браузере (если доступен), сопоставить скриншоты с Figma в обеих темах, проверить состояния, keyboard, overflow. При отсутствии инструмента явно отметить непроверенное.
- MCP использовать только для чтения и получения ресурсов. Не менять Figma, не запускать use_figma, генерацию изображений/векторов и capture-to-Figma без явного запроса. Не расходовать Figma AI-кредиты.

## Актуальные ссылки Metron
Все узлы находятся в одном файле `https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled`. Ниже ранее использованные ссылки; проверить наличие и название узла перед реализацией.

| Узел | Ссылка |
|---|---|
| Библиотека компонентов | [Открыть](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=13-300) |
| Data Visualization | [Открыть](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=60-3621) |
| Главная Paper | [Открыть](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=9-259) |
| Главная White | [Открыть](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=9-409) |
| Регистрация Paper | [Открыть](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=16-667) |
| Регистрация White | [Открыть](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=16-737) |
| Workspace — только SQL и таблица | [Открыть](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=26-1358) |
| Workspace — Paper, чат и параметры | [Открыть](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=26-1541) |
| Workspace — White, чат и параметры | [Открыть](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=26-1824) |
| Workspace — история | [Открыть](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=30-2329) |
| Workspace — глобальное меню | [Открыть](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=33-2205) |
| Workspace — настройка столбцов | [Открыть](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=37-2691) |
| Workspace — чат без параметров | [Открыть](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=46-2976) |
| Workspace — меню чата | [Открыть](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=48-3196) |

## Источники
- https://developers.figma.com/docs/figma-mcp-server/add-custom-rules/
- https://developers.figma.com/docs/figma-mcp-server/tools-and-prompts/
- https://developers.figma.com/docs/figma-mcp-server/code-connect-integration/
