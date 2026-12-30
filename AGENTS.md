# TransactionManager: project-specific rules

The shared rules live in `C:\Users\ASUS\.config\opencode\AGENTS.md` (always loaded). This file only adds what is specific to TransactionManager and its exceptions; it does not repeat the architecture or the global conventions. The active project is `D:\Repositories\TransactionManager`.

## Product and domain

- TransactionManager processes financial transactions between accounts with asynchronous anti-fraud validation over Kafka. It is a demo application without authentication, roles, multi-tenancy or Maat license: those are not invented while the scope does not ask for them.
- Two autonomous services, each with its own solution, logic, PostgreSQL database and Kafka adapters (no projects shared between them):
  - `TransactionService` (`TransactionService/`): Minimal API to register, query, list and summarize transactions; publishes `transactions.created`; consumes `transactions.validated` and updates statuses; exposes `/health` and Swagger in `Development`. Database `transaction_service`.
  - `AntiFraudService` (`AntiFraudService/`): `AntiFraud.Worker` contains and runs all anti-fraud validation; consumes `transactions.created`, applies the rules, persists `FraudAssessment` and publishes `transactions.validated`. Database `antifraud_service`.
- Kafka events: `transactions.created` (API -> worker) and `transactions.validated` (worker -> API). In events, statuses/types travel numerically (`Pending=1`, `Approved=2`, `Rejected=3`; `Internal=1`, `External=2`); over HTTP, enums travel as text. Only two transfer types exist: `Internal` and `External`.
- Domain in English (`Transaction`, `FraudAssessment`, `AccountId`, `Amount`, `TransferType`, `Status`). UI, error messages and documentation in clear English.
- **Anti-fraud rule that is not changed without a request:** limits depend on the transfer type and are evaluated per source account + type + UTC day:
  - `Internal`: maximum `2000` per transaction and `20000` accumulated per day.
  - `External`: maximum `1000` per transaction and `10000` accumulated per day.
  - Reasons: `Transaction amount cannot exceed: <limit>` and `Total transactions for the day cannot exceed <limit>`; when both are exceeded they are joined with `, ` in that order. Exact limits are allowed. The worker is idempotent per `transactionId`.
- Do not commit secrets or local environment files.

## Sources of truth

| Topic | Source |
|---|---|
| Overview, diagrams and startup | `README.md` |
| Standard board: stories, scope, criteria and findings (start here) | `docs/board/README.md` |
| Business rules | `docs/business/README.md` |
| Architecture and technical contract | `docs/technical/README.md` |
| External architecture/UI reference | `D:\Repositories\orvics\thoth-app` |

## Backend: TransactionManager-specific

