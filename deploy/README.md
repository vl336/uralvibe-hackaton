# Тестовый деплой HR Assistant в Yandex Cloud

На VM `62.84.116.248` Docker Compose запускает Caddy, API, Redis и полный Langfuse 4. Redis доступен только внутри Docker-сети. Caddy отдаёт Vite SPA, передаёт `/api/*` на API, а `/langfuse/*` — в Langfuse, сохраняя исходный путь. HTTP перенаправляется на HTTPS. Публичный IP обслуживается сертификатом Let's Encrypt профиля `shortlived`; его данные хранятся в `caddy_data`.

API использует `hr_app` на Yandex Managed PostgreSQL. Аналитический агент читает `Data/hr_synthetic.sqlite`, включённый в образ API, и обращается к DeepSeek через Yandex AI Studio.

## CI/CD в GitVerse

Опубликуйте репозиторий в GitVerse с основной веткой `master`. В настройках репозитория включите CI/CD и облачные раннеры. Защитите `master` от непроверенных push и требуйте успешную проверку `Metron CI` перед слиянием PR. Право записи в репозиторий с секретами и доступ к ручному деплою выдавайте доверенным сопровождающим. См. [настройку веток](https://gitverse.ru/docs/cicd/manuals/branch-protection/) и [настройку секретов](https://gitverse.ru/docs/cicd/docs/secrets-and-variables/).

[CI](../.gitverse/workflows/ci.yml) запускается при push в `master` и для PR в `master`. Сборка и тестирование запускаются отдельными GitVerse jobs. Job `docker-langfuse-pr` проверяет Langfuse 4 web image с base path `/langfuse`; на `master` публикуется `metron-langfuse-web` вместе с образами API и Caddy.

На [облачном раннере GitVerse](https://gitverse.ru/docs/cicd/docs/runners/cloud-hosted/) нет `docker.sock`. Compose проверяется standalone CLI, а Kaniko собирает образы PR без публикации. Публикация на `master` начинается после успешных проверок и маркируется полным SHA коммита.

### Секреты и доступ

| Секрет GitVerse | Назначение |
| --- | --- |
| `YC_REGISTRY_PUSH_KEY_JSON` | JSON ключ сервисного аккаунта с `container-registry.images.pusher` на реестре образов API, Caddy и Langfuse. Используется только при публикации из `master`. |
| `YC_REGISTRY_PULL_KEY_JSON` | Ключ сервисного аккаунта с `container-registry.images.puller` на те же образы. Передаётся на VM через SSH на время скачивания. |
| `DEPLOY_SSH_KEY` | Отдельный приватный ключ для пользователя `metron-deploy` на VM. |
| `DEPLOY_KNOWN_HOSTS` | Строка `known_hosts` для `62.84.116.248` с проверенным публичным SSH host key VM. Сверьте его отпечаток через доверенную консоль VM. |

Формат Registry credentials указан в [документации Yandex Cloud](https://yandex.cloud/en/docs/managed-kubernetes/operations/private-registries). Выдавайте роли только на нужные репозитории или на этот выделенный реестр. `Identity__SigningKey`, `AnalyticsAgent__OpenAIApiKey` и строки подключения PostgreSQL остаются в `~/metron/.env` на VM.

Администратор VM один раз устанавливает [скрипт выпуска](release.sh) и создаёт `metron-deploy` с заблокированным входом по паролю. У пользователя должна быть обычная оболочка для выполнения forced command. Аккаунту достаточно права на одну команду sudo, без членства в группе Docker. Скрипту нужны `bash`, `flock`, `python3`, `curl` и уже установленный Docker Compose. Выполнять скрипт от имени `tima` нужно для доступа к существующей установке `~/metron`.

```bash
sudo install -D -o root -g root -m 0755 release.sh /usr/local/libexec/metron-release
sudo visudo -f /etc/sudoers.d/metron-deploy
```

При обновлении действующей VM повторите команду `sudo install` с актуальным `release.sh` до первого выпуска с Redis. CI передаёт только Compose и идентификатор выпуска с данными для доступа к реестру. Предыдущий скрипт с `--pull never` не загрузит образ Redis. Новая версия до миграций скачивает отсутствующий образ из Docker Hub, затем ждёт готовности всех сервисов. Старые Compose-файлы без `answer-cache` поддерживаются.

Строка для `sudoers` разрешает скрипт без аргументов:

```text
metron-deploy ALL=(tima) NOPASSWD: /usr/local/libexec/metron-release ""
```

В `~metron-deploy/.ssh/authorized_keys` положите публичную часть отдельного CI-ключа с ограничением команды. Установите права `700` на каталог `.ssh` и `600` на файл `authorized_keys`.

```text
restrict,command="/usr/bin/sudo -n -H -u tima -- /usr/local/libexec/metron-release" ssh-ed25519 <публичный-ключ-CI>
```

### Первый запуск и откат

Проверка `bash tests/deploy/release-smoke.sh` из корня репозитория выполняет восемь сценариев выпуска и отката с подменой Docker и HTTP. Она запускается в CI до проверки Compose и не требует подключения к VM.

1. Откройте PR в `master` и дождитесь всех обязательных CI jobs.
2. После слияния дождитесь публикации образов, затем откройте **CI/CD → Metron Deploy → Запустить workflow**, выберите `master` и передайте полный SHA релиза. VM скачивает образы, сверяет метки API и Caddy с переданным Compose и проверяет HTTPS-маршрут Langfuse.
3. Скрипт ждёт завершения `migrate` перед обновлением сервисов, затем проверяет readiness, liveness и публичный HTTPS. Состояние контейнеров видно в `docker compose ps`, диагностика доступна через `docker compose logs --tail=80 api caddy` из `~/metron`.
4. При сбое healthcheck скрипт откатывает образы, если у предыдущего образа есть совпадающий отпечаток набора миграций и предыдущий образ Caddy присутствует на VM. У первого ручного выпуска этой метки нет, поэтому первый откат из CI требует проверки вручную. После успешного обновления предыдущие тег и конфигурация сохраняются в `previous-release` и `previous-compose.yaml`. Откат не меняет схему PostgreSQL.

Для ручного отката сначала сверьте совместимость схемы с предыдущим API. Если она подтверждена, выполните из `~/metron`:

```bash
IMAGE_TAG="$(cat previous-release)" docker compose -f previous-compose.yaml up -d --wait --wait-timeout 90 api caddy
```

После проверки верните этот тег в `.env` и `previous-compose.yaml` в `compose.yaml`, чтобы дальнейшие команды использовали восстановленный выпуск.

| Ошибка | Где искать причину |
| --- | --- |
| Registry `unauthorized` или `manifest unknown` | Сверьте права push/pull на оба репозитория и полный SHA в успешном задании `publish`. |
| SSH `Host key verification failed` или `Permission denied` | Сверьте отпечаток VM через доверенный канал, CI-ключ, `authorized_keys` и правило `sudoers`. |
| Ошибка Compose | На VM выполните `docker compose config --quiet`. Проверьте `PUBLIC_HOST`, `IMAGE_TAG` и CA-файл, не печатая полный результат интерполяции конфигурации. |
| Ошибка `migrate` или readiness `503` | Проверьте DNS и TLS PostgreSQL, права пользователя БД и `public.changelog`. Для диагностического `psql` используйте `sslmode=verify-full`. |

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
ssh tima@62.84.116.248 'mkdir -m 700 -p ~/metron'
scp compose.yaml tima@62.84.116.248:metron/compose.yaml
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

Заполните `.env` по образцу [.env.example](../.env.example). Укажите `PUBLIC_HOST=62.84.116.248` или домен, который указывает на VM, без схемы, порта и пути. Откройте извне TCP 80 и 443. Установите `COMPOSE_PROFILES=observability`, задайте `IMAGE_TAG`, `Identity__SigningKey`, строки подключения к `hr_app`, `AnalyticsAgent__OpenAIApiKey` и все `LANGFUSE_*` секреты. `Langfuse__ProjectId` и `Langfuse__SecretKey` должны совпадать с начальными ключами проекта Langfuse. Оставьте `SSL Mode=VerifyFull` и `Root Certificate=/etc/metron/postgresql-ca.pem` в строках подключения. Для паролей, соли, ключа шифрования и `NEXTAUTH_SECRET` сгенерируйте независимые криптографически стойкие значения. Не используйте примерные значения из `.env.example`.

Для Yandex AI Studio и DeepSeek V4.1 Flash оставьте ставки в `AnalyticsAgent__Pricing__*` пустыми для автоматического расчёта в рублях. Если организаторы установили бюджет, укажите его в `AnalyticsAgent__Pricing__LimitPerQuestion`. Для другой модели заполните [ставки и единицу тарифа](../docs/engineering/answer-usage.md). Для отключения фоновых оценок задайте `Usage__Judge__Enabled=false`.

С рабочей машины передайте короткоживущий IAM-токен через SSH на stdin. Временный каталог Docker удаляется после `pull`. При отсутствии ключа DeepSeek можно проверить веб и health endpoints. JWT-ключ обязателен для старта API.

```powershell
yc iam create-token | ssh tima@62.84.116.248 'set -eu; cd ~/metron; export DOCKER_CONFIG=$(mktemp -d); trap ''rm -f -- "$DOCKER_CONFIG/config.json"; rmdir -- "$DOCKER_CONFIG"'' EXIT; tr -d "\r" | docker login cr.yandex --username iam --password-stdin; docker compose pull'
```

## Миграции и запуск

Проверьте целевую БД через `psql` с `sslmode=verify-full` и `sslrootcert` по пути к CA на VM. Пароль вводите в скрытом приглашении `-W`. В `hr_app` применены миграции V1–V6. V3 добавляет заголовок отчёта, V6 добавляет роли. В сборке `master` на `7184b3b` эти две версии идут в обратном порядке. Если БД уже использует этот порядок, согласуйте её историю миграций перед обновлением. Evolve сверяет версии и контрольные суммы с `public.changelog`.

```bash
cd ~/metron
docker compose --profile migration config --quiet
docker compose run --rm --no-deps migrate
docker compose up -d --wait --wait-timeout 90 answer-cache api caddy
docker compose ps
docker compose exec -T answer-cache redis-cli ping
docker compose logs --tail=80 api caddy answer-cache
```

Сверьте в `public.changelog` версии и `success`. Проверьте таблицы `user_accounts`, `refresh_sessions`, `access_roles`, `conversations` и `reports`. При ошибке миграции остановитесь до обновления API.

```bash
curl -sSI http://62.84.116.248/
curl -fsS https://62.84.116.248/ -o /dev/null
curl -fsS https://62.84.116.248/workspace -o /dev/null
curl -fsS https://62.84.116.248/api/health/live
curl -fsS https://62.84.116.248/api/health/ready
```

Первый HTTP-запрос должен вернуть перенаправление на HTTPS. Если HTTPS ещё не отвечает, проверьте выдачу сертификата в `docker compose logs caddy`. Readiness проверяет подключение к PostgreSQL. По HTTPS проверьте login, refresh и SSE с тестовым пользователем, которому выданы права на аналитику. Refresh-cookie требует `Secure`, `HttpOnly`, `SameSite=Strict` и префикс `__Host-`.

Для Redis ожидается `PONG`. Проверка /ready охватывает PostgreSQL. Отправьте типовой вопрос дважды через [Measure-Chat.ps1](../docs/engineering/chat-timing.md) с `-CaseIds Q01,Q01`. При первом ответе до заполнения кэша проверьте `usage.cost` и `usage.costUnit` в событии `completed`. При повторе ожидаются `cacheHit=true`, `usage.llmCalls=0`, `usage.cost=0`. Если модель не вернула статистику токенов, денежная оценка может быть недоступна.

## Повторный выпуск и откат

Для повторного выпуска соберите и опубликуйте оба образа с новым тегом, замените `IMAGE_TAG` в `~/metron/.env`, затем повторите `pull`, проверку миграций, `up` и HTTP-проверки. Сохраните тег предыдущего успешного выпуска.

Если предыдущая версия совместима с текущей схемой, верните её тег в `.env`, выполните `pull` с IAM-токеном и запустите:

```bash
cd ~/metron
docker compose up -d --wait --wait-timeout 90 api caddy
docker compose ps
```

Откат образов сохраняет применённые миграции. Для первого выпуска без предыдущего тега `docker compose stop caddy api` останавливает сервисы и сохраняет тома Caddy и данные Managed PostgreSQL.
