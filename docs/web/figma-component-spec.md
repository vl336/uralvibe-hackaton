# Metron — спецификация дизайна и план переноса из Figma

Снимок handoff от 12 декабря 2026 г. Спецификация охватывает библиотеку, основные экраны и состояния Workspace. Реестр хранит исходные размеры мастеров. Для первого этапа ниже также зафиксированы измеренные отступы, размеры экземпляров, правила изменения ширины и критерии приёмки. [01 · Metron — Final / Handoff](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=86-4002) · [Библиотека компонентов](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=13-300) · [Мастера экранов](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=86-4004)

## Эталонные экраны

Проверка 1:1 выполняется при viewport **1440 × 960 CSS px**, масштабе браузера 100% и загруженных шрифтах. Размеры в реестре взяты с мастеров, а размеры компоновки — с экземпляров экранов. Для конкретного места на экране приоритет у экземпляра, включая его overrides.

| Экран | Paper | White | Мастер |
| --- | --- | --- | --- |
| Главная | [9:259](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=9-259) | [9:409](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=9-409) | [9:258](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=9-258) |
| Регистрация | [16:667](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=16-667) | [16:737](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=16-737) | [16:597](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=16-597) |
| Workspace, SQL + чат + параметры | [26:1541](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=26-1541) | [26:1824](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=26-1824) | [26:1119](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=26-1119) |
| Управление доступами | [96:4977](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=96-4977) | [96:5203](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=96-5203) | [96:4750](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=96-4750) |

Состояния Workspace для отдельной сверки — [SQL и таблица](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=26-1358), [чат без параметров](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=46-2976), [история](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=30-2329), [меню действий](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=33-2205), [настройки столбцов](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=37-2691), [меню чата](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=48-3196). Для визуализации данных используйте [каталог графиков и токенов](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=60-3621) и [правила графиков](charts.md).

Два набора Workspace на странице имеют одинаковые названия. Для реализации используются экземпляры основной секции `86:4008`, которые уже указаны в [регламенте Figma MCP](figma-mcp.md). Холстовые аннотации находятся за пределами выбранных экранов.

## Темы, шрифты и ресурсы

Значения считаны через Figma MCP с Workspace Paper и White. Все 12 цветовых переменных в таблице совпадают с [текущим tokens.css](../../src/Web/src/shared/styles/tokens.css), включая наследуемый акцент White. CSS хранит доли `appearance-*` как числа от 0 до 1.

| Переменная Figma → CSS | Paper | White |
| --- | --- | --- |
| `surface-page → --surface-page` | `#F3EEE3` | `#FFFFFF` |
| `surface-sidebar → --surface-sidebar` | `#FAF6EE` | `#FFFFFF` |
| `surface-card → --surface-card` | `#FAF6EE` | `#FFFFFF` |
| `surface-selected → --surface-selected` | `#DED6C5` | `#F3E7E1` |
| `surface-avatar → --surface-avatar` | `#DED6C5` | `#F6F7F6` |
| `text-primary → --text-primary` | `#243B38` | `#243B38` |
| `text-secondary → --text-secondary` | `#686E65` | `#606762` |
| `accent-primary → --accent-primary` | `#A55739` | `#A55739` |
| `accent-on-primary → --accent-on-primary` | `#FAF6EE` | `#FFFFFF` |
| `border-default → --border-default` | `#D2C9BC` | `#E1E4E2` |
| `border-card → --border-card` | `#E1D7C8` | `#DFE3E0` |
| `border-control → --border-control` | `#C9BFB0` | `#D9DEDB` |
| `appearance-paper-grain` | 100% | 0% |
| `appearance-smooth-cards` | 0% | 100% |

