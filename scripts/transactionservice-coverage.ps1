# Runs TransactionService tests with Coverlet, merges Cobertura outputs and emits its HTML report.
# Prerequisites: .NET SDK and ReportGenerator on PATH
#   dotnet tool install -g dotnet-reportgenerator-globaltool
# If Coverlet cannot copy a DLL on Windows, close the running API and test runner sessions.
$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $PSScriptRoot
Set-Location $Root

$Results = Join-Path $Root "artifacts/TransactionService/coverage-results"
$OutDir = Join-Path $Root "artifacts/TransactionService/coverage-html"

$Projects = @(
    @{ Name = "Domain"; Csproj = "TransactionService/test/TransactionService.Domain.Test/TransactionService.Domain.Test.csproj"; Settings = "TransactionService/test/TransactionService.Domain.Test/coverlet.domain.runsettings" },
    @{ Name = "Application"; Csproj = "TransactionService/test/TransactionService.Application.Test/TransactionService.Application.Test.csproj"; Settings = "TransactionService/test/TransactionService.Application.Test/coverlet.application.runsettings" },
    @{ Name = "Infrastructure"; Csproj = "TransactionService/test/TransactionService.Infrastructure.Test/TransactionService.Infrastructure.Test.csproj"; Settings = "TransactionService/test/TransactionService.Infrastructure.Test/coverlet.infrastructure.runsettings" },
    @{ Name = "Api"; Csproj = "TransactionService/test/TransactionService.Api.Test/TransactionService.Api.Test.csproj"; Settings = "TransactionService/test/TransactionService.Api.Test/coverlet.api.runsettings" }
)

if (-not (Get-Command reportgenerator -ErrorAction SilentlyContinue)) {
    throw "ReportGenerator was not found on PATH. Install it with: dotnet tool install -g dotnet-reportgenerator-globaltool"
}

Remove-Item -Recurse -Force $Results, $OutDir -ErrorAction SilentlyContinue

foreach ($project in $Projects) {
    Write-Host ">>> TransactionService.$($project.Name)"
    dotnet test (Join-Path $Root $project.Csproj) `
        --collect:"XPlat Code Coverage" `
        --results-directory $Results `
        --settings (Join-Path $Root $project.Settings)
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet test failed for TransactionService.$($project.Name)"
    }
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

Write-Host "TransactionService coverage report: $(Join-Path $OutDir 'index.html')"
