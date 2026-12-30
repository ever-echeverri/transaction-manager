#!/usr/bin/env bash
# Runs TransactionService tests with Coverlet, merges Cobertura outputs and emits its HTML report.
# Prerequisites: .NET SDK and ReportGenerator on PATH
#   dotnet tool install -g dotnet-reportgenerator-globaltool
# If Coverlet cannot copy a DLL on Windows, close the running API and test runner sessions.
# Git Bash on Windows exposes repo paths as "/d/Repositories/..."; paths passed to ReportGenerator
# use cygpath -w when available.

report_path() {
  if command -v cygpath >/dev/null 2>&1; then
    cygpath -w "$1"
  else
    printf '%s' "$1"
  fi
}

set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$ROOT"

RESULTS="${ROOT}/artifacts/TransactionService/coverage-results"
OUTDIR="${ROOT}/artifacts/TransactionService/coverage-html"

# name, csproj, coverlet runsettings
TEST_PROJECTS=(
  "Domain|TransactionService/test/TransactionService.Domain.Test/TransactionService.Domain.Test.csproj|TransactionService/test/TransactionService.Domain.Test/coverlet.domain.runsettings"
  "Application|TransactionService/test/TransactionService.Application.Test/TransactionService.Application.Test.csproj|TransactionService/test/TransactionService.Application.Test/coverlet.application.runsettings"
  "Infrastructure|TransactionService/test/TransactionService.Infrastructure.Test/TransactionService.Infrastructure.Test.csproj|TransactionService/test/TransactionService.Infrastructure.Test/coverlet.infrastructure.runsettings"
  "Api|TransactionService/test/TransactionService.Api.Test/TransactionService.Api.Test.csproj|TransactionService/test/TransactionService.Api.Test/coverlet.api.runsettings"
)

if ! command -v reportgenerator >/dev/null 2>&1; then
  echo "ReportGenerator was not found on PATH. Install it with: dotnet tool install -g dotnet-reportgenerator-globaltool" >&2
  exit 1
fi

rm -rf "${RESULTS}" "${OUTDIR}"

for entry in "${TEST_PROJECTS[@]}"; do
  IFS='|' read -r name proj settings <<< "${entry}"
  echo ">>> TransactionService.${name}"
  dotnet test "${ROOT}/${proj}" \
    --collect:"XPlat Code Coverage" \
    --results-directory "${RESULTS}" \
    --settings "${ROOT}/${settings}"
done

reports=""
while IFS= read -r file; do
  [[ -z "${file}" ]] && continue
  if ! grep -q '<package name=' "${file}"; then
    echo "Skipping Cobertura without packages: ${file}" >&2
    continue
  fi
  resolved="$(report_path "${file}")"
  if [[ -z "${reports}" ]]; then
    reports="${resolved}"
  else
    reports="${reports};${resolved}"
  fi
done < <(find "${RESULTS}" -type f -name coverage.cobertura.xml 2>/dev/null | LC_ALL=C sort)

if [[ -z "${reports}" ]]; then
  echo "No usable coverage.cobertura.xml under ${RESULTS}" >&2
  exit 1
fi

mkdir -p "${OUTDIR}"
reportgenerator \
  "-reports:${reports}" \
  "-targetdir:$(report_path "${OUTDIR}")" \
  "-reporttypes:Html"

echo "TransactionService coverage report: $(report_path "${OUTDIR}/index.html")"