- В коде тема меняется через `data-theme` на общем контейнере. Одна реализация компонента наследует CSS-переменные. `--border-prompt` и прежние цвета графиков Главной остаются ролями существующей темы. Для новых графиков использовать [chart-tokens.css](../../src/Web/src/shared/styles/chart-tokens.css).
- Измеренные примеры шрифтов приведены ниже. Inter используется для UI, Lora для редакционных заголовков и отдельных акцентных действий, Roboto Mono для кода SQL (13 px) и номеров строк (12 px). CSS сейчас объявляет семейства Inter и Lora, поэтому на этапе реализации нужно обеспечить их фактическую загрузку с кириллицей и нужными начертаниями. Если MCP возвращает `normal` для межстрочного интервала, сверить текст с рендером при загруженном шрифте.
- Экспортировать исходные глифы, wordmark, подчёркивание, коллажи, фактуру и бумажные края по слоям Figma. Общие файлы хранятся в `shared/assets`, экранные — у владельца. Зафиксировать узел, имя файла, исходные размеры и место использования каждого ресурса. Пропорции иллюстраций сохранять. Бумажные слои привязывать к их поверхностям и включать по теме. Графики с данными строятся по данным.
- Точные отступы и радиусы сохраняются в CSS-модулях. Выносить значения в общие переменные, когда у них есть общая роль. Пары `7/8 px`, `13/14 px` и другие близкие измерения сохранять без округления к общей сетке.

## Как сохранять гибкость

| Figma | Реализация в CSS |
| --- | --- |
| Auto Layout по горизонтали или вертикали | Flex с тем же направлением, `gap`, padding и выравниванием. Grid для связанных колонок, например параметров и области результата. |
| Fixed | Фиксированный размер глифа или слота, где это предусмотрено. Зафиксированная высота однострочного примера становится минимальной высотой, если подпись должна переноситься. |
| Hug contents | Размер от контента и внутренних отступов. Для ограниченных контейнеров добавить `max-inline-size: 100%` и определить правило переноса. |
| Fill container | `flex: 1 1 0` или `minmax(0, 1fr)` для основных колонок, `min-inline-size: 0` у сжимаемого ребёнка. Для вложенных областей вертикальной прокрутки также `min-block-size: 0`. |
| Absolute position и clipping | Позиционирование внутри своего компонента для декоративных слоёв, поповеров и привязанных к краю контролов. Область прокрутки задавать явно для таблицы, SQL и списка сообщений. |

Масштаб интерфейса задают исходные шрифты и геометрия, поэтому ширина меняется через перераскладку. Для браузерного zoom используется обычное масштабирование браузера. Примерная ширина мастера из библиотеки служит размером контрольного примера. Решение о фиксированной ширине, заполнении или размере по содержимому принимается по экземпляру и его родителю.

### Измеренная геометрия экранов

Все значения в таблице указаны в CSS px при эталонном viewport. Числа описывают положения или размеры в макете, а поведение при изменении viewport описано отдельно.

| Область | Измерения и связи |
| --- | --- |
| Главная | Слот навигации 238, видимая поверхность 220, интервал до контента 16, правый отступ 46. Блок заголовка высотой 208 с верхним отступом 14 и gap 7. Строка подсказок высотой 43 и gap 20. Недавние запросы высотой 190. Карточки графиков высотой 330, общий gap 22, ширину получают от родителя. |
| Регистрация | Две колонки. Слева 720, внутренние отступы 36 по вертикали и 42/40 слева/справа. Справа доступная ширина с отступами 42/68, внутри поверхность 610 × 784 с горизонтальными отступами 50. Форма шириной 510, gap между секциями 21, gap между полями 14. |
| Workspace, оболочка | Свёрнутая навигация 76, интервал до контента 20, правый отступ 28. Верхний/нижний отступы 8/20, верхняя панель 36 и gap 6 до рабочей области. Рабочая область — растягиваемая колонка SQL/результата и чат 336 с gap 14. |
| Workspace, результат | Колонка SQL/результатов имеет вертикальный gap 10. SQL использует доступную ширину, радиус 8, отступы 12 по горизонтали и 10 по вертикали, внутренний gap 8 и область кода высотой 110. Панель результата высотой 38. Параметры 248, gap до таблицы 14. Из этой раскладки при открытом чате и параметрах получается ширина слота таблицы 704. |
| Workspace, чат | Ширина 336, padding 14, gap 12, радиус 8, заголовок 42. Экземпляр занимает доступную высоту рабочей области. Шапка и composer остаются видимыми при прокрутке списка сообщений. |
| Управление доступами | Навигация 238. Отступы основной области 30 по горизонтали и 28 по вертикали, вертикальный gap 20. Левая колонка заполняет место, gap между таблицей и справочником 16. Gap между колонками 24. Редактор шириной 440, высотой 720, padding 24, gap 16. Измерения взяты с White. |

