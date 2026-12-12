# Metron

Карта проектов и зависимости описаны в [ARCHITECTURE.md](ARCHITECTURE.md). План фронтенда, описание API и исходные материалы из архива собраны в [оглавлении документации](docs/README.md).

Инструкция по развёртыванию через Docker Compose на одной VM с Ubuntu 24.04 — [deploy/README.md](deploy/README.md).

## Быстрый локальный запуск (пошагово)

Для локальной работы понадобятся **.NET 10 SDK**, **Node.js 24** (`pnpm`) и **Docker** (или локальный PostgreSQL).

### 1. База данных приложения (PostgreSQL в Docker)

```sh
docker run -d --name metron-postgres \
  -e POSTGRES_USER=postgres \
  -e POSTGRES_PASSWORD=postgres \
  -e POSTGRES_DB=hr_assistant \
  -p 5432:5432 postgres:16-alpine
```

В `Development` Evolve автоматически применяет [миграции App DB](src/Infrastructure/Data/Migrations) при старте API. Аналитические запросы агента и обновление отчётов читают встроенный [синтетический набор SQLite](data/hr_synthetic.sqlite) — отдельная БД для них не нужна.

Для локального PostgreSQL вместе с Langfuse запустите в PowerShell:

```powershell
./tools/Initialize-Local.ps1
docker compose --env-file .env.local -f compose.local.yaml --profile langfuse up -d --wait
```

PostgreSQL приложения доступен на `127.0.0.1:5433`. Для подключения API укажите базу и пользователя `metron`, а пароль возьмите из `METRON_POSTGRES_PASSWORD` в `.env.local`. Для входа в [Langfuse](http://localhost:3000) используйте `LANGFUSE_USER_EMAIL` и `LANGFUSE_USER_PASSWORD` из того же файла.

### 2. HTTPS-сертификат для локальной разработки

Вход и refresh-cookie (`__Host-hr_refresh`, `Secure`) требуют HTTPS и доверенного `Origin` из `Identity:AllowedOrigins`.

```sh
dotnet dev-certs https --trust
```

Чтобы браузер доверял локальному Vite-серверу без предупреждений, можно экспортировать тот же сертификат разработки (в папку вне репозитория):

```sh
dotnet dev-certs https --export-path "$HOME/.aspnet/https/localhost.pem" --format Pem --no-password
```

### 3. Секреты и параметры API (`src/Api`)

Задайте параметры через `dotnet user-secrets` (или переменные окружения, заменив `:` на `__`):

```sh
dotnet user-secrets set "ConnectionStrings:Application" "Host=localhost;Port=5432;Database=hr_assistant;Username=postgres;Password=postgres" --project src/Api
dotnet user-secrets set "Identity:SigningKey" "<случайная строка длиной от 32 байт>" --project src/Api
dotnet user-secrets set "Identity:AllowedOrigins:0" "https://localhost:5173" --project src/Api
dotnet user-secrets set "Identity:AllowedOrigins:1" "https://localhost:7050" --project src/Api
dotnet user-secrets set "AnalyticsAgent:OpenAIApiKey" "<ключ API>" --project src/Api
```

Если используется OpenAI-совместимый провайдер (например, Yandex AI Studio), дополнительно укажите `BaseUrl` и `Model`:

```sh
dotnet user-secrets set "AnalyticsAgent:BaseUrl" "https://ai.api.cloud.yandex.net/v1" --project src/Api
dotnet user-secrets set "AnalyticsAgent:Model" "<model-id>" --project src/Api
```

| Переменная окружения | Назначение |
| --- | --- |
| `ConnectionStrings__Application` | База приложения PostgreSQL. В `Development` Evolve применяет миграции при запуске. |
| `Identity__SigningKey` | Случайный секрет для подписи JWT длиной от 32 байт. |
| `Identity__AllowedOrigins__0` | HTTPS origin клиента (например, `https://localhost:5173`). |
| `AnalyticsAgent__OpenAIApiKey` | Ключ API для аналитического агента. |
| `AnalyticsAgent__BaseUrl` | Базовый URL OpenAI-совместимого API (опционально). |
| `AnalyticsAgent__Model` | Идентификатор модели (по умолчанию `gpt-5.2`). |
| `AnalyticsAgent__SourceId` | Идентификатор источника для обновления отчётов (по умолчанию `hr-synthetic`). |

### 4. Запуск бэкенда

```sh
dotnet build HrAssistant.slnx
dotnet run --project src/Api
```

Профиль запуска слушает `https://localhost:7050` и `http://localhost:5050`. Новые аккаунты при регистрации получают роль `MEMBER`.

### 5. Установка зависимостей и запуск фронтенда

```sh
pnpm --dir src/Web install --frozen-lockfile
```

Запуск Vite с доверенным сертификатом (рекомендуется для работы auth-cookie):

```sh
VITE_DEV_CERT="$HOME/.aspnet/https/localhost.pem" \
VITE_DEV_KEY="$HOME/.aspnet/https/localhost.key" \
pnpm --dir src/Web dev
```

Или быстрый старт с self-signed сертификатом Vite:

```sh
VITE_DEV_HTTPS=true pnpm --dir src/Web dev
```

В PowerShell:

```powershell
$env:VITE_DEV_CERT = "$HOME\.aspnet\https\localhost.pem"
$env:VITE_DEV_KEY = "$HOME\.aspnet\https\localhost.key"
pnpm --dir src/Web dev
```

Vite проксирует `/api` на `http://localhost:5050`. После запуска откройте `https://localhost:5173`, зарегистрируйтесь и задайте вопрос на главной странице.

### Сборка фронтенда

```sh
pnpm --dir src/Web build
```
