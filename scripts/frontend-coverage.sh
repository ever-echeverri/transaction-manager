#!/usr/bin/env bash
# Runs frontend tests with coverage (Vitest v8), generates the HTML report and prints its path.
# Prerequisites: Node.js and `npm install` already run in frontend/.
# Git Bash on Windows exposes repo paths as "/d/Repositories/..."; printed paths use cygpath -w when available.

report_path() {
  if command -v cygpath >/dev/null 2>&1; then
    cygpath -w "$1"
  else
    printf '%s' "$1"
  fi
}

set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
FRONTEND="${ROOT}/frontend"
REPORT="${FRONTEND}/coverage/transaction-manager-frontend/index.html"

cd "${FRONTEND}"
npm run test:coverage

if [[ ! -f "${REPORT}" ]]; then
  echo "Frontend coverage report was not generated at ${REPORT}" >&2
  exit 1
fi

echo "Frontend coverage report: $(report_path "${REPORT}")"