### Правила адаптации для реализации

Это предложения для ширин за пределами desktop-эталона. В целевой странице Figma проверенные основные экраны имеют размер 1440 × 960. Порог каждой перестройки подобрать по фактической минимальной ширине контента при загрузке шрифтов и закрепить после визуального ревью.

- **Главная** — подсказки переносятся целыми кнопками. Карточки графиков переходят в одну колонку, если теряют читаемость. Слот навигации может переходить из 238 в 76 с сохранением подписей для скринридера.
- **Регистрация** — правая колонка сжимается до ширины формы с полями и отступами. На узком экране форма становится основным потоком, место иллюстрации уточняется при согласовании. У длинной подписи согласия допускается перенос строк.
- **Workspace** — SQL остаётся над результатом. Видимость чата и параметров управляется независимо. Таблица забирает свободное место при закрытии панелей. На узкой ширине предложены выдвижные панели для параметров и чата, перенос групп toolbar и горизонтальная прокрутка внутри таблицы. Скрытие чата сохраняет переписку и черновик.
- **Управление доступами** — при нехватке ширины редактор переносится ниже списка или открывается в выдвижной панели. Выбор сотрудника и несохранённые поля сохраняются при смене раскладки.
- Проверочные viewport для разработки: 1280 × 800, 1024 × 768, 768 × 1024, 390 × 844. Это размеры тестов, а не утверждённые брейкпоинты. Для компактных представлений также проверить увеличение масштаба до 200%.

## Карта компонентов и размеры первого этапа

В [точке композиции App](../../src/Web/src/app/ui/app/App.tsx) доступен локальный просмотр уже перенесённых компонентов. Их фактические пути указаны ниже. Остальные имена, пропсы и пути в карте описывают план. Code Connect для целевого холста и мастера Primary вернул пустое сопоставление. Пути в карте начинаются от `src/Web/src/`. Размеры приведены в px. Графа «перенос» указывает места, где размер экземпляра важнее размера мастера.

