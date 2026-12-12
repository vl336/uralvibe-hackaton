# Домен и инварианты
| Aggregate root | Владеет | Инварианты |
|---|---|---|
| User | RoleAssignment | Уникальное назначение роли/области; заблокированный пользователь не авторизован. |
| Role | Operation permissions, DataGrant | Запрет по умолчанию; область не расширяет разрешение на поля. |
| Conversation | Метаданные диалога | Owner immutable; сообщения append-only, загрузка отдельно через repository, один активный run. |
| AnalyticsRun | State, userMessageId | Pending→Running→Completed/NeedsClarification/Failed/Cancelled; терминал не меняется. |
| AnalyticsResult | Dataset, DataScope | Неизменяемый snapshot; provenance всех данных, включая историю; только trusted agent response. |
| Report | ViewConfig, ReportAccess | Owner может менять/делиться, Viewer только читать/локально фильтровать; ACL не расширяет data grants. |

Value objects: DataGrant, DataScope, ViewConfig, Filter, SortConfig. Ссылки между агрегатами только ID. Доменные методы выражают намерение (`run.Complete`, `report.ShareWith`), без запросов к БД внутри сущности. Проверки внешних прав — Application + domain policy. Время передаётся через clock/аргумент; EF mapping в Infrastructure.

## Lifecycle
```mermaid
stateDiagram-v2
  [*] --> Pending
  Pending --> Running
  Pending --> Cancelled
  Running --> Completed
  Running --> NeedsClarification
  Running --> Failed
  Running --> Cancelled
```
Clarification завершает запуск и сохраняет пару вопрос/ответ, следующий вопрос создаёт новый run. Ошибка не добавляется в контекст модели как полноценный ответ. Успешный текстовый результат может иметь ноль таблиц (отказ/неаналитическое сообщение); отчёт создаётся только при наличии валидного dataset.

## Sharing
Снимок целиком доступен получателю только если его актуальные grants покрывают полный DataScope всех таблиц, колонок, строк, protected metric и исторического контекста. Фильтр UI не является защитой. При отказе — создать новый запрос в разрешённой области; не вырезать данные из агрегата. Повторять проверку на чтении, экспорте, истории и изменении ACL. Отзыв ACL блокирует последующие чтения, не отзывает ранее скачанные файлы.
