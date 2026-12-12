# Metron

Карта проектов и зависимости описаны в [ARCHITECTURE.md](ARCHITECTURE.md). План фронтенда, описание API и исходные материалы из архива собраны в [оглавлении документации](docs/README.md).

## Локальный запуск

API, .NET 10 SDK:

```sh
dotnet build HrAssistant.slnx
dotnet dev-certs https --trust
```

Профиль запуска слушает `https://localhost:7050` и `http://localhost:5050`. Вход с refresh-cookie выполняется через HTTPS. Перед запуском задайте параметры в User Secrets проекта API или через переменные окружения:

| Переменная окружения | Назначение |
| --- | --- |
| `ConnectionStrings__Application` | База приложения PostgreSQL. В `Development` Evolve применяет миграции при запуске. |
| `Identity__SigningKey` | Случайный секрет для подписи JWT длиной от 32 байт. |
| `Identity__AllowedOrigins__0` | HTTPS origin клиента. |
| `AnalyticsAgent__OpenAIApiKey` | Ключ для чата. |
| `AnalyticsAgent__SourceId` | Идентификатор источника для обновления панелей. По умолчанию `hr-synthetic`. |

Агент, обновление панелей и [Evaluations](docs/engineering/evaluations.md) читают [синтетический набор SQLite](data/hr_synthetic.sqlite). При сборке и публикации файл копируется в `Data/hr_synthetic.sqlite` рядом с приложением. Отдельная строка подключения для аналитики не нужна.

Для User Secrets замените двойное подчёркивание на двоеточие. Например:

```sh
dotnet user-secrets set "ConnectionStrings:Application" "<PostgreSQL connection string>" --project src/Api
dotnet user-secrets set "Identity:SigningKey" "<at least 32 cryptographically random bytes>" --project src/Api
dotnet user-secrets set "Identity:AllowedOrigins:0" "https://localhost:7050" --project src/Api
dotnet run --project src/Api
```

В `Development` Evolve применяет [миграции App DB](src/Infrastructure/Data/Migrations). Новые аккаунты получают роль `user`. Маршруты аналитики и отчётов закрыты до подключения проверки прав на данные; их контракт описан в [документации Web](docs/web/integration.md).

Фронтенд, Node.js 24 и pnpm:

```sh
pnpm --dir src/Web install --frozen-lockfile
pnpm --dir src/Web dev
pnpm --dir src/Web build
```

Vite проксирует запросы к `/api` на локальный ASP.NET-хост. Сейчас во фронтенде есть точка входа и общие CSS-токены. Пользовательские экраны и интеграция запланированы в FSD-документации.