| Узел | Геометрия макета | Перенос в React |
| --- | --- | --- |
| [Primary](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=16-513) · [Secondary](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=26-988) | Primary 510 × 54, radius 8, Lora 18 regular. Secondary 180 × 38, radius 7, горизонтальный padding 14, Inter 14 medium. | `shared/ui/button/`, `Button` с `variant` и `size`. Primary заполняет форму, в SQL 160 × 36, в панели параметров высота 36. Reset SQL 94 × 36. В редакторе доступа действия высотой 42. |
| [Send](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=13-389) · [More actions](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=33-2083) · [Close](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=48-3097) | 57 × 50, 42 × 36 и 32 × 32. Радиусы 7, 7 и 6. У Send глиф 28 × 28. | `shared/ui/icon-button/`, именованный контрол с `aria-label`. Send в чате 48 × 40, меню чата 34 × 32. |
| [Text field](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=16-502) | Ширина образца 510, gap 7 между label и контролом. Контрол высотой 52, radius 8, горизонтальный padding 15, внутренний gap 12, глиф 24. Inter 14 medium для label и 15 regular для значения. | `shared/ui/text-field/`, слоты ведущей иконки и показа пароля. Ширину задаёт форма. |
| [Filter select](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=26-992) · [Checkbox](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=16-515) | Select: gap 4 между label и контролом, высота контрола 34, radius 7, горизонтальный padding 12, gap 8, шеврон 20. Checkbox 22 × 22, radius 4, обводка 1,5, глиф 24. | `shared/ui/select/`, `shared/ui/checkbox/`. Select растягивается до ширины панели. Checkbox поддерживает `checked`, `disabled` и связанный label. |
| [Quick prompt](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=13-615) · [Text link](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=16-519) | Подсказка 267 × 43, горизонтальный padding 15, radius 7, Inter 14 regular. Ссылка — Inter 15 medium. | Подсказка заполняет свою долю строки, находится у владельца `pages/home/ui/`. Ссылка использует общую стилизацию. Выбирать `a` для навигации и `button` для действия. |
| [Navigation item](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=19-761) · [Sidebar](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=13-313) · [Collapsed sidebar](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=30-1882) | Пункт 184 × 42, radius 7, gap 6, отступы слева/справа 7/12, глиф 21. Слоты меню 238 и 76. | `widgets/app-sidebar/ui/`. Общий пункт принимает `icon`, `label`, `selected`, `showLabel`. Текущий маршрут получает `aria-current`. |
| [Query composer](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=13-397) | 1140 × 76, radius 9, gap 13, padding слева/справа 20/16, Sparkle 30, текст Lora 18. | `pages/home/ui/query-composer/`, поле заполняет свободное место, Send сохраняет свою ширину. |
| [View selector](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=33-2066) · [Parameters toggle](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=52-3432) | Selector 286 × 36 в библиотеке, 284 × 36 в Workspace, gap 4, radius 6. Toggle 36 в высоту, кнопка шириной 142, расширенный слот 248 выровнен с панелью. | `SegmentedControl` в `shared/ui` и обёртка в `pages/workspace/ui`. Переключатель параметров у страницы, использует `aria-expanded` и `aria-controls`. |
| [Action menu](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=33-2087) · [Chat action menu](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=48-3106) | Global 248 × 94, padding 7, gap 2, radius 8. Ряд высотой 38, горизонтальный padding 12, gap 12. Меню чата 244 × 134. | `shared/ui/menu/` и команды у владельца. Меню держится внутри viewport, закрывается по Escape и возвращает фокус на триггер. |
| [SQL editor](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=33-2110) · [Query parameters](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=42-2678) · [Result table](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=26-1025) | Параметры: gap 12, блок условий padding 16 по горизонтали и 14 по вертикали, блок столбцов padding 16 и gap 10. Table: мастер 810 × 650, radius 8. Header и row высотой 44, gap 12, горизонтальные отступы 12/18. | `pages/workspace/ui/`. SQL и таблица получают ширину от сетки. Таблица использует семантический `table`, длинные наборы колонок прокручиваются внутри. Выделить `entities/query-result` при появлении повторного использования. |
| [Assistant panel](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=42-2630) · [Chat composer](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=42-2619) | Composer 304 × 87, radius 8, padding 10, gap 8, строка действий 40. Сообщения: padding 12, gap 6, пользовательский bubble radius 8. | `pages/workspace/ui/`. Ввод и список сообщений растут внутри контейнера. В состояние диалога входят сообщения и черновик. |
| [Horizontal bars](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=60-3578) · [Tooltip](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=60-3569) · [Legend item](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=60-3564) | Каталог графиков 540 × 340 для каждого типа. У горизонтальных столбцов padding 20, gap 12. Legend item высотой 24, маркер 12, gap 8. Tooltip 236 × 75, padding 12, gap 8, radius 8. | `shared/ui/charts/`, responsive plot, общие легенда и tooltip. Сохранить соответствие цветов сериям при изменении порядка данных и темы. |
| [Registration form](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=16-521) · [Access editor](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=96-4611) | Формы собирают общие поля, кнопки, выбор и поверхности с геометрией соответствующего экрана. | `pages/registration/ui/`, `pages/admin/ui/`. Поля, роли и permissions определяются контрактом приложения. |

## Перенесённые компоненты

Локальный просмотр открывается по `/?ui-kit` при запуске `pnpm --dir src/Web run dev`. На одной странице можно сравнить обе темы и проверить управление с клавиатуры.

