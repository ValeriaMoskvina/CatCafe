$ErrorActionPreference = "Stop"

Write-Host "=====================================================" -ForegroundColor Cyan
Write-Host "  Step 0.1: Observability Infrastructure Verification " -ForegroundColor Cyan
Write-Host "=====================================================" -ForegroundColor Cyan

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$composePath = Join-Path $repoRoot "deployments\docker-compose.yml"
$promPath = Join-Path $repoRoot "deployments\observability\prometheus.yml"
$otelPath = Join-Path $repoRoot "deployments\observability\otel-collector-config.yml"
$rmqConfPath = Join-Path $repoRoot "deployments\rabbitmq\rabbitmq.conf"
$rmqPluginsPath = Join-Path $repoRoot "deployments\rabbitmq\enabled_plugins"

$failures = 0

function Assert-Check($name, $condition, $details) {
    if ($condition) {
        Write-Host " [PASS] $name" -ForegroundColor Green
    } else {
        Write-Host " [FAIL] ${name}: $details" -ForegroundColor Red
        $global:failures++
    }
}

# 1. Check file existence
Assert-Check "docker-compose.yml exists" (Test-Path $composePath) "File not found: $composePath"
Assert-Check "prometheus.yml exists" (Test-Path $promPath) "File not found: $promPath"
Assert-Check "otel-collector-config.yml exists" (Test-Path $otelPath) "File not found: $otelPath"
Assert-Check "rabbitmq.conf exists" (Test-Path $rmqConfPath) "File not found: $rmqConfPath"
Assert-Check "enabled_plugins exists" (Test-Path $rmqPluginsPath) "File not found: $rmqPluginsPath"

# 2. Check rabbitmq config
$rmqConf = Get-Content $rmqConfPath -Raw
Assert-Check "rabbitmq.conf has prometheus port 15692" ($rmqConf -match "prometheus\.tcp\.port\s*=\s*15692") "Missing prometheus.tcp.port = 15692"

$rmqPlugins = Get-Content $rmqPluginsPath -Raw
Assert-Check "enabled_plugins enables rabbitmq_prometheus" ($rmqPlugins -match "rabbitmq_prometheus") "Missing rabbitmq_prometheus in enabled_plugins"

# 3. Check prometheus.yml
$promConfig = Get-Content $promPath -Raw
Assert-Check "prometheus.yml has prometheus scrape job" ($promConfig -match "job_name:\s*'prometheus'") "Missing prometheus job"
Assert-Check "prometheus.yml has rabbitmq scrape job on 15692" ($promConfig -match "rabbitmq:15692") "Missing rabbitmq target on port 15692"
Assert-Check "prometheus.yml has otel-collector scrape job on 8889" ($promConfig -match "otel-collector:8889") "Missing otel-collector target on port 8889"

# 4. Check otel-collector-config.yml
$otelConfig = Get-Content $otelPath -Raw
Assert-Check "otel-collector has OTLP gRPC receiver (4317)" ($otelConfig -match "0\.0\.0\.0:4317") "Missing OTLP gRPC endpoint"
Assert-Check "otel-collector has OTLP HTTP receiver (4318)" ($otelConfig -match "0\.0\.0\.0:4318") "Missing OTLP HTTP endpoint"
Assert-Check "otel-collector has Jaeger exporter (jaeger:4317)" ($otelConfig -match "jaeger:4317") "Missing Jaeger exporter endpoint"
Assert-Check "otel-collector has Prometheus exporter (8889)" ($otelConfig -match "0\.0\.0\.0:8889") "Missing Prometheus exporter endpoint"

# 5. Validate docker-compose schema with docker-compose config
try {
    $tempOut = [System.IO.Path]::GetTempFileName()
    $tempErr = [System.IO.Path]::GetTempFileName()
    $proc = Start-Process -FilePath "docker-compose" -ArgumentList "-f `"$composePath`" config" -NoNewWindow -PassThru -RedirectStandardOutput $tempOut -RedirectStandardError $tempErr -Wait
    
    $composeOutput = Get-Content $tempOut -Raw
    $exitCode = $proc.ExitCode
    Remove-Item $tempOut -ErrorAction SilentlyContinue
    Remove-Item $tempErr -ErrorAction SilentlyContinue

    Assert-Check "docker-compose config validates successfully" ($exitCode -eq 0) "docker-compose config failed with code $exitCode"

    Assert-Check "Compose has jaeger service" ($composeOutput -match "catcafe-jaeger") "jaeger container missing"
    Assert-Check "Compose exposes Jaeger UI on :16686" ($composeOutput -match "16686") "Jaeger UI port 16686 missing"
    Assert-Check "Compose has prometheus service" ($composeOutput -match "catcafe-prometheus") "prometheus container missing"
    Assert-Check "Compose exposes Prometheus on :9090" ($composeOutput -match "9090") "Prometheus port 9090 missing"
    Assert-Check "Compose has otel-collector service" ($composeOutput -match "catcafe-otel-collector") "otel-collector container missing"
    Assert-Check "Compose has elasticsearch service" ($composeOutput -match "catcafe-elasticsearch") "elasticsearch container missing"
    Assert-Check "Compose exposes Elasticsearch on :9200" ($composeOutput -match "9200") "Elasticsearch port 9200 missing"
    Assert-Check "Compose has kibana service" ($composeOutput -match "catcafe-kibana") "kibana container missing"
    Assert-Check "Compose exposes Kibana on :5601" ($composeOutput -match "5601") "Kibana port 5601 missing"
    Assert-Check "Compose exposes RabbitMQ prometheus port :15692" ($composeOutput -match "15692") "RabbitMQ port 15692 missing"
    Assert-Check "Compose defines prometheus-data volume" ($composeOutput -match "prometheus-data") "prometheus-data volume missing"
    Assert-Check "Compose defines elasticsearch-data volume" ($composeOutput -match "elasticsearch-data") "elasticsearch-data volume missing"
} catch {
    Assert-Check "docker-compose execution" $false $_.Exception.Message
}

Write-Host "=====================================================" -ForegroundColor Cyan
if ($failures -eq 0) {
    Write-Host " All verification checks PASSED successfully! " -ForegroundColor Green
    Write-Host "=====================================================" -ForegroundColor Cyan
    exit 0
} else {
    Write-Host " Verification FAILED with $failures error(s). " -ForegroundColor Red
    Write-Host "=====================================================" -ForegroundColor Cyan
    exit 1
}
