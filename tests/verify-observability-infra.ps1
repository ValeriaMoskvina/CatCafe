$ErrorActionPreference = "Stop"

Write-Host "=====================================================" -ForegroundColor Cyan
Write-Host "  Observability Infrastructure Verification " -ForegroundColor Cyan
Write-Host "=====================================================" -ForegroundColor Cyan

$repoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot ".."))
$composePath = [System.IO.Path]::Combine($repoRoot, "deployments", "docker-compose.yml")
$promPath = [System.IO.Path]::Combine($repoRoot, "deployments", "observability", "prometheus.yml")
$otelPath = [System.IO.Path]::Combine($repoRoot, "deployments", "observability", "otel-collector-config.yml")
$fluentBitPath = [System.IO.Path]::Combine($repoRoot, "deployments", "observability", "fluent-bit.conf")
$parsersPath = [System.IO.Path]::Combine($repoRoot, "deployments", "observability", "parsers.conf")
$rmqConfPath = [System.IO.Path]::Combine($repoRoot, "deployments", "rabbitmq", "rabbitmq.conf")
$rmqPluginsPath = [System.IO.Path]::Combine($repoRoot, "deployments", "rabbitmq", "enabled_plugins")

$failures = 0

function Assert-Check($name, $condition, $details) {
    if ($condition) {
        Write-Host " [PASS] $name" -ForegroundColor Green
    } else {
        Write-Host " [FAIL] ${name}: $details" -ForegroundColor Red
        $global:failures++
    }
}

Assert-Check "docker-compose.yml exists" (Test-Path $composePath) "File not found: $composePath"
Assert-Check "prometheus.yml exists" (Test-Path $promPath) "File not found: $promPath"
Assert-Check "otel-collector-config.yml exists" (Test-Path $otelPath) "File not found: $otelPath"
Assert-Check "fluent-bit.conf exists" (Test-Path $fluentBitPath) "File not found: $fluentBitPath"
Assert-Check "parsers.conf exists" (Test-Path $parsersPath) "File not found: $parsersPath"
Assert-Check "rabbitmq.conf exists" (Test-Path $rmqConfPath) "File not found: $rmqConfPath"
Assert-Check "enabled_plugins exists" (Test-Path $rmqPluginsPath) "File not found: $rmqPluginsPath"

$rmqConf = Get-Content $rmqConfPath -Raw
Assert-Check "rabbitmq.conf has prometheus port 15692" ($rmqConf -match "prometheus\.tcp\.port\s*=\s*15692") "Missing prometheus.tcp.port = 15692"

$rmqPlugins = Get-Content $rmqPluginsPath -Raw
Assert-Check "enabled_plugins enables rabbitmq_prometheus" ($rmqPlugins -match "rabbitmq_prometheus") "Missing rabbitmq_prometheus in enabled_plugins"

$promConfig = Get-Content $promPath -Raw
Assert-Check "prometheus.yml has prometheus scrape job" ($promConfig -match "job_name:\s*'prometheus'") "Missing prometheus job"
Assert-Check "prometheus.yml has rabbitmq scrape job on 15692" ($promConfig -match "rabbitmq:15692") "Missing rabbitmq target on port 15692"
Assert-Check "prometheus.yml has otel-collector scrape job on 8889" ($promConfig -match "otel-collector:8889") "Missing otel-collector target on port 8889"

$otelConfig = Get-Content $otelPath -Raw
Assert-Check "otel-collector has OTLP gRPC receiver (4317)" ($otelConfig -match "0\.0\.0\.0:4317") "Missing OTLP gRPC endpoint"
Assert-Check "otel-collector has OTLP HTTP receiver (4318)" ($otelConfig -match "0\.0\.0\.0:4318") "Missing OTLP HTTP endpoint"
Assert-Check "otel-collector has Jaeger exporter (jaeger:4317)" ($otelConfig -match "jaeger:4317") "Missing Jaeger exporter endpoint"
Assert-Check "otel-collector has Prometheus exporter (8889)" ($otelConfig -match "0\.0\.0\.0:8889") "Missing Prometheus exporter endpoint"