| Компонент | Путь | Реализованные варианты |
| --- | --- | --- |
| Button | [Button.tsx](../../src/Web/src/shared/ui/button/Button.tsx) | Primary и Secondary. Высоты 36, 38, 42, 54 px и заполнение доступной ширины. |
| Icon и IconButton | [Icon.tsx](../../src/Web/src/shared/ui/icon/Icon.tsx), [IconButton.tsx](../../src/Web/src/shared/ui/icon-button/IconButton.tsx) | Send и More в обычном и компактном размерах, Close и кнопка показа пароля. |
| TextField | [TextField.tsx](../../src/Web/src/shared/ui/text-field/TextField.tsx) | Подпись, штатный input, ведущий глиф, показ пароля, disabled и оформление `aria-invalid`. |
| Select и Checkbox | [Select.tsx](../../src/Web/src/shared/ui/select/Select.tsx), [Checkbox.tsx](../../src/Web/src/shared/ui/checkbox/Checkbox.tsx) | Нативные form controls с оформлением Metron и доступными подписями. |
| SegmentedControl | [SegmentedControl.tsx](../../src/Web/src/shared/ui/segmented-control/SegmentedControl.tsx) | Радиогруппа, выбор стрелками, перенос сегментов при нехватке ширины. |
| ActionMenu и TextLink | [ActionMenu.tsx](../../src/Web/src/shared/ui/action-menu/ActionMenu.tsx), [TextLink.tsx](../../src/Web/src/shared/ui/text-link/TextLink.tsx) | Привязанный к кнопке popover, закрытие по Escape и возврат фокуса. TextLink для навигации. |
| QueryComposer | [QueryComposer.tsx](../../src/Web/src/pages/home/ui/query-composer/QueryComposer.tsx) | Поле запроса высотой 76 px. В Paper использует исходный бумажный контур, в White гладкую поверхность с обводкой и радиусом 9 px. |

| Оригинал Figma | SVG | Размер и место |
| --- | --- | --- |
| [Send](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=23-957) | [send.svg](../../src/Web/src/shared/assets/icons/send.svg) | 28 × 28, кнопка отправки |
| [User](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=16-484) | [user.svg](../../src/Web/src/shared/assets/icons/user.svg) | 24 × 24, поле имени |
| [EyeOff](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=16-496) | [eye-off.svg](../../src/Web/src/shared/assets/icons/eye-off.svg) | 24 × 24, переключатель видимости пароля |
| [Chevron down](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=23-969) | [chevron-down.svg](../../src/Web/src/shared/assets/icons/chevron-down.svg) | 20 × 20, выбор фильтра |
| [Check](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=16-499) | [check.svg](../../src/Web/src/shared/assets/icons/check.svg) | 24 × 24, отметка в рамке Checkbox 22 × 22 |

Для бумажного контура поля запроса используется [слой 13:401](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=13-401) и его исходный [query-paper.png](../../src/Web/src/pages/home/ui/query-composer/query-paper.png). [Исходная фактура страницы](../../src/Web/src/shared/assets/textures/page-grain.png) повторяется плитками 100 × 100 px с прозрачностью 60% по [узлу 13:309](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=13-309). [Sparkle](../../src/Web/src/pages/home/ui/query-composer/sparkle.svg) занимает слот 30 × 30 px в обеих темах.

На локальном просмотре в Microsoft Edge проверены размеры контролов при 1440 × 960 в Paper и White, размеры SVG, загрузка обеих текстур и видимость слоёв в нужной теме. Проверены выбор радиопункта стрелками, Checkbox и показ пароля клавишей Space, отправка вопроса по Enter и меню с Tab и Escape. Ширины от 320 до 1440 px проверены на горизонтальное переполнение страницы и попадание меню в viewport.

### Вход и регистрация

- [Регистрация](../../src/Web/src/pages/registration/ui/registration-page/RegistrationPage.tsx) доступна по `/registration`. Её эталонные геометрия, коллаж, бумажный контур и подписи полей взяты из фреймов регистрации Paper и White.
- [Вход](../../src/Web/src/pages/login/ui/login-page/LoginPage.tsx) доступен по `/login` и открывается с корневого маршрута. Отдельного фрейма входа на странице Final / Handoff нет. Вход использует [ту же оболочку](../../src/Web/src/widgets/auth-layout/ui/auth-layout/AuthLayout.tsx) с полями рабочей почты и пароля.
- Paper используется по умолчанию. Суффикс `?theme=white` включает White и сохраняется при переходах между формами. В компактном режиме до 820 CSS px форма и wordmark переходят в одну колонку, декоративный коллаж скрывается.
- Обе формы проверяют обязательные поля, регистрация дополнительно проверяет совпадение паролей и согласие. После валидной отправки показывается статус ожидания серверной авторизации. Для рабочего входа и регистрации требуется API, для ссылок в согласии требуются адреса юридических документов.
- В Edge при 1440 × 960 сверены размеры панели 610 × 784 и формы регистрации 510 × 606, обе темы и исходные ассеты. Также проверены переходы, валидация, показ пароля и ширины 320–1440 px.

