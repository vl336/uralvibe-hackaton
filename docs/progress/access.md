# Dev 2 / Identity & Access — progress

Реализован FR‑01. Миграция V1 создаёт аккаунты с одной ролью и refresh-сессии.

## Текущие маршруты

`POST /api/auth/register`, `POST /api/auth/login`, `POST /api/auth/refresh`, `POST /api/auth/logout`, `GET /api/users/me`. JWT идентифицирует аккаунт. Статус и роль сервер читает из PostgreSQL при проверке токена. Новый аккаунт получает роль `user`.

Контроллер передаёт команды и запросы через `IMediator`. `ValidationBehavior` запускает FluentValidation перед обработчиками регистрации и входа. Обработчики работают с PostgreSQL через `IIdentityRepository`.

## Продолжение работ

- FR‑02: администрирование ролей и прав выполнить отдельным этапом. Маршрут аналитики остаётся закрытым до проверки прав на данные в агенте.
- Миграция PostgreSQL и сценарии входа требуют проверки на локальной БД.
