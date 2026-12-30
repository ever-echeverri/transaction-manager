# TransactionManager

[![.NET](https://img.shields.io/badge/.NET-11-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![C#](https://img.shields.io/badge/C%23-15-239120?logo=csharp&logoColor=white)](https://learn.microsoft.com/dotnet/csharp/)
[![Angular](https://img.shields.io/badge/Angular-22-DD0031?logo=angular&logoColor=white)](https://angular.dev/)
[![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16-4169E1?logo=postgresql&logoColor=white)](https://www.postgresql.org/)
[![Kafka](https://img.shields.io/badge/Kafka-Event%20Streaming-231F20?logo=apachekafka&logoColor=white)](https://kafka.apache.org/)

Financial transactions processed asynchronously: a Minimal API records them, an independent worker validates them against anti-fraud rules through Kafka, and an Angular app lets users create and follow each transaction.

## Tech stack

| Layer | Versions and tools |
|---|---|
| Backend | .NET 11 (`net11.0`, C# 15), ASP.NET Core Minimal APIs, MediatR 12.4.1, FluentValidation 12, EF Core 11, Npgsql |
| Messaging | Kafka (Confluent.Kafka 2.9), Zookeeper |
| Data | PostgreSQL 16, one database per service |
| Frontend | Angular 22 standalone, Angular Material, RxJS 7, TypeScript 6, Vitest 5 |
| Tests and coverage | xUnit, NSubstitute, FluentAssertions, Coverlet, ReportGenerator, `@vitest/coverage-v8` |
| Local environment | .NET SDK 11.0.101, Node.js 22 or 24, Docker Compose |

## What it does

A transaction starts as `Pending` after synchronous validation (non-empty account UUIDs, amount > 0, valid transfer type `Internal` or `External`). The worker then decides using limits that depend on the transfer type:

| Transfer type | Max per transaction | Max UTC daily total (same source account + type) |
|---|---|---|
| `Internal` | `2000` | `20000` |
| `External` | `1000` | `10000` |

**Approved** when `amount <= individual limit` and `accumulated daily total + amount <= daily limit`. Otherwise **Rejected** with `Transaction amount cannot exceed: <limit>` and/or `Total transactions for the day cannot exceed <limit>` (both joined by `, ` in that order). Limits are inclusive. The daily total and the rejection reasons apply to the same source account and transfer type.

## Services

| Service | Responsibility | Database |
|---|---|---|
| **TransactionService** (`TransactionService/`) | Minimal API: create, list, detail and summary endpoints; publishes `transactions.created`; consumes `transactions.validated` to update status. Swagger and `/health`. | `transaction_service` → `Transactions` |
| **AntiFraudService** (`AntiFraudService/`) | `AntiFraud.Worker`: consumes `transactions.created`, applies anti-fraud rules, saves the assessment and publishes `transactions.validated`. No HTTP. | `antifraud_service` → `FraudAssessments` |
| **Frontend** (`frontend/`) | Angular UI: create, list/filter/sort/paginate, detail and live status tracking. | n/a |

## Architecture

```mermaid
flowchart TB
    UI["Angular 22"]
    API["TransactionService.Api<br/>:5268 / :7159"]
    DB1[("transaction_service")]
    K{{"Kafka :9092"}}
    WORKER["AntiFraud.Worker"]
    DB2[("antifraud_service")]

    UI -->|"REST /api"| API
    API -->|"EF Core"| DB1
    API -->|"transactions.created"| K
    K -->|"transactions.created"| WORKER
    WORKER -->|"EF Core"| DB2
    WORKER -->|"transactions.validated"| K
    K -->|"transactions.validated"| API
```

### Engineering highlights

| Backend | Frontend |
|---|---|
| DDD aggregates and value objects (`Transaction`, `FraudAssessment`, `AccountId`, `Amount`), domain service `AntiFraudRuleService` | Angular 22 standalone, feature-first (`core/`, `shared/`, `features/transactions`) |
| Hexagonal: domain/application ports and infrastructure adapters (EF Core, Kafka) | Lazy-loaded pages via `loadChildren` + `loadComponent` |
| CQRS with MediatR 12 and vertical slices per use case | Angular Material, SCSS theme, responsive layout, executive-style grid |
| Minimal APIs, FluentValidation pipeline, ProblemDetails | RxJS (`switchMap`, 300 ms search debounce, polling) + signals/`OnPush`; zoneless |
| PostgreSQL 16 with one DbContext/migration per service; idempotent worker | Typed `HttpClient` API, English error mapping, Vitest tests |

## Quick start

Requirements: .NET SDK 11 (projects target `net11.0` with C# 15), Node.js 22/24, Docker Desktop. Use one terminal per service.

```bash
# Terminal 0: PostgreSQL (5435, two databases), Kafka (9092), Zookeeper (2181)
cd /d/Repositories/TransactionManager
docker compose up -d

# Terminal 1: TransactionService API
cd /d/Repositories/TransactionManager/TransactionService/src/TransactionService.Api
dotnet run

# Terminal 2: AntiFraudService worker
cd /d/Repositories/TransactionManager/AntiFraudService/src/AntiFraud.Worker
dotnet run

# Terminal 3: Angular frontend
cd /d/Repositories/TransactionManager/frontend
npm install && npm start
```

The Angular dev server calls the API directly at `http://localhost:5268/api` (CORS is already allowed for `http://localhost:4200`). In production `apiUrl` is `/api`. If the API is not running, the UI shows: "The API service is not available. Make sure it is running and try again."

| Access | URL / connection |
|---|---|
| Frontend | http://localhost:4200 |
| Swagger | http://localhost:5268/swagger |
| Health | http://localhost:5268/health |
| API | http://localhost:5268/api |
| PostgreSQL | `localhost:5435` · user/password `transaction_manager` · databases `transaction_service`, `antifraud_service` |
| Kafka | `localhost:9092` |

Both services apply their own `InitialPostgres` migration on startup in `Development`. Compose creates both databases (`infra/postgres/init.sql`) and both Kafka topics (`kafka-init`).

## How to test

| # | Action | Expected |
|---|---|---|
| 1 | Create transaction: source `11111111-1111-4111-8111-111111111111`, target `22222222-2222-4222-8222-222222222222`, type `Internal`, amount `1500` | `Pending` → **Approved** |
| 2 | Create type `Internal` with amount `2500` | **Rejected**: `Transaction amount cannot exceed: 2000` |
| 3 | Create type `External` with amount `1500` | **Rejected**: `Transaction amount cannot exceed: 1000` |
| 4 | Same source account and type `Internal`: 10 transactions of `1900`, then one of `1500` | Last is **Rejected**: `Total transactions for the day cannot exceed 20000` |
| 5 | Same source account and type `External`: 10 transactions of `1000`, then one of `500` | Last is **Rejected**: `Total transactions for the day cannot exceed 10000` |
| 6 | In `/transactions`: search, filter, sort, paginate, open detail, resize | Grid works, auto-refresh while `Pending`, timeline and rejection reason shown |

```bash
# Create via API
curl -X POST http://localhost:5268/api/transactions \
  -H "Content-Type: application/json" \
  -d '{"sourceAccountId":"11111111-1111-4111-8111-111111111111","targetAccountId":"22222222-2222-4222-8222-222222222222","transferType":"Internal","amount":1500}'

# Automated tests
dotnet test TransactionService/TransactionService.sln
dotnet test AntiFraudService/AntiFraudService.sln
cd frontend && npm test && npm run build
```

Unit tests and code coverage commands are in [Tests](#tests).

<details>
<summary>More test data, DB/KaDeck inspection and stop commands</summary>

```powershell
# Case 3 helper: create 10 transactions of 1900 and wait for each result
$body = @{
  sourceAccountId = "55555555-5555-4555-8555-555555555555"
  targetAccountId = "66666666-6666-4666-8666-666666666666"
  transferType    = "Internal"
  amount          = 1900
} | ConvertTo-Json
1..10 | ForEach-Object {
  $tx = Invoke-RestMethod -Method Post -Uri http://localhost:5268/api/transactions -ContentType "application/json" -Body $body
  do { Start-Sleep -Milliseconds 500; $tx = Invoke-RestMethod "http://localhost:5268/api/transactions/$($tx.id)" } while ($tx.status -eq "Pending")
  Write-Host "$($tx.id) -> $($tx.status)"
}
```

- **PostgreSQL:** two connections in DBeaver/pgAdmin: host `localhost`, port `5435`, user/password `transaction_manager`; database `transaction_service` (`Transactions`) or `antifraud_service` (`FraudAssessments`). From a terminal: `docker exec -it transaction-manager-postgres psql -U transaction_manager -d transaction_service` (or `-d antifraud_service`).
- **KaDeck:** connection type Kafka Cluster, bootstrap `localhost:9092`, security `PLAINTEXT`; topics `transactions.created` and `transactions.validated`.
- **Stop:** `Ctrl+C` in each terminal, then `docker compose down`. Use `docker compose down -v` only to reset data.

</details>

## Tests

| Suite | Tests |
|---|---|
| TransactionService Domain + Application + Api + Infrastructure | 103 (35 + 24 + 21 + 23) |
| AntiFraud.Worker Domain + Application + Persistence + Kafka | 60 |
| Frontend (Vitest + jsdom) | 102 |

All backend tests follow Arrange / Act / Asserts Mocks / Asserts callback with NSubstitute for mocks.

### Run tests and open the coverage report

Each area has its own script: it runs that area's tests, generates its HTML report and prints the report path at the end.

```bash
# One-time prerequisite for the backend HTML reports:
dotnet tool install -g dotnet-reportgenerator-globaltool

# TransactionService: Domain, Application, Infrastructure and Api suites
./scripts/transactionservice-coverage.ps1     # PowerShell (from the repository root)
bash scripts/transactionservice-coverage.sh   # Git Bash or WSL
# End of output: TransactionService coverage report: <repo>\artifacts\TransactionService\coverage-html\index.html

# AntiFraudService: AntiFraud.Worker suite
./scripts/antifraudservice-coverage.ps1       # PowerShell (from the repository root)
bash scripts/antifraudservice-coverage.sh     # Git Bash or WSL
# End of output: AntiFraudService coverage report: <repo>\artifacts\AntiFraudService\coverage-html\index.html

# Frontend: Vitest + jsdom suite
./scripts/frontend-coverage.ps1               # PowerShell (from the repository root)
bash scripts/frontend-coverage.sh             # Git Bash or WSL
# End of output: Frontend coverage report: <repo>\frontend\coverage\transaction-manager-frontend\index.html
```

Open the printed path in a browser. Without the scripts (tests only, no HTML):

```bash
# Backend: one solution per service
dotnet test TransactionService/TransactionService.sln
dotnet test AntiFraudService/AntiFraudService.sln

# Frontend (Vitest + jsdom)
cd frontend
npm test
```

`dotnet test` alone does **not** produce an HTML report: it leaves one raw Cobertura XML per test project under `TransactionService/test/<Project>.Test/TestResults/<guid>/coverage.cobertura.xml` and `AntiFraudService/test/AntiFraud.Worker.Test/TestResults/<guid>/coverage.cobertura.xml` (ignored by Git). `npm test` does not enable coverage; `cd frontend && npm run test:coverage` runs the same frontend tests and writes the frontend report directly. Stop the running API/worker first if Windows locks a DLL during the test build.

### Coverage configuration and scope

**Backend:** each test project uses the Coverlet XPlat Code Coverage collector with a `coverlet.*.runsettings` next to its `.csproj` (Cobertura). Every suite of a service instruments all production assemblies of that service, so each service report reflects coverage from its domain, application, infrastructure and API/worker tests together. Excluded as non-unit-testable wiring: EF migrations (`Migrations/**`), `Program.cs`, DI composition (`DependencyInjection/**`), EF design-time factories (`*DbContextFactory.cs`) and Kafka subscriber host wiring (`Subscriber/**`). Raw Cobertura files go to `artifacts/TransactionService/coverage-results/` and `artifacts/AntiFraudService/coverage-results/` (ignored by Git).

**Frontend:** coverage uses `@vitest/coverage-v8` configured in `angular.json` (`src/app/**/*.ts` excluding specs and bootstrap/route wiring: `src/main.ts`, `src/app/app.config.ts`, `app.routes.ts`, `*.routes.ts`, `src/environments/**`). The terminal shows a `text-summary`; next to the HTML report are `lcov.info` and `cobertura-coverage.xml` (ignored by Git).

| Command you run | Where to open the report |
|---|---|
| `./scripts/transactionservice-coverage.ps1` or `bash scripts/transactionservice-coverage.sh` | `artifacts/TransactionService/coverage-html/index.html` |
| `./scripts/antifraudservice-coverage.ps1` or `bash scripts/antifraudservice-coverage.sh` | `artifacts/AntiFraudService/coverage-html/index.html` |
| `./scripts/frontend-coverage.ps1` or `bash scripts/frontend-coverage.sh` | `frontend/coverage/transaction-manager-frontend/index.html` |
| `dotnet test ...` (plain) | No HTML; raw XML only in each `test/.../TestResults/<guid>/coverage.cobertura.xml` |
| `cd frontend && npm test` (plain) | No coverage report |

## Project structure

```text
TransactionManager/
├── TransactionService/
│   ├── TransactionService.sln
│   ├── src/            # Api, Application, Domain, Infrastructure
│   └── test/           # Domain.Test, Application.Test, Api.Test, Infrastructure.Test, Test.Data
├── AntiFraudService/
│   ├── AntiFraudService.sln
│   ├── src/AntiFraud.Worker/  # Domain, Application, MessageBus/Kafka, Persistence, Migrations
│   └── test/AntiFraud.Worker.Test/
├── frontend/
│   └── src/app/{core, shared, features/transactions}
├── docs/{board, business, technical}
├── scripts/{transactionservice,antifraudservice,frontend}-coverage.{ps1,sh}
├── infra/postgres/init.sql
├── docker-compose.yml
└── global.json
```

## Docs

- [`docs/technical/01-architecture-and-api.md`](docs/technical/01-architecture-and-api.md): API contract, events, schema, configuration and architecture details.
- [`docs/business/01-transactions-and-anti-fraud-validation.md`](docs/business/01-transactions-and-anti-fraud-validation.md): business rules and scope.
- [`docs/board/README.md`](docs/board/README.md): stories, decisions and verification record.
- [`frontend/README.md`](frontend/README.md): frontend commands and screens.

Scope note: demo without authentication or multi-tenancy; anti-fraud validation is eventually consistent and the UI polls while a transaction is `Pending`.
