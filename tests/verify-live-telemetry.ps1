param(
    [string]$ServerUrl = "http://localhost:8080",
    [string]$JaegerUrl = "http://localhost:16686",
    [string]$PrometheusUrl = "http://localhost:9090",
    [string]$GrafanaUrl = "http://localhost:3001",
    [string]$GrafanaUser = "admin",
    [string]$GrafanaPassword = "admin",
    [string]$ElasticsearchUrl = "http://localhost:9200",
    [string]$KibanaUrl = "http://localhost:5601",
    [string]$FluentBitUrl = "http://localhost:2020",
    [int]$TelemetryWaitSeconds = 8
)

$ErrorActionPreference = "Stop"

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host "  A-03: Live End-to-End Observability Verification        " -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan

$script:failures = 0

function Assert-Check {
    param(
        [string]$Name,
        [bool]$Condition,
        [string]$Details = ""
    )

    if ($Condition) {
        Write-Host " [PASS] $Name" -ForegroundColor Green
    } else {
        Write-Host " [FAIL] ${Name}: $Details" -ForegroundColor Red
        $script:failures++
    }
}

function Invoke-JsonGet {
    param(
        [string]$Uri,
        [hashtable]$Headers = @{}
    )

    return Invoke-RestMethod -Method Get -Uri $Uri -Headers $Headers -TimeoutSec 10
}

# 1. Basic endpoint availability
Write-Host "`n--- 1. Checking service & observability endpoints ---" -ForegroundColor Yellow

$endpoints = @(
    @{ Name = "Server /health/live"; Url = "$ServerUrl/health/live" },
    @{ Name = "Server /health/ready"; Url = "$ServerUrl/health/ready" },
    @{ Name = "Server /metrics"; Url = "$ServerUrl/metrics" },
    @{ Name = "Prometheus /-/ready"; Url = "$PrometheusUrl/-/ready" },
    @{ Name = "Jaeger UI"; Url = "$JaegerUrl/" },
    @{ Name = "Grafana /api/health"; Url = "$GrafanaUrl/api/health" },
    @{ Name = "Elasticsearch /_cluster/health"; Url = "$ElasticsearchUrl/_cluster/health" },
    @{ Name = "Kibana /api/status"; Url = "$KibanaUrl/api/status" },
    @{ Name = "Fluent Bit /api/v1/health"; Url = "$FluentBitUrl/api/v1/health" }
)

foreach ($ep in $endpoints) {
    try {
        $resp = Invoke-WebRequest -UseBasicParsing -Uri $ep.Url -TimeoutSec 10
        Assert-Check "$($ep.Name) reachable (HTTP $($resp.StatusCode))" ($resp.StatusCode -ge 200 -and $resp.StatusCode -lt 300) "Status=$($resp.StatusCode)"
    } catch {
        Assert-Check "$($ep.Name) reachable" $false $_.Exception.Message
    }
}

# 2. Live E2E API traffic with explicit X-Correlation-ID
Write-Host "`n--- 2. Running live E2E API flow ---" -ForegroundColor Yellow

$suffix = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
$correlationId = "a03-telemetry-$suffix"
$username = "a03user$suffix"
$email = "a03_$suffix@catcafe.local"
$password = "StrongPass123!"
$token = $null
$catId = $null

try {
    $regBody = @{
        username = $username
        email    = $email
        password = $password
    } | ConvertTo-Json

    $regResp = Invoke-RestMethod -Method Post -Uri "$ServerUrl/api/v1/auth/register" `
        -ContentType "application/json" `
        -Headers @{ "X-Correlation-ID" = $correlationId } `
        -Body $regBody -TimeoutSec 10

    $token = $regResp.token
    Assert-Check "POST /api/v1/auth/register returned JWT" (-not [string]::IsNullOrWhiteSpace($token)) "Empty token"
} catch {
    Assert-Check "POST /api/v1/auth/register" $false $_.Exception.Message
}

if (-not [string]::IsNullOrWhiteSpace($token)) {
    $authHeaders = @{
        "Authorization"    = "Bearer $token"
        "X-Correlation-ID" = $correlationId
    }

    try {
        $catBody = @{
            name      = "Barsik"
            gender    = "Male"
            breed     = "MaineCoon"
            coatColor = "Orange"
            character = "Friendly"
        } | ConvertTo-Json

        $catResp = Invoke-RestMethod -Method Post -Uri "$ServerUrl/api/v1/cats" `
            -ContentType "application/json" `
            -Headers $authHeaders `
            -Body $catBody -TimeoutSec 10

        $catId = $catResp.id
        Assert-Check "POST /api/v1/cats created cat ($catId)" (-not [string]::IsNullOrWhiteSpace($catId)) "Empty cat id"
    } catch {
        Assert-Check "POST /api/v1/cats" $false $_.Exception.Message
    }

    if (-not [string]::IsNullOrWhiteSpace($catId)) {
        try {
            $petResp = Invoke-WebRequest -UseBasicParsing -Method Post -Uri "$ServerUrl/api/v1/cats/$catId/pet" `
                -Headers $authHeaders -TimeoutSec 10
            Assert-Check "POST /api/v1/cats/$catId/pet succeeded" ($petResp.StatusCode -eq 200) "Status=$($petResp.StatusCode)"
        } catch {
            Assert-Check "POST /api/v1/cats/$catId/pet" $false $_.Exception.Message
        }
    }

    try {
        $cafeResp = Invoke-WebRequest -UseBasicParsing -Method Get -Uri "$ServerUrl/api/v1/cafe/cats" `
            -Headers $authHeaders -TimeoutSec 10
        Assert-Check "GET /api/v1/cafe/cats succeeded" ($cafeResp.StatusCode -eq 200) "Status=$($cafeResp.StatusCode)"
    } catch {
        Assert-Check "GET /api/v1/cafe/cats" $false $_.Exception.Message
    }
}

