$ErrorActionPreference = 'Stop'

$envPath = Join-Path (Split-Path -Parent $PSScriptRoot) '.env.local'
if (Test-Path -LiteralPath $envPath) {
    Write-Output 'Файл .env.local уже существует.'
    return
}

function New-LocalSecret {
    param([int]$Length = 24)

    $bytes = [byte[]]::new($Length)
    $generator = [Security.Cryptography.RandomNumberGenerator]::Create()
    try {
        $generator.GetBytes($bytes)
    }
    finally {
        $generator.Dispose()
    }

    return [BitConverter]::ToString($bytes).Replace('-', '').ToLowerInvariant()
}

$values = @(
    "METRON_POSTGRES_PASSWORD=$(New-LocalSecret)"
    "LANGFUSE_POSTGRES_PASSWORD=$(New-LocalSecret)"
    "LANGFUSE_CLICKHOUSE_PASSWORD=$(New-LocalSecret)"
    "LANGFUSE_REDIS_PASSWORD=$(New-LocalSecret)"
    "LANGFUSE_MINIO_PASSWORD=$(New-LocalSecret)"
    "LANGFUSE_SALT=$(New-LocalSecret 16)"
    "LANGFUSE_ENCRYPTION_KEY=$(New-LocalSecret 32)"
    "LANGFUSE_NEXTAUTH_SECRET=$(New-LocalSecret 32)"
    'LANGFUSE_USER_EMAIL=metron@localhost.test'
    "LANGFUSE_USER_PASSWORD=$(New-LocalSecret)"
    "LANGFUSE_PUBLIC_KEY=pk-lf-$([guid]::NewGuid())"
    'Langfuse__BaseUrl=http://localhost:3000'
    'Langfuse__ProjectId=metron-local'
    "Langfuse__SecretKey=sk-lf-$([guid]::NewGuid())"
)

$file = [IO.File]::Open($envPath, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write)
try {
    $content = [Text.Encoding]::UTF8.GetBytes(($values + '' -join [Environment]::NewLine))
    $file.Write($content, 0, $content.Length)
}
finally {
    $file.Dispose()
}
Write-Output 'Создан .env.local.'