## План реализации

1. **Тема и основа.** Подключить фактические шрифты, подготовить экспорт оригинальных ресурсов и общие примитивы из таблицы. Проверить Paper и White на тех экземплярах, где меняется форма поверхности, а также на длинных подписях.
2. **Навигация, Главная и Регистрация.** Собрать оболочку, навигацию и формы по эталонным фреймам через CSS Modules. Сверить ширины колонок, разрывы между блоками и размеры глифов. На Главной проверить переход карточек графиков и подсказок на новую строку.
3. **Workspace.** Собрать SQL, параметры, toolbar, таблицу и чат. Сверить открытые и закрытые панели, состояния из реестра, порядок фокуса и прокрутку. Модель страницы координирует данные и видимость панелей. Действия с SQL и отправка запроса следуют [действующему контракту HTTP/SSE](integration.md). Иллюстративные кнопки из макета включать по мере готовности сценария.
4. **Графики и доступы.** Построить графики по [контракту представления](charts.md) и подключить доступные данные. Собрать управление доступами на общих компонентах, затем подключить роли и разрешения после появления контракта. Повторно проверить обе темы и адаптацию.
5. **Сверка и фиксация.** На каждый законченный блок обновить этот документ фактическими путями компонентов и результатом сверки. Новый вариант хранить рядом с исходным узлом и указывать различия по размеру, темам и состояниям.

### Как принимать перенос

- Снять браузерные скриншоты при 1440 × 960, сравнить с конкретными узлами в Figma в обеих темах. Использовать одинаковые данные, состояние, шрифты и масштаб. Проверить геометрию по границам: ширины слотов, padding, gap, baseline, радиусы, толщины обводок и размеры иконок. Любое принятое намеренное расхождение занести в паспорт компонента.
- Проверить предложенные viewport, промежуточные ширины, zoom 200%, длинные русские подписи, много колонок и длинные значения. Горизонтальное переполнение допустимо внутри области табличных данных и кода. Панели сохраняют данные и черновики при перестройке.
- Пройти семантику и клавиатуру, включая Tab, focus-visible, Escape, возврат фокуса, отметку выбранного состояния и доступные имена контролов. Проверить default, hover, pressed, selected и disabled, а для сценариев также loading, empty, error и restricted там, где они применимы.
- Сверить соответствие исходных SVG/PNG их слотам и размерам, особенно в Paper. Проверить White без фактуры и бумажных краёв.
- После правок кода выполнить `pnpm --dir src/Web run build` и проверить правила [архитектуры](architecture.md) и [рабочего процесса](workflow.md).

### Паспорт для оставшихся компонентов

Для каждого узла перед реализацией дописать строку следующего формата. Для каждого override указывать ссылку на экземпляр. Для неподтверждённых свойств оставить явный статус и ссылку на решение при согласовании.

| Figma и экземпляры | React и props | Размеры и Auto Layout | Тема и стили | Состояния и гибкость | Проверка |
| --- | --- | --- | --- | --- | --- |
| ID мастера и ссылки Paper/White | Фактический путь, публичный API | W/H, Fixed/Hug/Fill, min/max, padding по сторонам, gap, выравнивание | Шрифт и line-height, radius, stroke, effect, токен, источник SVG/PNG | Variants, поведение при длинном тексте, прокрутка, клавиатура | Viewport, дата, результат сверки, согласованные отклонения |

Внутренние размеры оставшихся мастеров, дополнительные интерактивные состояния и пороги адаптации ещё предстоит сверить перед их реализацией. Реестр ниже содержит внешние геометрические размеры всех 86 мастер-узлов библиотеки, включая варианты переключателя параметров.

## Реестр мастеров библиотеки

