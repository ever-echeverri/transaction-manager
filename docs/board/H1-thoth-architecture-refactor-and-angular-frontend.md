# H1 - Backend refactor to Thoth architecture and Angular frontend

**Status:** Delivered - manual validation pending from the user
**Area:** backend · frontend · documentation
**Reference:** `D:\Repositories\orvics\thoth-app`

## 1. Scope

Rework TransactionManager with Thoth's architecture, technology and layout, keeping the existing business logic (financial transactions, asynchronous anti-fraud validation via Kafka and status update) and adding the Angular frontend that does not exist today.

- **Backend:** .NET 11, Minimal APIs, CQRS with MediatR, vertical slices, hexagonal-style layers (`Domain`, `Application`, `Infrastructure`, `Api` + worker), EF Core with PostgreSQL 16, Kafka, Swagger/OpenAPI, health check, incremental migrations and unit tests.
- **Local infrastructure:** `docker-compose.yml` with PostgreSQL 16, Zookeeper and Kafka; the environment starts with `docker compose up -d`.
- **Frontend:** Angular 22 standalone, Angular Material, feature-first, lazy loading, transaction list/detail/create screens with summary, filters, search, sort and paging; unit tests.
- **Documentation:** GitHub README with complete Mermaid diagrams (architecture, flow/events, sequence, data model, states), startup guide, contracts, business rules and the `docs/business` + `docs/technical` pair.
- **Cleanup:** the legacy backend at the root (`TransactionService/`, `AntiFraudService/`) and the versioned SQLite files are removed; the backend lives in `backend/` and the frontend in `frontend/`.

## 2. Business logic kept

1. **Register transaction** (`POST /api/transactions`):
   - `sourceAccountId` and `targetAccountId` are non-empty GUIDs.
   - `amount` must be greater than 0.
   - `transferType`: `Internal` (1), `External` (2), `Payment` (3).
   - The transaction starts in `Pending` status with UTC date (`occurredAtUtc`).
   - The `transactions.created` event is published to Kafka (camelCase).
2. **Anti-fraud validation** (`AntiFraud.Worker`, consumes `transactions.created`):
   - Individual amount greater than **2000** -> rejection with reason `Transaction amount cannot exceed: 2000`.
   - Sum of the UTC day for the same source account (already evaluated transactions) + new amount greater than **20000** -> rejection with reason `Total transactions for the day cannot exceed 20000`.
   - If both apply, it is rejected and the reasons are joined with `, ` in that order.
   - The assessment (`FraudAssessment`) is persisted with status `Approved` or `Rejected`, reason and date; `transactions.validated` is published (`transactionId`, `status`, `rejectionReason`).
   - Redelivery tolerance is added: if an assessment already exists for the `transactionId`, it is skipped without publishing again.
3. **Update status** (`TransactionService`, consumes `transactions.validated`):
   - Looks up the transaction by id; if it does not exist, logs the error and continues.
   - Updates status (`Approved`/`Rejected`) and saves the rejection reason.

## 3. Target architecture

```
backend/
  TransactionManager.sln
  src/Core/TransactionManager.Domain
  src/Core/TransactionManager.Application
  src/Infrastructure/TransactionManager.Infrastructure
  src/Infrastructure/TransactionManager.Api
  src/Infrastructure/TransactionManager.AntiFraud.Worker
  test/UnitTest/TransactionManager.Domain.Test
  test/UnitTest/TransactionManager.Application.Test
  test/UnitTest/TransactionManager.Test.Data
frontend/
  src/app/core, shared, features/transactions
docs/business, docs/technical, docs/board
docker-compose.yml
global.json
```

- A single `TransactionManagerDbContext` in PostgreSQL with tables `Transactions` and `FraudAssessments`; `InitialPostgres` migration; `Database.Migrate()` only in `Development` on API startup.
- Services: HTTP API at `https://localhost:7159` / `http://localhost:5268` (Swagger at `/swagger`); anti-fraud worker without HTTP port.
- Local Kafka at `localhost:9092`; topics `transactions.created` and `transactions.validated`; options in `appsettings.json`.
- API JSON camelCase with enums as string; Kafka events keep numeric status (1/2/3) for contract compatibility.
- Explicit CORS for `http://localhost:4200` and `https://localhost:4200`.
- HTTP contract:
  - `POST /api/transactions` -> 201 with detail and `Location`; 400 with ProblemDetails if input is invalid.
  - `GET /api/transactions/{id}` -> 200 detail; 404 if it does not exist.
  - `GET /api/transactions?page&pageSize&searchTerm&status&sortBy&sortOrder` -> paged `{ items, page, pageSize, totalCount, totalPages }`; `pageSize` capped at 100; `sortBy` whitelist (`createdAtUtc`, `occurredAtUtc`, `amount`, `status`, `transferType`); order `asc`/`desc`.
  - `GET /api/transactions/summary` -> `{ totalCount, pendingCount, approvedCount, rejectedCount, totalAmount }`.
  - `GET /health` -> service and database status.
