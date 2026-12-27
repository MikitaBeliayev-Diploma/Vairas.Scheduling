param(
    [switch]$SkipIntegration,
    [string]$Configuration = 'Release'
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path

# Reads the coverage of one assembly from the report the coverage collector wrote under $results.
function Get-Coverage([string]$results, [string]$assembly) {
    # TRX also copies attachments under <machine>/In; read the collector output, once.
    $reports = @(Get-ChildItem -LiteralPath $results -Directory | ForEach-Object {
        Get-ChildItem -LiteralPath $_.FullName -File -Filter coverage.cobertura.xml
    })
    if ($reports.Count -ne 1) { throw "Expected exactly one fresh coverage report in $results." }
    [xml]$report = Get-Content -Raw -LiteralPath $reports[0].FullName
    $package = @($report.coverage.packages.package | Where-Object name -eq $assembly)
    if ($package.Count -ne 1) { throw "Coverage missing for $assembly." }
    $rate = [double]::Parse($package[0].'line-rate', [Globalization.CultureInfo]::InvariantCulture)
    return [ordered]@{
        assembly         = $assembly
        unitLineCoverage = $rate
        branchCoverage   = $package[0].'branch-rate'
        report           = $reports[0].FullName
    }
}

# Reads how many tests a run executed, passed, failed and skipped.
function Get-Counters([string]$trx) {
    [xml]$result = Get-Content -Raw -LiteralPath $trx
    $node = $result.TestRun.ResultSummary.Counters
    return [ordered]@{
        executed = [int]$node.executed
        passed   = [int]$node.passed
        failed   = [int]$node.failed
        skipped  = [int]$node.notExecuted
    }
}

Push-Location $root
try {
    # Every run writes into a folder of its own, so a report of an earlier run is never taken for a fresh one.
    $run = Join-Path 'evidence' ('run-' + [Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Force -Path $run | Out-Null

    # Without the sources of the neighbouring services the four-service tests are left out of the build.
    $properties = @()
    if ($SkipIntegration) { $properties = @('-p:EnableServiceIntegrationTests=false') }

    dotnet restore Vairas.Scheduling.slnx @properties
    if ($LASTEXITCODE) { throw 'Restore/security audit failed.' }
    dotnet tool restore
    if ($LASTEXITCODE) { throw 'Tool restore failed.' }
    dotnet build Vairas.Scheduling.slnx -c $Configuration --no-restore @properties --nologo
    if ($LASTEXITCODE) { throw 'Build failed.' }
    dotnet ef migrations has-pending-model-changes --project Vairas.Scheduling.Persistence --startup-project Vairas.Scheduling.Persistence --configuration $Configuration --no-build
    if ($LASTEXITCODE) { throw 'EF model differs from the migration snapshot.' }

    # Unit tests need no Docker: Domain and Business have their own projects, the API project has a few of its own.
    $domain = Join-Path $run 'domain'
    dotnet test Vairas.Scheduling.Domain.Tests -c $Configuration --no-build --no-restore --settings coverage.runsettings --collect:'XPlat Code Coverage' --logger 'trx;LogFileName=unit.trx' --results-directory $domain --nologo
    if ($LASTEXITCODE) { throw 'Domain unit tests failed.' }
    $business = Join-Path $run 'business'
    dotnet test Vairas.Scheduling.Business.Tests -c $Configuration --no-build --no-restore --settings coverage.runsettings --collect:'XPlat Code Coverage' --logger 'trx;LogFileName=unit.trx' --results-directory $business --nologo
    if ($LASTEXITCODE) { throw 'Business unit tests failed.' }
    $apiUnit = Join-Path $run 'api-unit'
    dotnet test Vairas.Scheduling.Tests -c $Configuration --no-build --no-restore @properties --filter 'TestCategory=Unit' --logger 'trx;LogFileName=unit.trx' --results-directory $apiUnit --nologo
    if ($LASTEXITCODE) { throw 'API unit tests failed.' }

    # Each layer is measured by its own unit tests: Domain by Domain.Tests, Business by Business.Tests.
    $metrics = @(
        (Get-Coverage $business 'Vairas.Scheduling.Business'),
        (Get-Coverage $domain 'Vairas.Scheduling.Domain')
    )
    foreach ($metric in $metrics) {
        if ($metric.unitLineCoverage -lt 0.70) {
            throw "$($metric.assembly) unit line coverage below 70%: $($metric.unitLineCoverage)"
        }
    }

    $unit = [ordered]@{
        domain   = Get-Counters (Join-Path $domain 'unit.trx')
        business = Get-Counters (Join-Path $business 'unit.trx')
        api      = Get-Counters (Join-Path $apiUnit 'unit.trx')
    }
    foreach ($name in $unit.Keys) {
        if ($unit[$name].executed -lt 1) { throw "No $name unit tests executed." }
    }

    $integrationCounters = 'NOT RUN'
    if (!$SkipIntegration) {
        # The API and the database rules on PostgreSQL in a container, with the neighbouring services running beside.
        $integration = Join-Path $run 'integration'
        dotnet test Vairas.Scheduling.Tests -c $Configuration --no-build --no-restore --filter 'TestCategory=Integration' --logger 'trx;LogFileName=integration.trx' --results-directory $integration --nologo
        if ($LASTEXITCODE) { throw 'PostgreSQL/HTTP integration tests failed.' }
        $integrationCounters = Get-Counters (Join-Path $integration 'integration.trx')
        if ($integrationCounters.executed -lt 1) { throw 'No integration tests executed.' }
    }

    $table = ($metrics | ForEach-Object {
        '<tr><td>' + [System.Net.WebUtility]::HtmlEncode($_.assembly) + '</td><td>' + ('{0:P2}' -f $_.unitLineCoverage) + '</td></tr>'
    }) -join ''
    '<!doctype html><html lang="en"><meta charset="utf-8"><title>Scheduling unit coverage</title><h1>Scheduling unit coverage</h1><p>Measured by Coverlet; each assembly by the unit tests of its own test project. Minimum line coverage per assembly: 70%.</p><table><tr><th>Assembly</th><th>Line coverage</th></tr>' + $table + '</table></html>' | Set-Content -Encoding UTF8 (Join-Path $run 'coverage.html')

    $summary = [ordered]@{
        checkedAt   = [DateTimeOffset]::UtcNow.ToString('O')
        sdk         = (dotnet --version)
        coverage    = $metrics
        unit        = $unit
        integration = $integrationCounters
        production  = 'Not deployed'
    }
    $summary | ConvertTo-Json -Depth 8 | Set-Content -Encoding UTF8 (Join-Path $run 'summary.json')
    Write-Output ($summary | ConvertTo-Json -Depth 8)
} finally { Pop-Location }