- **.NET 11** (`net11.0`, C# 15), EF Core 11, Npgsql, PostgreSQL 16, MediatR 12.4.1 (no license), FluentValidation 12, Confluent.Kafka 2.9.
- **Two independent solutions with separate `src/` and `test/`:** `TransactionService/TransactionService.sln` (`src/TransactionService.Api`, `.Application`, `.Domain`, `.Infrastructure`; `test/TransactionService.Domain.Test`, `.Application.Test`, `.Test.Data`) and `AntiFraudService/AntiFraudService.sln` (`src/AntiFraud.Worker` with `Domain/`, `Application/Features/Validate/`, `MessageBus/Kafka/`, `Persistence/`, `Migrations/`; `test/AntiFraud.Worker.Test`). Neither references projects from the other; there are no shared projects.
- **Minimal APIs are mandatory** in `TransactionService.Api`: MVC Controllers (`ControllerBase`, `[ApiController]`) are forbidden. Chain: endpoint -> `ISender` -> MediatR handler -> domain/repository -> EF Core.
- **Vertical slices:** use cases in `Features/.../{Case}/` with Command/Query, Handler, Validator and DTO in separate files; one public type per file. Domain: `Entities/{Aggregate}/` with `ValueObjects`, `Enums`, `Events`, `Exceptions`; contracts in `Repositories`/`Services`; shared code in `SharedKernel` (TransactionService) or the worker's own folders.
- **Persistence and separate databases:** `TransactionDbContext` with `Transactions` table in database `transaction_service`; `AntiFraudDbContext` with `FraudAssessments` table in database `antifraud_service`. Each `Program.cs` runs `Database.Migrate()` in `Development` against its own database. Local PostgreSQL from compose runs on `localhost:5435` (user/password `transaction_manager`); overrides via `ConnectionStrings__DefaultConnection`.
- **EF migrations:**

```bash
# From TransactionService/
dotnet ef migrations add DescriptiveName \
  --project src/TransactionService.Infrastructure/TransactionService.Infrastructure.csproj \
  --startup-project src/TransactionService.Api/TransactionService.Api.csproj

# From AntiFraudService/
dotnet ef migrations add DescriptiveName \
  --project src/AntiFraud.Worker/AntiFraud.Worker.csproj
```

  - Create and review `Up`/`Down`; never run `database update`, `database drop` or `migrations remove` without an explicit request. Do not delete `Migrations/` or regenerate `InitialPostgres`. Migrations are applied when each service starts in `Development`.
- **Configuration:** each service's `appsettings.json` is the local canonical file (connection to its PostgreSQL, `Kafka` section); `appsettings.Development.json` stays `{}`. No license or MediatR configuration (sample product not deployed). Real secrets stay out of Git. Do not hardcode brokers, topics or connection strings in code.
- **GET listings:** parameters `page` (1-based), `pageSize` (default 10, cap 100), `searchTerm`, `status`, `sortBy` (whitelist), `sortOrder` (`asc`/`desc`); response `{ items, page, pageSize, totalCount, totalPages }`. Summary at `/api/transactions/summary` with counts and amounts `totalAmount`, `pendingAmount`, `approvedAmount`, `rejectedAmount`. Repository with `CountAsync` + `Skip`/`Take` + whitelist ordering.
- **Full asynchrony:** `async`/`await`, `CancellationToken` propagated, no `.Result`, `.Wait()`, `GetAwaiter().GetResult()` or `async void`.
- **Tests:** xUnit + NSubstitute + FluentAssertions in each solution's test projects; all new or changed domain/application logic carries tests in the same change (happy path and edges).
- **Commands:**

```bash
docker compose up -d
dotnet restore TransactionService/TransactionService.sln
dotnet build TransactionService/TransactionService.sln
dotnet test TransactionService/TransactionService.sln
dotnet build AntiFraudService/AntiFraudService.sln
dotnet test AntiFraudService/AntiFraudService.sln
cd TransactionService/src/TransactionService.Api && dotnet run
cd AntiFraudService/src/AntiFraud.Worker && dotnet run
```

- **Backend coverage:** each test project has `coverlet.collector` and its own `coverlet.*.runsettings` next to the `.csproj` (Cobertura). All suites of a service instrument all production assemblies of that service; non-unit-testable wiring is excluded: `Migrations/**`, `Program.cs`, `DependencyInjection/**`, `*DbContextFactory.cs` and Kafka `Subscriber/**`. `scripts/transactionservice-coverage.ps1` and `.sh` run the 4 TransactionService suites, merge Cobertura and generate `artifacts/TransactionService/coverage-html/index.html`; `scripts/antifraudservice-coverage.ps1` and `.sh` do the same with the AntiFraud.Worker suite into `artifacts/AntiFraudService/coverage-html/index.html`. Both require the global ReportGenerator tool (`dotnet tool install -g dotnet-reportgenerator-globaltool`) and print the report path at the end. Business logic is not excluded.
- **Local Docker Compose (root):** PostgreSQL 16 on `5435` with two databases (`transaction_service` and `antifraud_service`, initialized by `infra/postgres/init.sql`), Kafka on `9092`, Zookeeper on `2181`. Do not use `docker compose down -v` unless requested (it deletes the data volume).

## Frontend: TransactionManager-specific

- Angular 22 standalone, Angular Material, SCSS, feature-first: `frontend/src/app/core`, `shared` and `features/transactions` with `data-access/`; lazy-loaded routes (`loadComponent`). No new NgModules.
- Direct English texts (no Transloco or multi-language); do not expose infrastructure (Kafka, brokers, PostgreSQL, internal paths, logs) in the UI.
- Local: `http://localhost:4200`; `environment.ts` with `apiUrl: 'http://localhost:5268/api'` (direct call, CORS enabled in the API); `environment.prod.ts` with `apiUrl: '/api'`.
- Dates: ISO UTC in the API and `DatePipe` with `en-US` locale on screen; amounts with `currency:'COP'`; do not hardcode offsets or do date arithmetic with `toISOString().slice`.
- Listings: 300 ms debounced search (no "Filter" button; Enter/search icon forces the search), status filter, column sorting with `mat-sort-header`, server-side pagination with `DEFAULT_PAGE_SIZE`/options; zebra/hover; filtering or sorting returns to page 1; loading, empty and error states. Auto-refresh while there are pending transactions, cleaned up with `takeUntilDestroyed()`.
- Angular 22 runs zoneless by default: after async callbacks (HTTP, timers, polling) update the view with signals or `ChangeDetectorRef.markForCheck()`; do not depend on Zone.js.
- Tests: non-trivial logic has `*.spec.ts` next to the file; `npm test` and `npm run build` must pass. Coverage with `npm run test:coverage` (`@vitest/coverage-v8` in `angular.json`; excludes only specs and wiring `main.ts`, `environments/**`, `app.config.ts`, `*.routes.ts`), HTML at `frontend/coverage/transaction-manager-frontend/index.html`; `scripts/frontend-coverage.ps1` and `scripts/frontend-coverage.sh` run the tests, generate the report and print its path.

## Documentation: TransactionManager-specific

- Every delivered or extended feature updates its pair `docs/business/NN-slug.md` + `docs/technical/NN-slug.md` and the indexes `docs/business/README.md` and `docs/technical/README.md`. All documentation is written in English.
- Root `README.md` is the GitHub showcase: up-to-date Mermaid diagrams, verified startup, contracts and links; no filler text or unimplemented features.
- The board is `docs/board/README.md` and stories live there. There is no bugs folder.

## Local environment

- `TransactionService.Api`: HTTP **5268**, HTTPS **7159**; Swagger `/swagger` in `Development`. `AntiFraud.Worker`: no HTTP port.
- Frontend: **http://localhost:4200**.
- PostgreSQL: **5435** (databases `transaction_service` and `antifraud_service`, user/password `transaction_manager`); Kafka: **9092**; Zookeeper: **2181**.
- Before stopping processes or containers, identify that they belong to this project; do not touch PostgreSQL instances from other ecosystem repositories already using 5432-5434.
