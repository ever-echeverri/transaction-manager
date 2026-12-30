# Runs frontend tests with coverage (Vitest v8), generates the HTML report and prints its path.
# Prerequisites: Node.js and `npm install` already run in frontend/.
$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $PSScriptRoot
$Frontend = Join-Path $Root "frontend"
$Report = Join-Path $Frontend "coverage/transaction-manager-frontend/index.html"

Push-Location $Frontend
try {
    npm run test:coverage
    if ($LASTEXITCODE -ne 0) {
        throw "Frontend tests failed."
    }
} finally {
    Pop-Location
}

if (-not (Test-Path $Report)) {
    throw "Frontend coverage report was not generated at $Report"
}

Write-Host "Frontend coverage report: $Report"
