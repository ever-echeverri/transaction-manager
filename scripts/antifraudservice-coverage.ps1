# Runs AntiFraudService tests with Coverlet, merges Cobertura outputs and emits its HTML report.
# Prerequisites: .NET SDK and ReportGenerator on PATH
#   dotnet tool install -g dotnet-reportgenerator-globaltool
# If Coverlet cannot copy a DLL on Windows, close the running worker and test runner sessions.
$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $PSScriptRoot
Set-Location $Root

$Results = Join-Path $Root "artifacts/AntiFraudService/coverage-results"
$OutDir = Join-Path $Root "artifacts/AntiFraudService/coverage-html"
$Project = "AntiFraudService/test/AntiFraud.Worker.Test/AntiFraud.Worker.Test.csproj"
$Settings = "AntiFraudService/test/AntiFraud.Worker.Test/coverlet.worker.runsettings"

if (-not (Get-Command reportgenerator -ErrorAction SilentlyContinue)) {
    throw "ReportGenerator was not found on PATH. Install it with: dotnet tool install -g dotnet-reportgenerator-globaltool"
}

Remove-Item -Recurse -Force $Results, $OutDir -ErrorAction SilentlyContinue

Write-Host ">>> AntiFraud.Worker"
dotnet test (Join-Path $Root $Project) `
    --collect:"XPlat Code Coverage" `
    --results-directory $Results `
    --settings (Join-Path $Root $Settings)
if ($LASTEXITCODE -ne 0) {
    throw "dotnet test failed for AntiFraud.Worker"
}

$files = @(Get-ChildItem -LiteralPath $Results -Filter "coverage.cobertura.xml" -Recurse -File -ErrorAction SilentlyContinue |
    Sort-Object FullName)

$parts = [System.Collections.Generic.List[string]]::new()
foreach ($file in $files) {
    $content = Get-Content -Raw -LiteralPath $file.FullName
    if ($content -match '<package\s+name=') {
        $parts.Add($file.FullName)
    }
    else {
        Write-Host "Skipping Cobertura without packages: $($file.FullName)"
    }
}

if ($parts.Count -eq 0) {
    throw "No usable coverage.cobertura.xml under $Results"
}

$reports = [string]::Join(";", $parts)
New-Item -ItemType Directory -Path $OutDir -Force | Out-Null
reportgenerator `
    "-reports:$reports" `
    "-targetdir:$OutDir" `
    "-reporttypes:Html"

Write-Host "AntiFraudService coverage report: $(Join-Path $OutDir 'index.html')"
