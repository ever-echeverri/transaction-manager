# TransactionManager — Web UI

Angular 22 app (standalone, Angular Material, SCSS) for operating TransactionManager through the local `TransactionService.Api`. It only calls the HTTP API: never Kafka, the database or infrastructure services.

## Commands

```bash
cd frontend
npm install
npm start          # http://localhost:4200 (calls http://localhost:5268/api directly)
npm run build          # production build
npm test               # unit tests (Vitest, no watch mode)
npm run test:coverage  # unit tests + coverage (text summary + HTML report)
```

From the repository root, `scripts/frontend-coverage.ps1` (PowerShell) or `bash scripts/frontend-coverage.sh` (Git Bash/WSL) run `npm run test:coverage` and print the HTML report path. Coverage uses `@vitest/coverage-v8` (configured in `angular.json`): `src/app/**/*.ts` excluding specs and bootstrap/route wiring (`src/main.ts`, `src/app/app.config.ts`, `app.routes.ts`, `*.routes.ts`, `src/environments/**`). The HTML report is generated at `frontend/coverage/transaction-manager-frontend/index.html`, alongside `lcov.info` and `cobertura-coverage.xml` (ignored by Git).

Requirements: Node `^22.22.3 || ^24.15.0 || ^26.0.0` and the local API on `http://localhost:5268`.

## Screens

| Route | Description |
|---|---|
| `/transactions` (default) | Summary counts and approved/rejected amounts, 300 ms debounced search (Enter or icon forces search), status filter, column sorting, server-side pagination (10 by default; 10, 25, 50 and 100), auto-refresh every 5 s while transactions are pending, loading/empty/error states. |
| `/transactions/new` | Transaction form: source/target accounts (unique identifiers), transfer type (Internal or External with their limits shown), and amount greater than zero. |
| `/transactions/:id` | Detail view with status, accounts, type, amount, dates, rejection reason, lifecycle timeline and automatic polling while pending. |

## Organization

- `src/app/core`: pagination constants, HTTP error mapping and English paginator labels.
- `src/app/shared`: reusable components and validators without domain logic.
- `src/app/features/transactions`: models, data access (`data-access/`), formatting utilities, components and pages; lazy-loaded feature routes.
- `src/environments`: `apiUrl` is `http://localhost:5268/api` in development and `/api` in production.

## Presentation

- Dates: API returns ISO UTC; the UI displays them with `DatePipe` and English locale (`en-US`).
- Amounts: `currency:'COP'` with `en-US` locale; the API receives numbers.
- Errors: ProblemDetails are mapped to clear English messages; infrastructure details are never shown. If the API is not running or unreachable (network error, proxy `ECONNREFUSED`, 502/503/504), the UI shows the standard message: "The API service is not available. Make sure it is running and try again."
- All UI text, validation messages, labels and tests are in English.
