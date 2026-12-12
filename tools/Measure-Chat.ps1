#requires -Version 7.4
param(
    [string[]]$CaseIds,
    [switch]$All,
    [uri]$BaseUrl = 'http://localhost:5050',
    [ValidateRange(1, 1800)][int]$TimeoutSeconds = 270
)

$ErrorActionPreference = 'Stop'
if ([bool]$All -eq $PSBoundParameters.ContainsKey('CaseIds')) {
    throw 'Укажите либо -CaseIds Q01,Q02, либо -All.'
}
if (!$BaseUrl.IsAbsoluteUri -or $BaseUrl.UserInfo -or $BaseUrl.Query -or $BaseUrl.Fragment -or
    ($BaseUrl.Scheme -ne 'https' -and !($BaseUrl.Scheme -eq 'http' -and $BaseUrl.IsLoopback))) {
    throw 'Нужен адрес HTTPS или локальный HTTP без учётных данных, строки запроса и фрагмента.'
}
$file = Join-Path $PSScriptRoot '../src/AnalyticsAgent/Features/Evaluations/References/typical_queries_open.json'
$cases = Get-Content -LiteralPath $file -Raw | ConvertFrom-Json
$index = @{}
foreach ($case in $cases) { $index[$case.id] = $case }
$ids = if ($All) { $cases.id } else { $CaseIds -split ',' | ForEach-Object { $_.Trim() } }
if (!$ids -or @($ids | Where-Object { !$index.ContainsKey($_) }).Count) {
    throw 'Список пуст или содержит неизвестный идентификатор типового вопроса.'
}
if ($env:METRON_ACCESS_TOKEN -notmatch '\A[A-Za-z0-9._~+/-]+=*\z') {
    throw 'Укажите действующий access token в METRON_ACCESS_TOKEN без префикса Bearer.'
}

function Read-ChatEvent($reader, $timer, $token) {
    $name = ''
    $lines = [Collections.Generic.List[string]]::new()
    while ($null -ne ($line = $reader.ReadLineAsync($token).AsTask().GetAwaiter().GetResult())) {
        if ($line.StartsWith('event:')) { $name = $line.Substring(6).Trim() }
        elseif ($line.StartsWith('data:')) { $lines.Add($line.Substring(5).TrimStart(' ')) }
        elseif ($line.Length -eq 0) {
            if ($name -in 'completed', 'error') {
                $timer.Stop()
                return @{ Name = $name; Data = ($lines -join [Environment]::NewLine | ConvertFrom-Json -AsHashtable) }
            }
            $name = ''
            $lines.Clear()
        }
    }
}

