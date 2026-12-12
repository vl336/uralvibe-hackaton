# Metron

Карта проектов и зависимости описаны в [ARCHITECTURE.md](ARCHITECTURE.md). План фронтенда, описание API и исходные материалы из архива собраны в [оглавлении документации](docs/README.md).

## Локальный запуск

API, .NET 10 SDK:

```sh
dotnet build HrAssistant.slnx
dotnet run --project src/Api
```

Профиль запуска слушает `http://localhost:5050`. Для аналитики задайте в User Secrets проекта API или переменных окружения `AnalyticsAgent__OpenAIApiKey` и `AnalyticsAgent__DatabaseConnectionString`. Связь между API и библиотекой агента работает через DI в одном процессе.

Фронтенд, Node.js 24 и pnpm:

```sh
pnpm --dir src/Web install --frozen-lockfile
pnpm --dir src/Web dev
pnpm --dir src/Web build
```

Vite проксирует запросы к `/api` на локальный ASP.NET-хост. Сейчас во фронтенде есть точка входа и общие CSS-токены. Пользовательские экраны и интеграция запланированы в FSD-документации.