Write-Host "`nWaiting $TelemetryWaitSeconds seconds for Outbox -> RabbitMQ -> Workers -> Jaeger/Prometheus/ES flush..." -ForegroundColor Gray
Start-Sleep -Seconds $TelemetryWaitSeconds

# 3. Verify Jaeger traces
Write-Host "`n--- 3. Verifying Jaeger distributed traces ---" -ForegroundColor Yellow

$foundTraceId = $null
try {
    $servicesResp = Invoke-JsonGet "$JaegerUrl/api/services"
    $services = @($servicesResp.data)
    foreach ($svc in @("catcafe-server", "catcafe-cats-brain", "catcafe-cats-worker")) {
        Assert-Check "Jaeger registered service '$svc'" ($services -contains $svc) "Found services: $($services -join ', ')"
    }

    $tracesResp = Invoke-JsonGet "$JaegerUrl/api/traces?service=catcafe-server&limit=50&lookback=15m"
    $traces = @($tracesResp.data)
    Assert-Check "Jaeger has recent traces for catcafe-server" ($traces.Count -gt 0) "No traces found"

    # Prefer multi-service end-to-end trace (HTTP POST /api/v1/cats -> Outbox -> RabbitMQ -> Brain/Worker -> Server)
    $bestTrace = $null
    $bestScore = -1
    foreach ($t in $traces) {
        $ops = @($t.spans | ForEach-Object { $_.operationName }) -join " "
        $procServices = @($t.processes.PSObject.Properties | ForEach-Object { $_.Value.serviceName } | Select-Object -Unique)
        $score = ($procServices.Count * 100) + @($t.spans).Count
        if ($ops -match "POST.*cats" -or $ops -match "Outbox\.Publish") {
            $score += 50
        }
        if ($score -gt $bestScore) {
            $bestScore = $score
            $bestTrace = $t
        }
    }

    if ($null -ne $bestTrace) {
        $foundTraceId = $bestTrace.traceID
        $traceServices = @($bestTrace.processes.PSObject.Properties | ForEach-Object { $_.Value.serviceName } | Select-Object -Unique)
        $spanCount = @($bestTrace.spans).Count
        Write-Host "  Sample TraceID: $foundTraceId (spans: $spanCount, services: $($traceServices -join ', '))" -ForegroundColor Cyan
        Write-Host "  Jaeger Trace URL: $JaegerUrl/trace/$foundTraceId" -ForegroundColor Cyan
        Assert-Check "Jaeger end-to-end trace spans multiple services ($($traceServices.Count) services, $spanCount spans)" ($traceServices.Count -ge 2) "Only services: $($traceServices -join ', ')"
    }
} catch {
    Assert-Check "Jaeger API query" $false $_.Exception.Message
}

# 4. Verify Prometheus targets & metrics
Write-Host "`n--- 4. Verifying Prometheus targets and metrics ---" -ForegroundColor Yellow

try {
    $targetsResp = Invoke-JsonGet "$PrometheusUrl/api/v1/targets"
    $activeTargets = @($targetsResp.data.activeTargets)
    foreach ($job in @("prometheus", "rabbitmq", "postgres", "otel-collector", "catcafe-server", "cats-brain", "cats-worker")) {
        $target = $activeTargets | Where-Object { $_.labels.job -eq $job } | Select-Object -First 1
        $isUp = ($null -ne $target -and $target.health -eq "up")
        $detail = if ($null -eq $target) { "Target not found" } else { "health=$($target.health), lastError=$($target.lastError)" }
        Assert-Check "Prometheus target '$job' is UP" $isUp $detail
    }

    $promQueries = @(
        "http_requests_total",
        "http_request_duration_seconds_count",
        "background_task_duration_seconds_count",
        "tasks_pending",
        "tasks_pending_total",
        "rabbitmq_queue_messages_ready",
        "pg_stat_database_numbackends"
    )

    foreach ($q in $promQueries) {
        $encoded = [Uri]::EscapeDataString($q)
        $qResp = Invoke-JsonGet "$PrometheusUrl/api/v1/query?query=$encoded"
        $count = @($qResp.data.result).Count
        Assert-Check "Prometheus metric '$q' has series ($count)" ($count -gt 0) "0 series returned"
    }
} catch {
    Assert-Check "Prometheus API query" $false $_.Exception.Message
}

