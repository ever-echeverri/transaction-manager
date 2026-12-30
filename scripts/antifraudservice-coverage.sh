#!/usr/bin/env bash
# Runs AntiFraudService tests with Coverlet, merges Cobertura outputs and emits its HTML report.
# Prerequisites: .NET SDK and ReportGenerator on PATH
#   dotnet tool install -g dotnet-reportgenerator-globaltool
# If Coverlet cannot copy a DLL on Windows, close the running worker and test runner sessions.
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

RESULTS="${ROOT}/artifacts/AntiFraudService/coverage-results"
OUTDIR="${ROOT}/artifacts/AntiFraudService/coverage-html"
PROJECT="AntiFraudService/test/AntiFraud.Worker.Test/AntiFraud.Worker.Test.csproj"
SETTINGS="AntiFraudService/test/AntiFraud.Worker.Test/coverlet.worker.runsettings"

if ! command -v reportgenerator >/dev/null 2>&1; then
  echo "ReportGenerator was not found on PATH. Install it with: dotnet tool install -g dotnet-reportgenerator-globaltool" >&2
  exit 1
fi

rm -rf "${RESULTS}" "${OUTDIR}"

echo ">>> AntiFraud.Worker"
dotnet test "${ROOT}/${PROJECT}" \
  --collect:"XPlat Code Coverage" \
  --results-directory "${RESULTS}" \
  --settings "${ROOT}/${SETTINGS}"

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

echo "AntiFraudService coverage report: $(report_path "${OUTDIR}/index.html")"