### 01 · Icons

[Секция библиотеки](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=23-992)

| Узел Figma | Мастер | Ш × В, px |
| --- | --- | ---: |
| [23:963](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=23-963) | Icon / Bell | 27 × 27 |
| [16:499](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=16-499) | Icon / Check | 24 × 24 |
| [23:969](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=23-969) | Icon / Chevron down | 20 × 20 |
| [23:986](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=23-986) | Icon / Chevron left | 20 × 20 |
| [19:745](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=19-745) | Icon / Dashboard | 21 × 21 |
| [16:496](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=16-496) | Icon / EyeOff | 24 × 24 |
| [19:751](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=19-751) | Icon / Folder | 21 × 21 |
| [19:736](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=19-736) | Icon / Home | 21 × 21 |
| [16:492](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=16-492) | Icon / Lock | 24 × 24 |
| [16:488](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=16-488) | Icon / Mail | 24 × 24 |
| [19:739](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=19-739) | Icon / Message | 21 × 21 |
| [19:742](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=19-742) | Icon / Report | 21 × 21 |
| [23:957](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=23-957) | Icon / Send | 28 × 28 |
| [19:757](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=19-757) | Icon / Settings | 21 × 21 |
| [23:978](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=23-978) | Icon / Sparkle | 30 × 30 |
| [19:754](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=19-754) | Icon / Star | 21 × 21 |
| [16:484](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=16-484) | Icon / User | 24 × 24 |

### 02 · Buttons & controls

[Секция библиотеки](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=23-1029)

| Узел Figma | Мастер | Ш × В, px |
| --- | --- | ---: |
| [16:513](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=16-513) | Button / Primary | 510 × 54 |
| [13:389](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=13-389) | Button / Send | 57 × 50 |
| [19:776](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=19-776) | Button / Sidebar collapse | 36 × 36 |
| [16:515](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=16-515) | Control / Checkbox | 22 × 22 |
| [13:615](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=13-615) | Control / Quick prompt | 267 × 43 |
| [16:519](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=16-519) | Control / Text link | 45 × 18 |
| [16:502](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=16-502) | Input / Text field | 510 × 76 |
| [26:988](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=26-988) | Button / Secondary | 180 × 38 |
| [26:992](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=26-992) | Input / Filter select | 272 × 54 |
| [26:1001](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=26-1001) | Control / Column option | 272 × 25 |
| [33:2061](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=33-2061) | Control / View option | 112 × 36 |
| [33:2066](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=33-2066) | Control / View selector | 286 × 36 |
| [33:2078](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=33-2078) | Control / Action menu item | 224 × 38 |
| [33:2083](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=33-2083) | Button / More actions | 42 × 36 |
| [33:2087](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=33-2087) | Control / Action menu | 248 × 94 |
| [37:2341](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=37-2341) | Control / Query mode selector | 230 × 36 |
| [37:2350](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=37-2350) | Data / Query input — question | 1110 × 116 |
| [37:2375](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=37-2375) | Data / Query input — SQL | 1110 × 216 |
| [48:3097](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=48-3097) | Button / Close | 32 × 32 |
| [48:3106](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=48-3106) | Chat / Action menu | 244 × 134 |
| [52:3420](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=52-3420) | State=Expanded | 248 × 36 |
| [52:3426](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=52-3426) | State=Collapsed | 142 × 36 |
| [52:3441](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=52-3441) | Data / Result metadata | 272 × 36 |

### 03 · Navigation & account

[Секция библиотеки](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=23-1046)

| Узел Figma | Мастер | Ш × В, px |
| --- | --- | ---: |
| [13:579](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=13-579) | Account / Menu | 96 × 48 |
| [13:591](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=13-591) | Account / Notifications | 44 × 44 |
| [19:761](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=19-761) | Navigation / Item | 184 × 42 |
| [13:313](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=13-313) | Navigation / Sidebar | 238 × 960 |
| [30:1882](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=30-1882) | Navigation / Sidebar collapsed | 76 × 960 |

### 04 · Brand

[Секция библиотеки](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=23-1057)

