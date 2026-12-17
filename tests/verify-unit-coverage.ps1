param(
    [string]$ResultsDir = "TestResults",
    [double]$MinPercent = 60.0
)

$ErrorActionPreference = "Stop"

$coverageFiles = Get-ChildItem -Path $ResultsDir -Recurse -Filter "coverage.cobertura.xml" -ErrorAction SilentlyContinue
if (-not $coverageFiles -or $coverageFiles.Count -eq 0) {
    Write-Error "No coverage.cobertura.xml files found under '$ResultsDir'."
    exit 1
}

$stats = @{}

foreach ($file in $coverageFiles) {
    [xml]$xml = Get-Content -Path $file.FullName
    foreach ($pkg in $xml.coverage.packages.package) {
        $name = [string]$pkg.name
        if ($name -notmatch '\.(Domain|Application)$') {
            continue
        }

        $lines = $xml.SelectNodes("//package[@name='$name']//line")
        $totalLines = $lines.Count
        $coveredLines = ($lines | Where-Object { [int]$_.hits -gt 0 }).Count

        if (-not $stats.ContainsKey($name) -or $coveredLines -gt $stats[$name].Covered) {
            $stats[$name] = [PSCustomObject]@{
                Assembly = $name
                Covered  = $coveredLines
                Total    = $totalLines
            }
        }
    }
}

if ($stats.Count -eq 0) {
    Write-Error "No Domain or Application assemblies found in Cobertura coverage reports."
    exit 1
}

$totalCovered = 0
$totalAll = 0
$failed = $false
$summaryLines = @(
    "### Unit Test Business Logic Coverage (min ${MinPercent}%)",
    "",
    "| Assembly | Covered Lines | Total Lines | Line Coverage |",
    "|---|---:|---:|---:|"
)

Write-Host "=== Business Logic Unit Coverage (Threshold: >= ${MinPercent}%) ==="
foreach ($entry in ($stats.Values | Sort-Object Assembly)) {
    $pct = if ($entry.Total -gt 0) { [math]::Round(($entry.Covered / $entry.Total) * 100.0, 2) } else { 0.0 }
    $totalCovered += $entry.Covered
    $totalAll += $entry.Total

    $status = if ($pct -ge $MinPercent) { "PASS" } else { "FAIL"; $failed = $true }
    $pctStr = $pct.ToString("0.00", [System.Globalization.CultureInfo]::InvariantCulture)
    Write-Host (" [{0}] {1,-34} {2,6}% ({3}/{4})" -f $status, $entry.Assembly, $pctStr, $entry.Covered, $entry.Total)
    $summaryLines += "| $($entry.Assembly) | $($entry.Covered) | $($entry.Total) | $pctStr% |"
}

$overallPct = if ($totalAll -gt 0) { [math]::Round(($totalCovered / $totalAll) * 100.0, 2) } else { 0.0 }
if ($overallPct -lt $MinPercent) {
    $failed = $true
}

$overallStr = $overallPct.ToString("0.00", [System.Globalization.CultureInfo]::InvariantCulture)
Write-Host ("---------------------------------------------------------------")
Write-Host (" Total Business Logic Coverage: {0}% ({1}/{2} lines)" -f $overallStr, $totalCovered, $totalAll)
$summaryLines += "| **Total Business Logic** | **$totalCovered** | **$totalAll** | **$overallStr%** |"

if ($env:GITHUB_STEP_SUMMARY) {
    $summaryLines | Out-File -FilePath $env:GITHUB_STEP_SUMMARY -Encoding utf8 -Append
}

if ($failed) {
    Write-Error "Unit test coverage check failed: required >= ${MinPercent}% per Domain/Application assembly."
    exit 1
}
