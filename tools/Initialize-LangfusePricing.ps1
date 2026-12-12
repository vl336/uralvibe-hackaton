param(
    [Parameter(Mandatory)][ValidateSet('http://localhost:3000', 'http://127.0.0.1:3000')][string]$BaseUrl,
    [Parameter(Mandatory)][hashtable]$Headers
)

$ErrorActionPreference = 'Stop'
$api = "$BaseUrl/api/public/models"
$request = @{ Headers = $Headers; MaximumRedirection = 0; TimeoutSec = 20 }
$name = 'Yandex AI Studio / DeepSeek V4.1 Flash'
$pattern = '^gpt://[^/]+/deepseek-v4[.]1-flash/?$'

# Не перезаписываем цены, которые владелец проекта настроил в Langfuse.
$page = 1
do {
    $models = Invoke-RestMethod @request -Uri "$($api)?scope=PROJECT&limit=100&page=$page"
    if ($name -in $models.data.modelName -or $pattern -in $models.data.matchPattern) { return }
    $page++
} while ($page -le $models.meta.totalPages)

# USD за один токен, синхронный тариф https://aistudio.yandex.ru/ru/docs/ai-studio/pricing
$definition = @{
    modelName = $name
    matchPattern = $pattern
    unit = 'TOKENS'
    pricingTiers = @(@{
        name = 'Standard'
        isDefault = $true
        priority = 0
        conditions = @()
        prices = @{
            input = 0.000002459016
            input_cached_tokens = 0.000000614754
            output = 0.00000409836
        }
    })
}
$body = $definition | ConvertTo-Json -Depth 5
Invoke-RestMethod @request -Uri $api -Method Post -ContentType 'application/json' -Body $body | Out-Null
