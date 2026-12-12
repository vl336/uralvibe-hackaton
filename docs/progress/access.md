# Dev 2 / Identity & Access — progress

Реализованы FR‑01 и минимальное администрирование из FR‑02. V1 создаёт аккаунты и refresh-сессии; V3 добавляет фиксированные роли и назначения пользователей.

## Текущие маршруты

`POST /api/auth/register`, `POST /api/auth/login`, `POST /api/auth/refresh`, `POST /api/auth/logout`, `GET /api/users/me`. JWT идентифицирует аккаунт. Статус и роль сервер читает из PostgreSQL при проверке токена. Новый аккаунт получает роль `MEMBER`.

Контроллер передаёт команды и запросы через `IMediator`. `ValidationBehavior` запускает FluentValidation перед обработчиками регистрации и входа. Обработчики работают с PostgreSQL через `IIdentityRepository`.

Администрирование доступно аккаунтам с ролью `ADMIN`: `GET /api/admin/users`, `GET /api/admin/roles`, `PUT /api/admin/users/{id}/roles`, `PUT /api/admin/roles/{roleCode}/permissions`. Каталог содержит только `ADMIN`, `HR`, `MANAGER`, `MEMBER`; аккаунт имеет одну роль. `MEMBER` назначается при регистрации без операций, grants и области подразделений. Первоначальную учётную запись `ADMIN` нужно назначить при подготовке App DB. Права проверяются при каждом запросе, включая [чтение истории и обновление отчётов](../engineering/analytics-access.md).
