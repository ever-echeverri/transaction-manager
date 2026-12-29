# TransactionManager — Web UI

Angular 22 app (standalone, Angular Material, SCSS) for operating TransactionManager through the local `TransactionService.Api`. It only calls the HTTP API: never Kafka, the database or infrastructure services.

## Commands

```bash
cd frontend
npm install
npm start          # http://localhost:4200 with proxy /api -> http://localhost:5268
npm run build      # production build
npm test           # unit tests (Vitest, no watch mode)
```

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
- `src/environments`: `apiUrl` (`/api` in both environments); `proxy.conf.json` forwards `/api` to the local API.

## Presentation

- Dates: API returns ISO UTC; the UI displays them with `DatePipe` and English locale (`en-US`).
- Amounts: `currency:'COP'` with `en-US` locale; the API receives numbers.
- Errors: ProblemDetails are mapped to clear English messages; infrastructure details are never shown.
- All UI text, validation messages, labels and tests are in English.