# 5. Verify Grafana datasources & dashboards
Write-Host "`n--- 5. Verifying Grafana datasources and dashboards ---" -ForegroundColor Yellow

try {
    $pair = "${GrafanaUser}:${GrafanaPassword}"
    $basicAuth = [Convert]::ToBase64String([Text.Encoding]::ASCII.GetBytes($pair))
    $grafanaHeaders = @{ Authorization = "Basic $basicAuth" }

    $dsResp = Invoke-JsonGet "$GrafanaUrl/api/datasources" $grafanaHeaders
    $dsNames = @($dsResp | ForEach-Object { $_.name })
    foreach ($ds in @("Prometheus", "Jaeger", "Elasticsearch")) {
        Assert-Check "Grafana datasource '$ds' provisioned" ($dsNames -contains $ds) "Found: $($dsNames -join ', ')"
    }

    foreach ($uid in @("catcafe-http-service", "catcafe-background-tasks", "catcafe-rabbitmq-overview")) {
        try {
            $dash = Invoke-JsonGet "$GrafanaUrl/api/dashboards/uid/$uid" $grafanaHeaders
            Assert-Check "Grafana dashboard '$uid' loaded" ($null -ne $dash.dashboard) "Dashboard missing"
        } catch {
            Assert-Check "Grafana dashboard '$uid' loaded" $false $_.Exception.Message
        }
    }
} catch {
    Assert-Check "Grafana API query" $false $_.Exception.Message
}

# 6. Verify Elasticsearch / Kibana correlated logs
Write-Host "`n--- 6. Verifying Elasticsearch & Kibana correlated logs ---" -ForegroundColor Yellow

try {
    $indicesText = (Invoke-WebRequest -UseBasicParsing -Uri "$ElasticsearchUrl/_cat/indices/catcafe-logs-*?h=index,docs.count" -TimeoutSec 10).Content
    Assert-Check "Elasticsearch has catcafe-logs-* index" (-not [string]::IsNullOrWhiteSpace($indicesText)) "No catcafe-logs-* indices"

    $corrSearch = Invoke-JsonGet "$ElasticsearchUrl/catcafe-logs-*/_search?q=correlationId.keyword:$correlationId&size=10"
    $corrHits = [int]$corrSearch.hits.total.value
    Assert-Check "Elasticsearch indexed logs for correlationId=$correlationId ($corrHits hits)" ($corrHits -gt 0) "0 hits"

    if (-not [string]::IsNullOrWhiteSpace($foundTraceId)) {
        $traceSearch = Invoke-JsonGet "$ElasticsearchUrl/catcafe-logs-*/_search?q=traceId.keyword:$foundTraceId&size=20"
        $traceHits = [int]$traceSearch.hits.total.value
        Assert-Check "Elasticsearch indexed logs for traceId=$foundTraceId ($traceHits hits)" ($traceHits -gt 0) "0 hits"
    }

    $aggBody = '{"size":0,"aggs":{"services":{"terms":{"field":"service.keyword"}}}}'
    $aggResp = Invoke-RestMethod -Method Post -Uri "$ElasticsearchUrl/catcafe-logs-*/_search" `
        -ContentType "application/json" -Body $aggBody -TimeoutSec 10
    $loggedServices = @($aggResp.aggregations.services.buckets | ForEach-Object { $_.key })
    foreach ($svc in @("catcafe-server", "catcafe-cats-brain", "catcafe-cats-worker")) {
        Assert-Check "Elasticsearch has logs from '$svc'" ($loggedServices -contains $svc) "Found services: $($loggedServices -join ', ')"
    }
} catch {
    Assert-Check "Elasticsearch log verification" $false $_.Exception.Message
}

Write-Host "`n==========================================================" -ForegroundColor Cyan
Write-Host "  Useful URLs for Course Defense Screenshots:" -ForegroundColor Cyan
Write-Host "  - CorrelationId used: $correlationId" -ForegroundColor White
if (-not [string]::IsNullOrWhiteSpace($foundTraceId)) {
    Write-Host "  - Jaeger Trace:  $JaegerUrl/trace/$foundTraceId" -ForegroundColor White
}
Write-Host "  - Prometheus:    $PrometheusUrl/targets" -ForegroundColor White
Write-Host "  - Grafana HTTP:  $GrafanaUrl/d/catcafe-http-service" -ForegroundColor White
Write-Host "  - Grafana Tasks: $GrafanaUrl/d/catcafe-background-tasks" -ForegroundColor White
Write-Host "  - Grafana RMQ:   $GrafanaUrl/d/catcafe-rabbitmq-overview" -ForegroundColor White
Write-Host "  - Kibana:        $KibanaUrl/app/discover" -ForegroundColor White
Write-Host "==========================================================" -ForegroundColor Cyan

if ($script:failures -eq 0) {
    Write-Host " All live telemetry checks PASSED! " -ForegroundColor Green
    exit 0
} else {
    Write-Host " Live telemetry verification finished with $($script:failures) failure(s). " -ForegroundColor Red
    exit 1
}
