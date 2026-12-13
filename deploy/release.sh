#!/usr/bin/env bash
set -euo pipefail

cd "$HOME/metron"
umask 077
unset IMAGE_TAG
exec 9>.deploy.lock
flock -n 9 || { echo 'Уже выполняется другой деплой.' >&2; exit 1; }

stage=$(mktemp -d "$PWD/.deploy.XXXXXXXX")
trap 'rm -rf -- "$stage"' EXIT
registry=cr.yandex/crp5ukhktlta2pea27an

# Принимаем данные, а не команды. Compose сверяется с метками опубликованных образов.
release=$(python3 -c '
import json, re, sys
from pathlib import Path

stage = Path(sys.argv[1])
try:
    content = json.loads(sys.stdin.buffer.read(1024 * 1024 + 1))
    release, compose, key = (content[name] for name in ("release", "compose", "registry_key"))
    if not re.fullmatch(r"[0-9a-f]{40}", release) or not compose or not key or len(compose) > 1024 * 1024:
        raise ValueError()
    stage.joinpath("compose.yaml").write_bytes(compose.encode("utf-8"))
    stage.joinpath("registry-key.json").write_bytes(key.encode("utf-8"))
except (KeyError, TypeError, ValueError, AttributeError):
    sys.exit("Некорректный пакет деплоя.")
print(release)
' "$stage")

api_image="$registry/metron-api:$release"
caddy_image="$registry/metron-caddy:$release"
(
    export DOCKER_CONFIG="$stage/docker"
    mkdir "$DOCKER_CONFIG"
    docker login cr.yandex --username json_key --password-stdin < "$stage/registry-key.json"
    rm -- "$stage/registry-key.json"
    docker pull "$api_image"
    docker pull "$caddy_image"
)
rm -rf -- "$stage/docker"

image_label() {
    docker image inspect --format "{{ index .Config.Labels \"$2\" }}" "$1"
}

compose_sha=$(sha256sum "$stage/compose.yaml" | cut -d ' ' -f 1)
for image in "$api_image" "$caddy_image"; do
    if [[ $(image_label "$image" org.opencontainers.image.revision) != "$release" ||
          $(image_label "$image" ru.metron.compose-sha256) != "$compose_sha" ]]; then
        echo 'Образ и Compose-файл не принадлежат одному выпуску CI.' >&2
        exit 1
    fi
done

migrations=$(image_label "$api_image" ru.metron.migrations-sha256)
[[ "$migrations" =~ ^[0-9a-f]{64}$ ]] || { echo 'В образе нет отпечатка миграций.' >&2; exit 1; }

previous=$(python3 -c '
import re, sys
from pathlib import Path

settings = Path(".env").read_bytes()
tags = re.findall(rb"(?m)^IMAGE_TAG=([A-Za-z0-9_][A-Za-z0-9_.-]{0,127})(?=\r?$)", settings)
if len(tags) != 1:
    sys.exit("В .env требуется ровно одна строка IMAGE_TAG без кавычек.")
result = re.sub(rb"(?m)^IMAGE_TAG=[^\r\n]+", lambda match: b"IMAGE_TAG=" + sys.argv[1].encode(), settings)
Path(sys.argv[2]).write_bytes(result)
print(tags[0].decode())
' "$release" "$stage/next.env")

prepare_services() {
    local available
    available=$("$@" config --services)
    local pull_services=()
    services=(api caddy)
    # У предыдущего выпуска может не быть Redis. Сверяемся с его собственным Compose.
    if grep -Fxq answer-cache <<< "$available"; then
        services+=(answer-cache)
        pull_services+=(answer-cache)
    fi
    if grep -Fxq langfuse <<< "$available"; then
        services+=(langfuse langfuse-worker langfuse-postgres langfuse-clickhouse langfuse-redis langfuse-minio)
        pull_services+=(langfuse langfuse-worker langfuse-postgres langfuse-clickhouse langfuse-redis langfuse-minio)
    fi
    if ((${#pull_services[@]})); then
        "$@" pull --policy missing "${pull_services[@]}"
    fi
}

candidate=(docker compose --project-directory "$PWD" --env-file "$stage/next.env" -f "$stage/compose.yaml")
"${candidate[@]}" config --quiet
prepare_services "${candidate[@]}"
host=$("${candidate[@]}" config --format json | python3 -c '
import json, re, sys
host = json.load(sys.stdin)["services"]["caddy"]["environment"]["PUBLIC_HOST"]
if not re.fullmatch(r"[A-Za-z0-9][A-Za-z0-9.-]*", host):
    sys.exit("Некорректный PUBLIC_HOST.")
print(host)
')

previous_api="$registry/metron-api:$previous"
previous_caddy="$registry/metron-caddy:$previous"
previous_migrations=$(image_label "$previous_api" ru.metron.migrations-sha256 2>/dev/null || true)
rollback_safe=false
if [[ "$previous_migrations" == "$migrations" ]] && docker image inspect "$previous_caddy" >/dev/null 2>&1; then
    rollback_safe=true
fi

verify_https() {
    local path status
    for path in / /api/health/live /api/health/ready; do
        status=$(curl --noproxy '*' --silent --show-error --fail --max-time 8 \
            --retry 3 --retry-all-errors --retry-max-time 35 --output /dev/null \
            --write-out '%{http_code}' "https://$host$path") || return 1
        printf '%s %s\n' "$path" "$status"
        [[ "$status" == 200 ]] || return 1
    done
    if [[ " ${services[*]} " == *" langfuse "* ]]; then
        status=$(curl --noproxy '*' --silent --show-error --fail --max-time 8 \
            --retry 3 --retry-all-errors --retry-max-time 35 --output /dev/null \
            --write-out '%{http_code}' "https://$host/langfuse/api/public/health") || return 1
        printf '%s %s\n' /langfuse/api/public/health "$status"
        [[ "$status" == 200 ]] || return 1
    fi
}

if ! "${candidate[@]}" run --pull never --rm --no-deps migrate; then
    echo 'Evolve завершился ошибкой. Обновление API остановлено.' >&2
    exit 1
fi

if "${candidate[@]}" up -d --pull never --wait --wait-timeout 300 "${services[@]}" && verify_https; then
    if [[ "$previous" != "$release" ]]; then
        printf '%s\n' "$previous" > previous-release
        cp -- compose.yaml previous-compose.yaml
    fi
    mv -f -- "$stage/compose.yaml" compose.yaml
    mv -f -- "$stage/next.env" .env
    docker compose ps
    printf 'Релиз %s развёрнут.\n' "$release"
    exit 0
fi

"${candidate[@]}" ps -a >&2 || true
if "$rollback_safe"; then
    echo 'Проверка релиза не прошла. Восстанавливаем предыдущие образы.' >&2
    prepare_services docker compose
    docker compose up -d --pull never --wait --wait-timeout 300 "${services[@]}"
    verify_https
else
    echo 'Безопасность отката не подтверждена. Сверьте схему БД и предыдущий выпуск перед откатом образов.' >&2
fi
exit 1
