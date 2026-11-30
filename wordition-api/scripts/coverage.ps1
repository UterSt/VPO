param([switch]$OpenOnly)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
Push-Location $projectRoot
try {
    if ($OpenOnly) {
        $report = Get-ChildItem -Path 'TestResults/*/html/index.html' -File -ErrorAction SilentlyContinue |
            Sort-Object LastWriteTime -Descending | Select-Object -First 1
        if (!$report) { throw 'No HTML report found. Run .\scripts\coverage.ps1 first.' }
        Start-Process -FilePath $report.FullName
        return
    }

    dotnet tool restore
    if ($LASTEXITCODE -ne 0) { throw 'Could not restore ReportGenerator.' }

    $runName = (Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + [Guid]::NewGuid().ToString('N').Substring(0, 8)
    $results = Join-Path $projectRoot "TestResults/$runName"
    dotnet test Wordition.sln --settings tests/coverage.runsettings --collect 'XPlat Code Coverage' --logger 'trx;LogFileName=tests.trx' --results-directory $results -m:1
    $testExit = $LASTEXITCODE

    # Generate the report even when tests expose known defects.
    dotnet reportgenerator "-reports:$results/*/coverage.cobertura.xml" "-targetdir:$results/html" '-reporttypes:Html'
    if ($LASTEXITCODE -ne 0) { throw "Could not generate HTML coverage. Test results: $results" }

    $reportPath = Join-Path $results 'html/index.html'
    Write-Host "Coverage report: $reportPath"
    if ($testExit -ne 0) { Write-Host 'Some tests failed. Coverage is still available; see the test output and tests.trx for failures.' }
    Start-Process -FilePath $reportPath
    exit $testExit
}
finally {
    Pop-Location
}
