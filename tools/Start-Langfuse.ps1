param([string]$EnvFile)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (-not $EnvFile) {
    $EnvFile = Join-Path $root '.env.local'
    if (-not (Test-Path -LiteralPath $EnvFile)) {
        $existing = docker volume ls --filter 'name=^metron_langfuse-db$' --format '{{.Name}}'
        if ($LASTEXITCODE) { throw 'Не удалось проверить тома Docker.' }
        if ($existing) {
            throw 'В Docker уже есть база Langfuse. Передайте прежний файл настроек через -EnvFile.'
        }
        & (Join-Path $PSScriptRoot 'Initialize-Local.ps1')
    }
}

$compose = @('compose', '--env-file', $EnvFile, '-f', (Join-Path $root 'compose.local.yaml'), '--profile', 'langfuse')
# Используем те же значения, которые Compose передаст серверу с учётом переменных окружения.
$config = docker @compose config --format json
if ($LASTEXITCODE) { throw 'Проверьте настройки локального Langfuse и путь к файлу окружения.' }
$server = ($config | ConvertFrom-Json).services.langfuse.environment
if ($server.NEXTAUTH_URL -notin 'http://localhost:3000', 'http://127.0.0.1:3000') {
    throw 'Для локального Langfuse укажите localhost или 127.0.0.1 на порту 3000.'
}

docker @compose up -d --wait --wait-timeout 240 langfuse-worker
if ($LASTEXITCODE) { throw 'Не удалось запустить Langfuse. Проверьте логи Compose и доступность портов 3000 и 9090.' }

$headers = @{
    Authorization = "Bearer $($server.LANGFUSE_INIT_PROJECT_SECRET_KEY)"
    'langfuse-project-id' = $server.LANGFUSE_INIT_PROJECT_ID
}
$projects = Invoke-RestMethod -Uri "$($server.NEXTAUTH_URL)/api/public/projects" -Headers $headers -MaximumRedirection 0 -TimeoutSec 20
if ($server.LANGFUSE_INIT_PROJECT_ID -notin $projects.data.id) {
    throw 'Проект Langfuse не найден. Проверьте настройки существующей базы.'
}

try {
    & (Join-Path $PSScriptRoot 'Initialize-LangfusePricing.ps1') -BaseUrl $server.NEXTAUTH_URL -Headers $headers
} catch {
    Write-Warning "Не удалось настроить тариф DeepSeek для Langfuse. Проверьте Project Settings → Models. $($_.Exception.Message)"
}

$env:Langfuse__BaseUrl = $server.NEXTAUTH_URL
$env:Langfuse__ProjectId = $server.LANGFUSE_INIT_PROJECT_ID
$env:Langfuse__SecretKey = $server.LANGFUSE_INIT_PROJECT_SECRET_KEY
$env:Langfuse__UseLite = 'false'
Write-Output "Langfuse готов. Откройте $env:Langfuse__BaseUrl и запускайте API или Evaluations из этого терминала."
