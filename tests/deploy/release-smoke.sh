#!/usr/bin/env bash
# Запустите из корня командой bash tests/deploy/release-smoke.sh. Внешние вызовы заменены тестовыми функциями.
set -euo pipefail
umask 077
if [[ -n ${PYTHON_EXE:-} ]]; then
    python3() { "$PYTHON_EXE" -I -X utf8 "$@" | tr -d '\r'; }  # Git Bash с Windows Python
fi

trace() { printf '%s ' "$1" >> "$HOME/events"; }
flock() { [[ "$*" == '-n 9' ]]; }
curl() {
    [[ "${*: -1}" == https://stub.invalid/* ]] || exit 81
    if [[ $mode == https-error && ! -f "$HOME/rollback" ]]; then trace failed-https; return 22; fi
    trace https; printf '200'
}
docker() {
    local side=old file=compose.yaml tag=
    case "$1" in
        login) [[ $(cat) == dummy ]] || exit 82; return 0 ;;
        pull) trace "${2##*/}"; return 0 ;;
        image)
            case "$*" in
                *image.revision*) printf '%s' "$revision" ;;
                *compose-sha256*) sha256sum "$HOME/candidate" | cut -d' ' -f1 ;;
                *migrations-sha256*)
                    if [[ $mode == unsafe && $* == *:old ]]; then printf '%064d' 2; else printf '%064d' 1; fi ;;
                *metron-caddy:old) [[ $mode != clean ]] ;;
                *) exit 83 ;;
            esac
            return ;;
        compose) shift ;;
        *) exit 84 ;;
    esac
    if [[ $1 == --project-directory ]]; then
        side=new; file=$6
        grep -Fxq "IMAGE_TAG=$revision" "$4" || exit 85
        shift 6
    fi
    if grep -Fqx '  answer-cache: {}' "$file"; then tag=' answer-cache'; fi
    case "$*" in
        'config --quiet'|'ps'|'ps -a') ;;
        'config --services') printf 'api\ncaddy\n'; if [[ $tag ]]; then echo answer-cache; fi ;;
        'config --format json') echo '{"services":{"caddy":{"environment":{"PUBLIC_HOST":"stub.invalid"}}}}' ;;
        'pull --policy missing answer-cache')
            [[ $tag ]] || exit 86
            trace "$side-pull"; [[ $mode != pull-error ]] ;;
        'run --pull never --rm --no-deps migrate')
            trace migrate; [[ $mode != migrate-error ]] ;;
        "up -d --pull never --wait --wait-timeout 300 api caddy$tag")
            trace "$side-up${tag:+-redis}"
            if [[ $side == old ]]; then touch "$HOME/rollback"
            elif [[ $mode == up-error || $mode == unsafe ]]; then return 99; fi ;;
        *) echo "Неожиданные аргументы Compose $*" >&2; exit 87 ;;
    esac
}

if [[ ${1:-} == worker ]]; then
    export HOME="$PWD"
    mode=$2
    source "$HOME/release.sh"
    exit 88
fi

self=$(realpath "$0")
target=$(realpath "${1:-deploy/release.sh}")
tmp=$(mktemp -d "${TMPDIR:-/tmp}/release-smoke.XXXXXXXX")
trap '[[ $tmp == */release-smoke.???????? ]] && rm -rf -- "$tmp"' EXIT
export revision
revision=$(printf '%040d' 1)
printf 'services:\n  api: {}\n  caddy: {}\n' > "$tmp/legacy"
cp "$tmp/legacy" "$tmp/redis"
printf '  answer-cache: {}\n' >> "$tmp/redis"
printf 'IMAGE_TAG=old\nTEST=unchanged\n' > "$tmp/before"
printf 'IMAGE_TAG=%s\nTEST=unchanged\n' "$revision" > "$tmp/after"

check() (
    local name=$1 mode=$2 old=$3 new=$4 status=$5 expected=$6 actual=0
    mkdir -p "$tmp/$name/metron"
    cd "$tmp/$name"
    cp "$target" release.sh
    cp "$tmp/before" metron/.env
    cp "$tmp/$old" metron/compose.yaml
    cp "$tmp/$new" candidate
    python3 -c 'import json,os; print(json.dumps(dict(release=os.environ["revision"],compose=open("candidate").read(),registry_key="dummy")))' > package
    "$BASH" --noprofile --norc "$self" worker "$mode" < package > out 2>&1 || actual=$?
    if [[ $actual != "$status" || $(<events) != "metron-api:$revision metron-caddy:$revision $expected " ]]; then
        echo "FAIL $name. Ожидался код $status, получен $actual. События $(cat events)" >&2; cat out >&2; exit 1
    fi
    if [[ $status == 0 ]]; then
        cmp "$tmp/after" metron/.env; cmp candidate metron/compose.yaml
        cmp "$tmp/$old" metron/previous-compose.yaml; grep -Fxq old metron/previous-release
    else
        cmp "$tmp/before" metron/.env; cmp "$tmp/$old" metron/compose.yaml
        [[ ! -e metron/previous-release && ! -e metron/previous-compose.yaml ]]
    fi
    ! compgen -G 'metron/.deploy.????????' >/dev/null || exit 89
    echo "PASS $name"
)

check clean_redis                 clean         legacy redis  0 'new-pull migrate new-up-redis https https https'
check legacy_without_redis        normal        redis  legacy 0 'migrate new-up https https https'
check redis_pull_aborts_early     pull-error    legacy redis  1 'new-pull'
check migrate_aborts_before_up    migrate-error legacy redis  1 'new-pull migrate'
check rollback_to_legacy          up-error      legacy redis  1 'new-pull migrate new-up-redis old-up https https https'
check rollback_to_redis           up-error      redis  legacy 1 'migrate new-up old-pull old-up-redis https https https'
check https_failure_rolls_back    https-error   redis  redis  1 'new-pull migrate new-up-redis failed-https old-pull old-up-redis https https https'
check no_schema_unsafe_rollback   unsafe        redis  redis  1 'new-pull migrate new-up-redis'