function Measure-ChatCase($client, $endpoint, $case) {
    $json = @{ question = $case.q } | ConvertTo-Json -Compress
    $request = [Net.Http.HttpRequestMessage]::new([Net.Http.HttpMethod]::Post, $endpoint)
    $request.Content = [Net.Http.StringContent]::new($json, [Text.Encoding]::UTF8, 'application/json')
    $response = $reader = $null
    $row = [ordered]@{
        caseId = $case.id; startedAtUtc = [DateTime]::UtcNow.ToString('o')
        status = 'network_error'; httpStatus = $null; sseErrorCode = $null; durationMs = $null
        cacheHit = $null; llmCalls = $null; inputTokens = $null; outputTokens = $null
        cost = $null; costUnit = $null; costLimit = $null; withinBudget = $null
    }
    $deadline = [Threading.CancellationTokenSource]::new([TimeSpan]::FromSeconds($TimeoutSeconds))
    $timer = [Diagnostics.Stopwatch]::StartNew()
    try {
        $response = $client.Send($request, [Net.Http.HttpCompletionOption]::ResponseHeadersRead, $deadline.Token)
        $row.httpStatus = [int]$response.StatusCode
        if (!$response.IsSuccessStatusCode) { $row.status = 'http_error'; return $row }
        $row.status = 'invalid_stream'
        if ($response.Content.Headers.ContentType.MediaType -ne 'text/event-stream') { return $row }
        $reader = [IO.StreamReader]::new($response.Content.ReadAsStream($deadline.Token))
        $terminal = Read-ChatEvent $reader $timer $deadline.Token
        if (!$terminal) { $row.status = 'incomplete'; return $row }
        if ($terminal.Name -eq 'error') {
            $row.sseErrorCode = [int]$terminal.Data.statusCode
            $row.status = 'sse_error'
            return $row
        }
        $usage = $terminal.Data.usage
        if ($null -eq $usage.llmCalls) { return $row }
        foreach ($field in 'llmCalls', 'inputTokens', 'outputTokens') {
            if ($null -ne $usage[$field]) { $row[$field] = [long]$usage[$field] }
        }
        foreach ($field in 'cost', 'costLimit') {
            if ($null -ne $usage[$field]) { $row[$field] = [decimal]$usage[$field] }
        }
        if ($usage.costUnit -is [string] -and $usage.costUnit.Length -le 24) { $row.costUnit = $usage.costUnit }
        if ($usage.withinBudget -is [bool]) { $row.withinBudget = $usage.withinBudget }
        if ($terminal.Data.cacheHit -is [bool]) { $row.cacheHit = $terminal.Data.cacheHit }
        $row.status = 'completed'
    }
    catch {
        # Ответы API и сообщения исключений могут содержать исходные данные.
        if ($deadline.IsCancellationRequested) { $row.status = 'timeout' }
    }
    finally {
        $timer.Stop()
        $row.durationMs = [Math]::Round($timer.Elapsed.TotalMilliseconds, 2)
        if ($reader) { $reader.Dispose() }
        if ($response) { $response.Dispose() }
        $request.Dispose()
        $deadline.Dispose()
    }
    return $row
}

function Get-ChatTotal($items, $field) {
    if (!$items.Count) { return $null }
    $total = 0d
    foreach ($item in $items) {
        if ($null -eq $item[$field]) { return $null }
        $total += [decimal]$item[$field]
    }
    if ($field -eq 'cost') { return $total }
    return [long]$total
}

function Get-ChatPercentile($times, $percentile) {
    if (!$times.Count) { return $null }
    $rank = $percentile * ($times.Count - 1)
    $low = [Math]::Floor($rank)
    $high = [Math]::Ceiling($rank)
    return [Math]::Round($times[$low] + ($rank - $low) * ($times[$high] - $times[$low]), 2)
}

$handler = [Net.Http.HttpClientHandler]::new()
$handler.AllowAutoRedirect = $false
$handler.UseCookies = $false
$handler.UseProxy = !$BaseUrl.IsLoopback
$client = [Net.Http.HttpClient]::new($handler)
try {
    $client.Timeout = [Threading.Timeout]::InfiniteTimeSpan
    $client.DefaultRequestHeaders.Authorization = [Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer', $env:METRON_ACCESS_TOKEN)
    $client.DefaultRequestHeaders.Accept.ParseAdd('text/event-stream')
    $endpoint = $BaseUrl.AbsoluteUri.TrimEnd('/') + '/api/analytics-agent/chat'
    $results = @(foreach ($id in $ids) { Measure-ChatCase $client $endpoint $index[$id] })
}
finally { $client.Dispose() }

$completed = @($results | Where-Object { $_.status -eq 'completed' })
$times = @($completed | ForEach-Object { $_.durationMs } | Sort-Object)
$units = @($completed | ForEach-Object { $_.costUnit } | Sort-Object -Unique)
$n = $times.Count
[ordered]@{
    finishedAtUtc = [DateTime]::UtcNow.ToString('o')
    questions = $results.Count
    completed = $n
    errors = $results.Count - $n
    p50Ms = Get-ChatPercentile $times 0.50
    p95Ms = Get-ChatPercentile $times 0.95
    within10Seconds = @($times | Where-Object { $_ -le 10000 }).Count
    cacheHits = Get-ChatTotal $completed cacheHit
    llmCalls = Get-ChatTotal $completed llmCalls
    inputTokens = Get-ChatTotal $completed inputTokens
    outputTokens = Get-ChatTotal $completed outputTokens
    cost = if ($units.Count -eq 1) { Get-ChatTotal $completed cost }
    costUnit = if ($units.Count -eq 1) { $units[0] }
    results = $results
} | ConvertTo-Json -Depth 4
