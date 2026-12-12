# Тестовый деплой HR Assistant в Yandex Cloud

На VM `89.169.151.14` Docker Compose запускает Caddy и API. Caddy отдаёт Vite SPA и передаёт `/api/*` на `api:8080` с исходным путём. Ответы `text/event-stream` передаются по мере поступления. Caddy слушает TCP 80 и 443, получает и обновляет сертификат Let's Encrypt и перенаправляет HTTP на HTTPS. Для публичного IP используется [профиль сертификата `shortlived`](https://letsencrypt.org/docs/profiles/). Хранилище сертификатов находится в томе `caddy_data`.

API использует `hr_app` на Yandex Managed PostgreSQL. Аналитический агент читает `Data/hr_synthetic.sqlite`, включённый в образ API, и обращается к DeepSeek через Yandex AI Studio.

## Сборка и публикация с Windows

Из корня репозитория в PowerShell. Используйте новый тег для каждой сборки. VM работает на `linux/amd64`.

```powershell
$tag = "$(git rev-parse --short HEAD)-$([DateTime]::UtcNow.ToString('yyyyMMddTHHmmssZ').ToLowerInvariant())"
$registry = 'cr.yandex/crp5ukhktlta2pea27an'
yc container registry configure-docker
docker build --platform linux/amd64 --target api -t "$registry/metron-api:$tag" .
docker build --platform linux/amd64 --target caddy -t "$registry/metron-caddy:$tag" .
docker push "$registry/metron-api:$tag"
docker push "$registry/metron-caddy:$tag"
dotnet test tests/Api.Tests/Api.Tests.csproj
docker compose --env-file .env.example --profile migration config --quiet
```

## Настройка VM

Для первого выпуска создайте каталог и передайте только Compose-файл из репозитория.

```powershell
ssh tima@89.169.151.14 'mkdir -m 700 -p ~/metron'
scp compose.yaml tima@89.169.151.14:metron/compose.yaml
```

На VM получите CA Managed PostgreSQL. У файла CA должны быть права чтения для пользователя контейнера. В каталоге `~/metron` ограничьте доступ к `.env` владельцем.

```bash
cd ~/metron
curl -fsSL https://storage.yandexcloud.net/cloud-certs/CA.pem -o yandex-postgresql-ca.pem
chmod 644 yandex-postgresql-ca.pem
umask 077
touch .env
chmod 600 .env
nano .env
```

Заполните `.env` по образцу [.env.example](../.env.example). Укажите `PUBLIC_HOST=89.169.151.14` или домен, который указывает на VM. Значение задаётся без схемы, порта и пути. Compose использует этот хост и для Caddy, и для разрешённого Origin `https://<PUBLIC_HOST>`. Для ACME порты 80 и 443 должны быть доступны извне. Задайте выпущенный `IMAGE_TAG`, `Identity__SigningKey`, обе строки подключения к `hr_app` и `AnalyticsAgent__OpenAIApiKey` для чата. Оставьте `SSL Mode=VerifyFull` и `Root Certificate=/etc/metron/postgresql-ca.pem` в обеих строках. 6432 — порт подключения к кластеру. Подключение мигратора должно иметь право создавать и изменять таблицы. Для первого теста обе строки используют имеющегося владельца `hr_app_user`.

С рабочей машины передайте короткоживущий IAM-токен через SSH на stdin. Временный каталог Docker удаляется после `pull`. При отсутствии ключа DeepSeek можно проверить веб и health endpoints. JWT-ключ обязателен для старта API.

```powershell
yc iam create-token | ssh tima@89.169.151.14 'set -eu; cd ~/metron; export DOCKER_CONFIG=$(mktemp -d); trap ''rm -f -- "$DOCKER_CONFIG/config.json"; rmdir -- "$DOCKER_CONFIG"'' EXIT; tr -d "\r" | docker login cr.yandex --username iam --password-stdin; docker compose pull'
```

## Миграции и запуск

Проверьте целевую БД через `psql` с `sslmode=verify-full` и `sslrootcert` по пути к CA на VM. Пароль вводите в скрытом приглашении `-W`. В `hr_app` применены миграции V1–V6. V3 добавляет заголовок отчёта, V6 добавляет роли. В сборке `master` на `7184b3b` эти две версии идут в обратном порядке. Если БД уже использует этот порядок, согласуйте её историю миграций перед обновлением. Evolve сверяет версии и контрольные суммы с `public.changelog`.

```bash
cd ~/metron
docker compose --profile migration config --quiet
docker compose run --rm --no-deps migrate
docker compose up -d --wait --wait-timeout 90 api caddy
docker compose ps
docker compose logs --tail=80 api caddy
```

Сверьте в `public.changelog` версии и `success`. Проверьте таблицы `user_accounts`, `refresh_sessions`, `access_roles`, `conversations` и `reports`. При ошибке миграции остановитесь до обновления API.

```bash
curl -sSI http://89.169.151.14/
curl -fsS https://89.169.151.14/ -o /dev/null
curl -fsS https://89.169.151.14/workspace -o /dev/null
curl -fsS https://89.169.151.14/api/health/live
curl -fsS https://89.169.151.14/api/health/ready
```

Первый HTTP-запрос должен вернуть перенаправление на HTTPS. Если HTTPS ещё не отвечает, проверьте выдачу сертификата в `docker compose logs caddy`. Readiness проверяет подключение к PostgreSQL. По HTTPS проверьте login, refresh и SSE с тестовым пользователем, которому выданы права на аналитику. Refresh-cookie требует `Secure`, `HttpOnly`, `SameSite=Strict` и префикс `__Host-`.

## Повторный выпуск и откат

Для повторного выпуска соберите и опубликуйте оба образа с новым тегом, замените `IMAGE_TAG` в `~/metron/.env`, затем повторите `pull`, проверку миграций, `up` и HTTP-проверки. Сохраните тег предыдущего успешного выпуска.

Если предыдущая версия совместима с текущей схемой, верните её тег в `.env`, выполните `pull` с IAM-токеном и запустите:

```bash
cd ~/metron
docker compose up -d --wait --wait-timeout 90 api caddy
docker compose ps
```

Откат образов сохраняет применённые миграции. Для первого выпуска без предыдущего тега `docker compose stop caddy api` останавливает сервисы и сохраняет тома Caddy и данные Managed PostgreSQL.