| Узел Figma | Мастер | Ш × В, px |
| --- | --- | ---: |
| [13:601](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=13-601) | Brand / Underline | 264 × 15 |
| [13:303](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=13-303) | Brand / Wordmark | 134 × 50 |

### 05 · Data & charts

[Секция библиотеки](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=23-1064)

| Узел Figma | Мастер | Ш × В, px |
| --- | --- | ---: |
| [13:523](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=13-523) | Data / Dynamics chart | 563 × 330 |
| [13:455](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=13-455) | Data / Headcount chart | 555 × 330 |
| [13:397](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=13-397) | Data / Query composer | 1140 × 76 |
| [13:423](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=13-423) | Data / Recent queries | 1140 × 190 |
| [21:867](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=21-867) | Data / Recent query row | 1092 × 39 |
| [26:1012](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=26-1012) | Data / Table row | 810 × 44 |
| [26:1018](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=26-1018) | Data / Table header | 810 × 44 |
| [50:3312](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=50-3312) | Data / Reconciliation status | 152 × 24 |
| [26:1025](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=26-1025) | Data / Result table | 810 × 650 |
| [26:1068](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=26-1068) | Data / Filter panel | 302 × 304 |
| [30:2026](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=30-2026) | Data / Query history | 302 × 480 |
| [33:2100](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=33-2100) | Data / Assistant response | 650 × 75 |
| [33:2110](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=33-2110) | Data / SQL editor | 1110 × 176 |
| [37:2472](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=37-2472) | Data / Column visibility panel | 302 × 245 |
| [37:2557](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=37-2557) | Navigation / Conversation item | 260 × 60 |
| [37:2618](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=37-2618) | Navigation / Conversation sidebar | 280 × 960 |
| [42:2603](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=42-2603) | Chat / User message | 288 × 84 |
| [42:2609](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=42-2609) | Chat / Assistant message | 288 × 94 |
| [42:2619](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=42-2619) | Chat / Composer | 304 × 87 |
| [42:2630](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=42-2630) | Chat / Assistant panel | 336 × 820 |
| [42:2678](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=42-2678) | Data / Query parameters | 248 × 561 |
| [60:3564](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=60-3564) | Chart / Legend item | 204 × 24 |
| [60:3569](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=60-3569) | Chart / Tooltip | 236 × 75 |
| [60:3578](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=60-3578) | Chart / Horizontal bar chart | 540 × 340 |
| [68:3643](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=68-3643) | Chart / Vertical bar chart | 540 × 340 |
| [68:3688](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=68-3688) | Chart / Line chart | 540 × 340 |
| [68:3739](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=68-3739) | Chart / Area chart | 540 × 340 |
| [68:3782](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=68-3782) | Chart / Donut chart | 540 × 340 |

### 06 · Authentication

[Секция библиотеки](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=23-1078)

| Узел Figma | Мастер | Ш × В, px |
| --- | --- | ---: |
| [16:521](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=16-521) | Auth / Registration form | 510 × 606 |

### 07 · Surfaces & artwork

[Секция библиотеки](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=23-1083)

| Узел Figma | Мастер | Ш × В, px |
| --- | --- | ---: |
| [13:609](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=13-609) | Artwork / Dashboard collage | 430 × 166 |
| [13:786](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=13-786) | Artwork / Registration collage | 560 × 700 |
| [13:782](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=13-782) | Surface / Auth panel | 610 × 784 |
| [13:309](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=13-309) | Surface / Page grain | 1440 × 960 |
| [55:3450](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=55-3450) | Surface / Editorial card | 320 × 270 |

### 08 · Access management

[Секция библиотеки](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=96-4588)

| Узел Figma | Мастер | Ш × В, px |
| --- | --- | ---: |
| [96:4593](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=96-4593) | Access / User row | 632 × 64 |
| [96:4606](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=96-4606) | Access / Role policy row | 632 × 54 |
| [96:4611](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=96-4611) | Access / Access editor | 440 × 720 |
| [96:4660](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=96-4660) | Access / Users table | 676 × 460 |
| [96:4736](https://www.figma.com/design/aqqrptxsUZVfCT1wUxCSTO/Untitled?node-id=96-4736) | Access / Role reference | 676 × 244 |