# 4.1 Check fluent-bit config
$fluentBitConfig = Get-Content $fluentBitPath -Raw
Assert-Check "fluent-bit.conf targets elasticsearch:9200" ($fluentBitConfig -match "Host\s+elasticsearch" -and $fluentBitConfig -match "Port\s+9200") "Missing elasticsearch:9200 output"
Assert-Check "fluent-bit.conf listens on forward port 24224" ($fluentBitConfig -match "Port\s+24224") "Missing forward input on port 24224"
Assert-Check "fluent-bit.conf parses JSON with catcafe_json" ($fluentBitConfig -match "Parser\s+catcafe_json") "Missing catcafe_json parser"
Assert-Check "fluent-bit.conf ships to Elasticsearch with catcafe-logs prefix" ($fluentBitConfig -match "Logstash_Prefix\s+catcafe-logs") "Missing catcafe-logs prefix"
Assert-Check "fluent-bit.conf suppresses ES8 type name" ($fluentBitConfig -match "Suppress_Type_Name\s+On") "Missing Suppress_Type_Name On"
Assert-Check "fluent-bit.conf replaces dotted keys for ES8" ($fluentBitConfig -match "Replace_Dots\s+On") "Missing Replace_Dots On"

# 5. Validate docker-compose schema with docker-compose config
try {
    $tempOut = [System.IO.Path]::GetTempFileName()
    $tempErr = [System.IO.Path]::GetTempFileName()
    
    $envFile = [System.IO.Path]::Combine($repoRoot, ".env")
    if (-not (Test-Path $envFile)) {
        $envFile = [System.IO.Path]::Combine($repoRoot, ".env.example")
    }

    $cmd = "docker"
    $args = @("compose", "--env-file", $envFile, "-f", $composePath, "config")
    if (-not (Get-Command "docker" -ErrorAction SilentlyContinue)) {
        $cmd = "docker-compose"
        $args = @("--env-file", $envFile, "-f", $composePath, "config")
    }

    $proc = Start-Process -FilePath $cmd -ArgumentList $args -NoNewWindow -PassThru -RedirectStandardOutput $tempOut -RedirectStandardError $tempErr -Wait
    
    $composeOutput = Get-Content $tempOut -Raw
    $exitCode = $proc.ExitCode
    Remove-Item $tempOut -ErrorAction SilentlyContinue
    Remove-Item $tempErr -ErrorAction SilentlyContinue

    Assert-Check "docker-compose config validates successfully" ($exitCode -eq 0) "compose config failed with code $exitCode"

    Assert-Check "Compose has jaeger service" ($composeOutput -match "catcafe-jaeger") "jaeger container missing"
    Assert-Check "Compose exposes Jaeger UI on :16686" ($composeOutput -match "16686") "Jaeger UI port 16686 missing"
    Assert-Check "Compose has prometheus service" ($composeOutput -match "catcafe-prometheus") "prometheus container missing"
    Assert-Check "Compose exposes Prometheus on :9090" ($composeOutput -match "9090") "Prometheus port 9090 missing"
    Assert-Check "Compose has otel-collector service" ($composeOutput -match "catcafe-otel-collector") "otel-collector container missing"
    Assert-Check "Compose has elasticsearch service" ($composeOutput -match "catcafe-elasticsearch") "elasticsearch container missing"
    Assert-Check "Compose exposes Elasticsearch on :9200" ($composeOutput -match "9200") "Elasticsearch port 9200 missing"
    Assert-Check "Compose has kibana service" ($composeOutput -match "catcafe-kibana") "kibana container missing"
    Assert-Check "Compose exposes Kibana on :5601" ($composeOutput -match "5601") "Kibana port 5601 missing"
    Assert-Check "Compose has fluent-bit service" ($composeOutput -match "catcafe-fluent-bit") "fluent-bit container missing"
    Assert-Check "Compose exposes Fluent Bit forward port :24224" ($composeOutput -match "24224") "Fluent Bit port 24224 missing"
    Assert-Check "Compose configures fluentd logging driver" ($composeOutput -match "driver:\s*fluentd") "fluentd logging driver missing"
    Assert-Check "Compose exposes RabbitMQ prometheus port :15692" ($composeOutput -match "15692") "RabbitMQ port 15692 missing"
    Assert-Check "Compose defines prometheus-data volume" ($composeOutput -match "prometheus-data") "prometheus-data volume missing"
    Assert-Check "Compose defines elasticsearch-data volume" ($composeOutput -match "elasticsearch-data") "elasticsearch-data volume missing"
} catch {
    Assert-Check "docker compose execution" $false $_.Exception.Message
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
