# ![Metron](docs/assets/readme-banner.svg)

[![API — ASP.NET Core](https://img.shields.io/badge/API-ASP.NET%20Core%2010-512BD4)](src/Api)
[![Веб — React и TypeScript](https://img.shields.io/badge/Web-React%20%2B%20TypeScript-247788)](src/Web)
[![База приложения — PostgreSQL](https://img.shields.io/badge/Database-PostgreSQL-316192)](src/Infrastructure/Data/Migrations)
[![Аналитические данные — SQLite](https://img.shields.io/badge/Analytics-SQLite-416B83)](data/hr_synthetic.sqlite)
[![Трассировка — Langfuse](https://img.shields.io/badge/Tracing-Langfuse-A55739)](#наблюдаемость)

Metron помогает HR-командам исследовать данные о сотрудниках и собирать отчёты. Задайте вопрос в чате обычным языком, посмотрите ответ и сохраните нужные графики в отчёт.

## Содержание

- [Возможности](#возможности)
- [Проектные материалы](#проектные-материалы)
- [Структура](#структура)
- [Локальный запуск](#локальный-запуск)
- [Технологии](#технологии)
- [Наблюдаемость](#наблюдаемость)

## Возможности

- Задавайте вопросы об HR-данных и получайте ответы с таблицами и графиками.
- Возвращайтесь к предыдущим вопросам и результатам через историю диалогов.
- Собирайте отчёты из графиков, обновляйте данные и делитесь доступом с коллегами.
- Пробуйте аналитику на [встроенном синтетическом наборе данных](data/hr_synthetic.sqlite).

## Проектные материалы

- [Оглавление документации](docs/README.md) · [Карта проектов и зависимости](ARCHITECTURE.md)
- [Архитектура фронтенда](docs/web/architecture.md) · [HTTP- и SSE-контракт](docs/web/integration.md)
- [Оценка аналитического агента](docs/engineering/evaluations.md) · [Развёртывание через Docker Compose](deploy/README.md)
- [Правила репозитория](AGENTS.md) · [Правила фронтенда](src/Web/AGENTS.md)

## Структура

| Каталог | Назначение |
| --- | --- |
| [`src/Api/`](src/Api) | HTTP API, авторизация, диалоги и отчёты. |
| [`src/AnalyticsAgent/`](src/AnalyticsAgent) | Аналитический агент, инструменты запросов и интеграции с OpenAI и Langfuse. |
| [`src/Infrastructure/`](src/Infrastructure) | Контекст EF Core и миграции базы приложения. |
| [`src/Web/`](src/Web) | Веб-приложение с чатом, историей и отчётами. |
| [`tools/Evaluations/`](tools/Evaluations) | Консоль для оценки ответов агента. |
| [`docs/`](docs) · [`deploy/`](deploy) | Документация проекта и файлы развёртывания. |

## Локальный запуск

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

Для запуска PostgreSQL вместе с Langfuse используйте [локальный профиль Compose](#наблюдаемость).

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

## Технологии

| Слой | Стек |
| --- | --- |
| API | .NET 10, ASP.NET Core, MediatR, SSE |
| Веб | React, TypeScript, Vite, pnpm |
| База приложения | PostgreSQL, EF Core, Evolve |
| Аналитика | OpenAI-совместимый API, SQLite |
| Развёртывание | Docker Compose, Caddy |

## Наблюдаемость

### Полный Langfuse в Docker

В Development и Evaluations по умолчанию выбран Langfuse 4. Для локальных дашбордов и трасс запустите в PowerShell из корня репозитория следующую команду. Если на порту 3000 уже запущен Lite, сначала выполните `docker compose -f compose.lite.yaml stop`. Том с данными Lite сохранится.

```powershell
./tools/Start-Langfuse.ps1
```

Скрипт подготовит `.env.local` при первом запуске, поднимет веб-сервис, воркер, PostgreSQL, ClickHouse, Redis и MinIO. После проверки доступа к проекту он задаст переменные Langfuse в текущем терминале. Из этого же окна запустите API или [Evaluations](docs/engineering/evaluations.md#входы-и-выходы-в-локальном-langfuse). Для второго терминала повторите команду. Уже работающие процессы нужно перезапустить.

Войдите в [локальный Langfuse](http://localhost:3000) с `LANGFUSE_USER_EMAIL` и `LANGFUSE_USER_PASSWORD` из `.env.local`. В проекте Metron откройте Dashboards или Tracing. Храните файл вместе с локальными томами и не добавляйте его в Git. Если тома созданы в другой рабочей копии, передайте путь к исходному файлу через `./tools/Start-Langfuse.ps1 -EnvFile <путь>`.

Скрипт не запускает базу приложения и Mailpit. Если они тоже нужны, выполните `docker compose --env-file .env.local -f compose.local.yaml up -d --wait postgres mailpit`. Для подключения API к этой базе укажите адрес `127.0.0.1:5433`, базу и пользователя `metron`. Пароль хранится в `METRON_POSTGRES_PASSWORD` в том же файле.

Чтобы остановить только Langfuse с сохранением данных, выполните команду из корня репозитория.

```powershell
docker compose --env-file .env.local -f compose.local.yaml --profile langfuse stop langfuse-worker langfuse minio redis clickhouse langfuse-postgres
```