- Angular frontend at `http://localhost:4200` with `/api` proxy -> `http://localhost:5268`; screens `/transactions` (summary + filterable list), `/transactions/new` (form) and `/transactions/:id` (detail and status tracking); automatic refresh while there are pending transactions.

## 4. Acceptance criteria

- [x] `dotnet build backend/TransactionManager.sln` without errors and `dotnet test backend/TransactionManager.sln` green.
- [x] Domain and application tests cover: valid creation, empty account, invalid amount, individual limit, daily limit, both reasons, approval, status update and non-existent transaction.
- [x] `InitialPostgres` migration present and reviewed; no `database update` or SQLite databases.
- [x] `docker compose config` valid; `README.md` explains `docker compose up -d`, API, worker and frontend startup.
- [x] API uses Minimal APIs, MediatR and vertical slices; no MVC Controllers or legacy use-case interfaces remain.
- [x] Frontend: `npm run build` and `npm test` green; list with search, filter, sort and paging; create and detail working against the contract; consistent and responsive styles.
- [x] README with Mermaid diagrams of architecture, Kafka flow, sequence, data model and states; no filler.
- [x] `docs/business/01-...` + `docs/technical/01-...` pair and indexes updated.
- [x] `verifier` reviews and issues a verdict; findings fixed before closing.
- [x] User manual validation listed (not marked as ✅).

## 5. Tasks by area

### Lead
- Reorganize the repository into `backend/` and `frontend/`; remove legacy; `global.json`; `docker-compose.yml`; `.gitignore`.
- Keep the board and coordinate assignments.
- Write the root README with diagrams and link documentation.
- Update `AGENTS.md` with the final status.

### backend-dev
- Create solution, projects and full code in `backend/`.
- Domain logic, MediatR handlers, validators, repositories, DbContext/PostgreSQL, `InitialPostgres` migration, Kafka publisher/consumers, endpoints, Swagger, health, configuration and Dockerfiles.
- Unit tests in `backend/test/UnitTest/`.
- Assigned documentation: `docs/business/01-transactions-and-anti-fraud-validation.md`, `docs/technical/01-architecture-and-api.md` and update of both indexes.

### frontend-dev
- Create Angular 22 standalone + Material app in `frontend/` with the feature-first structure.
- Screens, HTTP services, proxy, styles, loading/error/empty state handling, unit tests.
- Allowed files: only `frontend/`.

### verifier
- Review the complete change against this document and `AGENTS.md`; run backend and frontend build and tests; verify migration and compose; return a verdict.

## 6. Findings and pending items

- **Verification (round 1):** `MUST CHANGE` for 4 Medium findings and 1 Low. Fixed: source != target rule added by mistake in the form (removed); debounce race when clearing filters; automatic refresh based only on the visible page (now uses `summary.pendingCount`); outdated board status; search wording in the technical documentation.
- **Verification (round 2):** `READY`. No High or Medium findings. 1 non-blocking Low remained (a stale `pendingCount` could keep the refresh active if `/summary` failed), fixed by `lead` in `transactions-list.component.ts`; `npm test` (45/45) and `npm run build` green after the adjustment.
- **Pending user manual validation (not certified):**
  1. `docker compose up -d` and check `postgres` (5435) and `kafka` (9092) healthy.
  2. Start the API in `Development` (applies the `InitialPostgres` migration), open `http://localhost:5268/health` and `http://localhost:5268/swagger`.
  3. Start `TransactionManager.AntiFraud.Worker`.
  4. `cd frontend && npm install && npm start`, open `http://localhost:4200`.
  5. Create a transaction with amount <= 2000 (must end `Approved`); create one with amount > 2000 (must end `Rejected` with its reason); create several until exceeding 20000 in the day to validate the daily limit.
  6. Test search, status filter, column sort, paging and automatic refresh; review the responsive design.
  7. Stop the services and `docker compose down` at the end.
