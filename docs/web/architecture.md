# Архитектура и код

Фронтенд Metron расположен в [src/Web](../../src/Web). На текущем этапе в проекте есть React/Vite, точка входа, стартовая страница и общие CSS-токены. План ниже задаёт размещение будущих сценариев, которые добавляются по мере реализации.

## Стек
- Текущий стек — React, TypeScript strict, Vite и pnpm. Команды запуска и сборки в [README](../../README.md#локальный-запуск).
- CSS Modules + CSS Variables; если уже есть Tailwind, сохранить единую систему стилей.
- По мере реализации подключать Recharts с совместимым `react-is`, Lucide React и React Router при нескольких маршрутах.
- При интеграции использовать Zod для валидации API. TanStack Query подключать, когда сценариям требуется управление серверными данными.
- Инструменты линтинга, проверки FSD и тестирования добавлять по задаче. Текущие проверки перечислены в [workflow.md](workflow.md).
- Не менять рабочую сборку, package manager и lockfile без причины; не добавлять Redux, Zustand, Next.js и лишние зависимости.

## FSD
- `app → pages → widgets → features → entities → shared`. Импорты только вниз, в любой нижележащий слой.
- Соседние слайсы одного слоя изолированы; взаимодействие координирует вышестоящий владелец через props/callbacks.
- `app` и `shared` не имеют бизнес-слайсов; их сегменты могут взаимодействовать без циклов.
- Исключение `@x` только для обоснованной связи entities; по умолчанию не использовать.
- Между слайсами — алиас `@/` и публичный `index.ts` с явными экспортами; внутри слайса — относительные импорты.
- Запрещены глубокие межслайсовые импорты, импорт собственного barrel, глобальные barrel-файлы слоёв, циклы. Правила действуют и для `import type`, динамических импортов и re-export.
- Pages-first: одноразовый код хранить в слайсе страницы; выделять widgets/features/entities при реальной необходимости. Не создавать пустые слои, слой `processes`, дубли или фиктивные абстракции.

## Слои
- `app` — entrypoint, App, роутер, подключение провайдеров, глобальные стили и layout. Без бизнес-логики.
- `pages` — маршруты, локальная модель и композиция экранов: home, login, registration, workspace, reports, report-detail, admin.
- `widgets` — самостоятельные крупные блоки: app-sidebar, query-workspace, conversation-panel. Блоки, используемые только в workspace, начинают жизнь в слайсе этой страницы.
- `features` — законченные пользовательские действия: ask-question, configure-result, save-report, share-report, auth. Выносить действие из страницы, когда оно переиспользуется или имеет самостоятельную ответственность.
- `entities` — предметные модели, инварианты, данные, небольшие представления: query-result, conversation, report, user. Не превращать каждый столбец БД или кнопку в entity.
- `shared` — универсальные UI-компоненты, графики, HTTP transport, форматы, токены, тема, конфигурация, ресурсы. Без HR/SQL/LLM-логики.

## Сегменты
- `ui/` — JSX, стили, props, DOM-события, визуальные состояния и хуки.
- `model/` — доменные типы, бизнес-валидация, состояние, reducer, селекторы, бизнес-хуки.
- `api/` — endpoint-функции, DTO, Zod-схемы ответа, DTO-мапперы, query keys, server-state hooks.
- `lib/` — целевые чистые функции и преобразования своего модуля; общие функции группировать по назначению, например `shared/lib/format-number/`.
- `config/` — константы, флаги, настройки владельца; общие env — в shared/config.
- `index.ts` — только публичные экспорты модуля; не `export *` без необходимости.
- Хуки распределять по назначению: UI → ui, бизнес-логика → model, запросы → api. Model не импортирует ui; api не импортирует компоненты.
- Не создавать глобальные свалки `components`, `hooks`, `types`, `utils`, `services`, `constants`. Ресурсы и тесты хранить у владельца.

## Component-per-folder
- Каждый самостоятельный React-компонент, включая страницы, виджеты, провайдеры, графики и дочерние блоки, имеет собственную kebab-case директорию, даже если в ней пока один TSX.
- В папке: `Component.tsx` (PascalCase), `Component.module.css`, `Component.test.tsx`, `Component.types.ts`, локальные UI-хуки — только нужные файлы. Простые props оставить в TSX; локальный index.ts необязателен.
- Несколько самостоятельных компонентов и их CSS в одной плоской папке запрещены. Дочерние компоненты — отдельные папки рядом или внутри родителя.
- Бизнес-логику и запросы хранить в сегментах владельца, а не в папке UI-компонента. Папка компонента не является бизнес-слайсом.
- App.tsx и страницы только собирают блоки. Не переносить монолит в гигантский хук; не объявлять компоненты внутри других компонентов.
- Делить по ответственности, не по числу строк: 150–200 строк — ревью, более 300 — декомпозиция или обоснование. Не выделять каждый div в отдельный компонент.

## Clean Code и состояние
- SRP, композиция, типизированные props, понятные имена (PascalCase компонентов, kebab-case папок, camelCase функций).
- UI не содержит fetch, URL endpoints, SQL-исполнение, LLM-логику или сложные преобразования данных.
- Локальное состояние у ближайшего владельца; общее состояние workspace координирует страница. Тема — shared, провайдер подключает app.
- Серверные данные имеют один источник истины; не копировать QueryResult в отдельные stores для таблицы, графика и текста.
- Без `any`, `@ts-ignore`, необоснованных assertions, отключения проверок, мёртвого кода, дублирующих моделей и токенов.
- Обрабатывать отмену, устаревшие ответы, двойную отправку; не смешивать результаты разных requestId. Скрытие чата сохраняет диалог.

## Карта проекта

Пути в дереве указаны относительно `src/Web/`. Дерево показывает планируемое размещение после выделения переиспользуемых модулей.

```text
src/
├── app/
│   ├── ui/app/App.tsx
│   ├── entrypoint/main.tsx
│   ├── providers/app-providers/AppProviders.tsx
│   ├── routes/router.tsx
│   └── styles/index.css
├── pages/
│   ├── home/ui/home-page/HomePage.tsx
│   ├── login/ui/login-page/LoginPage.tsx
│   ├── registration/ui/registration-page/RegistrationPage.tsx
│   ├── reports/ui/reports-page/ReportsPage.tsx
│   ├── report-detail/ui/report-detail-page/ReportDetailPage.tsx
│   ├── admin/ui/admin-page/AdminPage.tsx
│   └── workspace/
│       ├── ui/workspace-page/WorkspacePage.tsx
│       ├── model/use-workspace.ts
│       └── index.ts
├── widgets/
│   ├── app-sidebar/ui/app-sidebar/AppSidebar.tsx
│   ├── query-workspace/ui/query-workspace/QueryWorkspace.tsx
│   └── conversation-panel/ui/
│       ├── conversation-panel/ConversationPanel.tsx
│       ├── conversation-header/ConversationHeader.tsx
│       └── message-list/MessageList.tsx
├── features/
│   ├── ask-question/
│   │   ├── ui/question-composer/QuestionComposer.tsx
│   │   ├── model/use-question-form.ts
│   │   ├── api/ask-question.ts
│   │   └── index.ts
│   ├── configure-result/ui/
│   │   ├── parameters-panel/ParametersPanel.tsx
│   │   ├── conditions-form/ConditionsForm.tsx
│   │   ├── column-visibility/ColumnVisibility.tsx
│   │   └── result-view-selector/ResultViewSelector.tsx
│   ├── save-report/
│   ├── share-report/
│   ├── export-report/
│   ├── manage-access/
│   ├── switch-theme/
│   └── auth/
├── entities/
│   ├── query-result/
│   │   ├── model/query-result.ts
│   │   ├── ui/
│   │   │   ├── result-renderer/ResultRenderer.tsx
│   │   │   ├── result-table/
│   │   │   │   ├── ResultTable.tsx
│   │   │   │   ├── ResultTable.module.css
│   │   │   │   ├── ResultTable.test.tsx
│   │   │   │   └── use-table-scroll.ts
│   │   │   ├── result-chart/ResultChart.tsx
│   │   │   ├── result-text/ResultText.tsx
│   │   │   └── result-status/ResultStatus.tsx
│   │   ├── lib/map-chart-data.ts
│   │   └── index.ts
│   ├── conversation/
│   │   ├── model/conversation.ts
│   │   └── ui/message-bubble/MessageBubble.tsx
│   ├── report/
│   └── user/
└── shared/
    ├── ui/
    │   ├── button/Button.tsx
    │   ├── input/Input.tsx
    │   ├── select/Select.tsx
    │   ├── surface/Surface.tsx
    │   └── charts/
    │       ├── chart-renderer/ChartRenderer.tsx
    │       ├── horizontal-bar-chart/HorizontalBarChart.tsx
    │       ├── vertical-bar-chart/VerticalBarChart.tsx
    │       ├── line-chart/LineChart.tsx
    │       ├── area-chart/AreaChart.tsx
    │       ├── donut-chart/DonutChart.tsx
    │       ├── chart-tooltip/ChartTooltip.tsx
    │       ├── chart-legend/ChartLegend.tsx
    │       └── index.ts
    ├── api/client.ts
    ├── lib/format-number/format-number.ts
    ├── theme/theme-provider/ThemeProvider.tsx
    ├── styles/tokens.css, chart-tokens.css
    ├── assets/
    └── config/env.ts
```

Добавляй public API и сопутствующие файлы по правилам выше. Если модуль нужен только workspace, оставь его в `pages/workspace` с теми же сегментами и папками компонентов. При выносе удали старую реализацию.

## Владельцы состояния и этапы

| Сценарий | Владелец и размещение |
| --- | --- |
| Текущий чат и отмена потока | `pages/workspace/api` адаптирует текущий SSE, `pages/workspace/model` хранит один активный запрос и упорядочивает его события. Переиспользуемая отправка может стать `features/ask-question`. |
| Общий транспорт | `shared/api` содержит HTTP/SSE-механику. Схемы событий агента и endpoint принадлежат владельцу сценария. |
| Результат и переключение форматов | `pages/workspace` координирует представления, фильтры, колонки и открытые панели. После появления структурированного контракта `entities/query-result` хранит модель одного результата, используемую workspace и отчётами. `shared/ui/charts` рисует универсальные графики. |
| Диалоги, пользователи и отчёты | Серверные модели в `entities` по мере появления HTTP-ресурсов. Страницы координируют сценарии, `features` владеют повторно используемыми действиями. Отчёт использует сохранённый результат и настройки представления. |

1. Основа: точка входа, темы и общие компоненты из Figma.
2. Workspace: чат, отмена, состояния и просмотр выполненного SQL по текущему [контракту SSE](integration.md).
3. Структурированные результаты: таблица и график по согласованному DTO. Смена формата и локальные фильтры используют полученные данные.
4. Аккаунты, история, отчёты и администрирование по мере появления соответствующих контрактов API.

Источник: [FSD](https://feature-sliced.design/docs/reference/layers), [Public API](https://feature-sliced.design/docs/reference/public-api), [конспект видео](https://www.youtube.com/watch?v=zycM3lRnbIU). Component-per-folder и лимиты ревью — соглашения Metron.
