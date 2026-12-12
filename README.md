# Metron

Карта проектов и зависимости описаны в [ARCHITECTURE.md](ARCHITECTURE.md). План фронтенда, описание API и исходные материалы из архива собраны в [оглавлении документации](docs/README.md).

## Локальный запуск

API, .NET 10 SDK:

```sh
dotnet build HrAssistant.slnx
dotnet dev-certs https --trust
```

Профиль запуска слушает `https://localhost:7050` и `http://localhost:5050`. Вход с refresh-cookie выполняется через HTTPS. Маршрут аналитики закрыт до подключения проверки прав на данные в агенте.

Для входа и сессий задайте локально отдельную App DB, ключ JWT и origin Web-приложения. Команды сохраняют значения в User Secrets:

```sh
dotnet user-secrets set "ConnectionStrings:ApplicationDatabase" "<PostgreSQL connection string>" --project src/Api
dotnet user-secrets set "Identity:SigningKey" "<at least 32 cryptographically random bytes>" --project src/Api
dotnet user-secrets set "Identity:AllowedOrigins:0" "https://localhost:7050" --project src/Api
```

Укажите в `Identity:AllowedOrigins` HTTPS origin клиента. В примере указан origin API для локальной работы с ним. Маршруты входа и обновления используют cookie `__Host-hr_refresh` с `Secure`. Перед вызовом маршрутов авторизации примените [миграцию App DB](src/Infrastructure/Data/Migrations/V1__identity_access.sql) через Evolve. Она создаёт учётные записи и refresh-сессии. Новые аккаунты получают роль `user`.

```sh
dotnet run --project src/Api
```

Фронтенд, Node.js 24 и pnpm:

```sh
pnpm --dir src/Web install --frozen-lockfile
pnpm --dir src/Web dev
pnpm --dir src/Web build
```

Vite проксирует запросы к `/api` на локальный ASP.NET-хост. Сейчас во фронтенде есть точка входа и общие CSS-токены. Пользовательские экраны и интеграция запланированы в FSD-документации.
