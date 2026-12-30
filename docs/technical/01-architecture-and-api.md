# 01 - Architecture and API

## Architecture

Two autonomous .NET 11 (C# 15) services, each with its own solution, its own domain and application logic, its own PostgreSQL database and its own Kafka adapters. Neither solution references projects from the other one and there are no shared projects between services. Each service uses hexagonal architecture, vertical slices and CQRS with MediatR 12.4.1 (without a license or license configuration).

### TransactionService

Solution `TransactionService/TransactionService.sln`. Records transactions (Minimal API), provides paginated detail, list and summary queries, publishes `transactions.created` and consumes `transactions.validated` to update status and reason.

| Project | Responsibility |
|---|---|
| `TransactionService.Domain` | `Transaction` entity, `AccountId` and `Amount` values, enums, integration events (`TransactionCreatedEvent`, `TransactionValidatedEvent`), exceptions, repository interfaces, unit of work, summary and event publisher. |
| `TransactionService.Application` | Use cases in `Features/Transactions/{Create,UpdateStatus,GetById,List,Summary}`. Each case separates Command/Query, Handler, Validator and DTO. `Features/Common/ValidationBehavior` runs FluentValidation in the MediatR pipeline. |
| `TransactionService.Infrastructure` | `TransactionDbContext` (Npgsql/PostgreSQL) with EF configuration, `TransactionRepository`, `UnitOfWork` and design-time `TransactionDbContextFactory`; Kafka options and publisher/consumer in `Messaging/Kafka/{Publisher,Subscriber}`; JSON serialization; `Migrations/` and dependency registration. |
| `TransactionService.Api` | Minimal APIs, Swagger in `Development`, CORS, ProblemDetails, `/health` and hosts the consumer of `transactions.validated`. Runs `Database.Migrate()` in `Development`. |
| `TransactionService.Domain.Test` | Tests for the `Transaction` domain. |
| `TransactionService.Application.Test` | Tests for handlers and validators with NSubstitute. |
| `TransactionService.Api.Test` | Tests for endpoints (WebApplicationFactory + EF InMemory), health and `ExceptionHandlingMiddleware`. |
| `TransactionService.Infrastructure.Test` | Tests for `TransactionRepository`, `UnitOfWork`, pagination/sorting, summary and InMemory DbContext. |
| `TransactionService.Test.Data` | Mother objects and `FixedTimeProvider` for tests. |

### AntiFraudService

Solution `AntiFraudService/AntiFraudService.sln`. It owns all anti-fraud validation: consumes `transactions.created`, applies the rules, persists `FraudAssessment` and publishes `transactions.validated`.

| Project / folder | Responsibility |
|---|---|
| `AntiFraud.Worker` | Single `Microsoft.NET.Sdk.Worker` project with its logic in folders: `Domain` (`FraudAssessment`, `AntiFraudRuleService`, `FraudEvaluationResult`, value objects, enums, events, repository and publisher interfaces), `Application/Features/Validate` (Command, Handler, Validator, result) and `Application/Common` (`ValidationBehavior`), `MessageBus/Kafka/{Publisher,Subscriber}` (consumer of `transactions.created`, publisher of `transactions.validated`, options and serialization), `Persistence` (`AntiFraudDbContext`, configurations, `FraudAssessmentRepository`, `UnitOfWork` and design-time `AntiFraudDbContextFactory`) and `Migrations`. Runs `Database.Migrate()` in `Development`. |
| `AntiFraud.Worker.Test` | Own tests for anti-fraud rules, `FraudAssessment` and validation handler (including idempotency). |

Request flow: endpoint (`MapGet`/`MapPost`) → `ISender` → MediatR handler → domain/repository → EF Core. Consumers open a scope per message, resolve `ISender` and run the corresponding use case. Domain interfaces are implemented in each service and registered in its `Program.cs` or dependency extension.

## Domain and persistence

Each service has its own `DbContext` and its own PostgreSQL database:

| Service | DbContext | Database | Table |
|---|---|---|---|
| TransactionService | `TransactionDbContext` | `transaction_service` | `Transactions` |
| AntiFraudService | `AntiFraudDbContext` | `antifraud_service` | `FraudAssessments` |

### `Transactions` (database `transaction_service`)

| Column | PostgreSQL type | Notes |
|---|---|---|
| `Id` | `uuid` | PK, generated in the domain. |
| `SourceAccountId` | `uuid` | Mandatory. |
| `TargetAccountId` | `uuid` | Mandatory. |
| `Amount` | `numeric(18,2)` | Greater than zero. |
| `TransferType` | `character varying(20)` | `Internal` or `External`. |
| `Status` | `character varying(20)` | `Pending`, `Approved`, `Rejected`. |
| `OccurredAtUtc` | `timestamp with time zone` | UTC occurrence date. |
| `CreatedAtUtc` | `timestamp with time zone` | UTC recording date. |
| `UpdatedAtUtc` | `timestamp with time zone` | UTC last update date. |
| `RejectionReason` | `character varying(500)` | Null unless rejected. |

Indexes: `IX_Transactions_CreatedAtUtc` and `IX_Transactions_Status`.

### `FraudAssessments` (database `antifraud_service`)

| Column | PostgreSQL type | Notes |
|---|---|---|
| `TransactionId` | `uuid` | PK; guarantees one evaluation per transaction. |
| `SourceAccountId` | `uuid` | Evaluated source account. |
| `Amount` | `numeric(18,2)` | Evaluated amount. |
| `TransferType` | `character varying(20)` | Evaluated type: `Internal` or `External`. |
| `Status` | `character varying(20)` | `Approved` or `Rejected`. |
| `OccurredAtUtc` | `timestamp with time zone` | UTC date of the transaction. |
| `EvaluatedAtUtc` | `timestamp with time zone` | UTC date of the evaluation. |
| `RejectionReason` | `character varying(500)` | Null if approved. |

Index: `IX_FraudAssessments_SourceAccountId_TransferType_OccurredAtUtc`.

`AccountId` and `Amount` are value objects validated at creation (`Source account ID cannot be empty.`, `Target account ID cannot be empty.`, `Transaction amount must be greater than zero.`). Dates are persisted in UTC (`timestamp with time zone`).

### Migrations

Each service has its migrations and snapshot in its own project:

- `TransactionService/src/TransactionService.Infrastructure/Migrations/` (context `TransactionDbContext`): `InitialPostgres`.
- `AntiFraudService/src/AntiFraud.Worker/Migrations/` (context `AntiFraudDbContext`): `InitialPostgres` and `AddTransferTypeToFraudAssessments` (`TransferType` column and index by account, type and date).

Each `Program.cs` runs `Database.Migrate()` only when the environment is `Development`: the API against `transaction_service` and the worker against `antifraud_service`. Neither `database update` nor `database drop` is run from tools; the user applies migrations by starting each service in `Development`. The design-time `*DbContextFactory` classes read `ConnectionStrings:DefaultConnection` from the service's `appsettings.json` or from the environment variable `ConnectionStrings__DefaultConnection`.

```bash
# From TransactionService/
dotnet ef migrations add DescriptiveName \
  --project src/TransactionService.Infrastructure/TransactionService.Infrastructure.csproj \
  --startup-project src/TransactionService.Api/TransactionService.Api.csproj

# From AntiFraudService/
dotnet ef migrations add DescriptiveName \
  --project src/AntiFraud.Worker/AntiFraud.Worker.csproj
```

`dotnet-ef` 11.0.1 is required (compatible with EF Core 11).

## HTTP contract

Service `TransactionService.Api`. Local base: `https://localhost:7159` and `http://localhost:5268`. JSON in `camelCase`; enums are serialized as text (`Internal`, `Pending`, `Approved`, …). CORS allowed for `http://localhost:4200` and `https://localhost:4200`. Swagger at `/swagger` when the environment is `Development`.

### `POST /api/transactions`

Records a `Pending` transaction and publishes `transactions.created`. Responds `201` with `Location: /api/transactions/{id}` and the detail.

```json
{
  "sourceAccountId": "11111111-1111-1111-1111-111111111111",
  "targetAccountId": "22222222-2222-2222-2222-222222222222",
  "transferType": "Internal",
  "amount": 150.5
}
```

Response (`201`):

```json
{
  "id": "0f0b7d5e-3a51-4b2d-9e1b-2b1f7f7f0001",
  "sourceAccountId": "11111111-1111-1111-1111-111111111111",
  "targetAccountId": "22222222-2222-2222-2222-222222222222",
  "transferType": "Internal",
  "amount": 150.5,
  "status": "Pending",
  "occurredAtUtc": "2026-04-20T15:00:00Z",
  "createdAtUtc": "2026-04-20T15:00:00Z",
  "updatedAtUtc": "2026-04-20T15:00:00Z",
  "rejectionReason": null
}
```

Validation errors (`400` ProblemDetails): empty accounts, amount less than or equal to zero, nonexistent transfer type or invalid body. If Kafka is not available, the error is logged and the transaction is still created.

### `GET /api/transactions/{id}`

`200` with the detail (`TransactionDto`); `404` ProblemDetails if it does not exist.

### `GET /api/transactions`

Query parameters:

| Parameter | Rule |
|---|---|
| `page` | 1-based; less than 1 is normalized to 1. |
| `pageSize` | Default 10; less than or equal to 0 uses 10; cap 100. |
| `searchTerm` | Optional text; it is trimmed. Searches by transaction or account identifier (full GUID), by type/status name and by rejection reason (case-insensitive). |
| `status` | Optional: `Pending`, `Approved` or `Rejected`; an invalid value responds `400` ProblemDetails. |
| `sortBy` | Whitelist: `createdAtUtc` (default), `occurredAtUtc`, `amount`, `status`, `transferType`; a value outside the list uses `createdAtUtc`. |
| `sortOrder` | `asc` or `desc` (default `desc`). |

Response:

```json
{
  "items": [ { "id": "…", "status": "Approved", "amount": 150.5 } ],
  "page": 1,
  "pageSize": 10,
  "totalCount": 1,
  "totalPages": 1
}
```

The repository runs `CountAsync`, sorts by the allowed column and applies `Skip`/`Take`. Type/status search compares against the English enum names (`Pending`, `Approved`, `Rejected`, `Internal`, `External`) and free text is compared with `ILike` on `RejectionReason` (also in English); full GUIDs are compared as `uuid`, so the query translates into PostgreSQL without column conversions.

### `GET /api/transactions/summary`

```json
{
  "totalCount": 10,
  "pendingCount": 2,
  "approvedCount": 5,
  "rejectedCount": 3,
  "totalAmount": 12345.67,
  "pendingAmount": 1500.00,
  "approvedAmount": 8000.00,
  "rejectedAmount": 2845.67
}
```

`totalAmount` sums the amounts of all recorded transactions; `approvedAmount`, `pendingAmount` and `rejectedAmount` break the amount down by status. The frontend shows the approved amount as the primary indicator and the rejected amount as a reference.

### `GET /health`

Checks the connection to the `transaction_service` database and responds `200` if it is available or `503` if not:

```json
{
  "status": "Healthy",
  "timestampUtc": "2026-04-20T15:00:00Z"
}
```

`status` is `Healthy` or `Unhealthy`; `timestampUtc` is the current UTC date.

### Errors

All business and validation errors respond with `application/problem+json` with `status`, `title`, `detail` and `instance`; validation errors add `errors` with the fields in `camelCase`. Unhandled exceptions respond `500` with a generic message; the detail stays in the log.

## Kafka

Each service has its own `Kafka` section in its `appsettings.json`:

```json
{
  "Kafka": {
    "BootstrapServers": "localhost:9092",
    "GroupId": "transaction-service-api",
    "Topics": {
      "TransactionsCreated": "transactions.created",
      "TransactionsValidated": "transactions.validated"
    }
  }
}
```

`TransactionService.Api` uses `GroupId` `transaction-service-api`; `AntiFraud.Worker` uses `antifraud-service-worker`.

- `transactions.created` (TransactionService → AntiFraud.Worker), published by `TransactionService/src/TransactionService.Infrastructure/Messaging/Kafka/Publisher/KafkaEventPublisher.cs` after saving the transaction and consumed by `AntiFraudService/src/AntiFraud.Worker/MessageBus/Kafka/Subscriber/TransactionsCreatedConsumer.cs`. JSON `camelCase`, enums as numbers:

```json
{
  "transactionId": "0f0b7d5e-3a51-4b2d-9e1b-2b1f7f7f0001",
  "sourceAccountId": "11111111-1111-1111-1111-111111111111",
  "targetAccountId": "22222222-2222-2222-2222-222222222222",
  "transferType": 1,
  "amount": 150.5,
  "status": 1,
  "occurredAtUtc": "2026-04-20T15:00:00Z"
}
```

- `transactions.validated` (AntiFraud.Worker → TransactionService), published by `AntiFraudService/src/AntiFraud.Worker/MessageBus/Kafka/Publisher/KafkaEventPublisher.cs` after saving the evaluation and consumed by `TransactionService/src/TransactionService.Infrastructure/Messaging/Kafka/Subscriber/TransactionsValidatedConsumer.cs`:

```json
{
  "transactionId": "0f0b7d5e-3a51-4b2d-9e1b-2b1f7f7f0001",
  "status": 2,
  "rejectionReason": null
}
```

Statuses: `Pending=1`, `Approved=2`, `Rejected=3`; types: `Internal=1`, `External=2`. Rules by type: `Internal` maximum `2000` per transaction and `20000` daily; `External` maximum `1000` per transaction and `10000` daily; the daily accumulated amount is per source account + type.

The consumers are `BackgroundService` (`KafkaConsumerBackgroundService<TMessage>`) with `IServiceScopeFactory`, `Consume(TimeSpan)` and cancellation. Each message opens a scope, resolves `ISender` and runs the use case. Invalid messages, Kafka errors or processing failures are logged and the consumer continues. If an evaluation already exists for the `transactionId`, the worker skips the message without publishing again. If the transaction does not exist when receiving `transactions.validated`, the consumer logs the error and continues.

## Configuration

- `TransactionService/src/TransactionService.Api/appsettings.json` is the local canonical file:
  - `ConnectionStrings:DefaultConnection`: `Host=localhost;Port=5435;Database=transaction_service;Username=transaction_manager;Password=transaction_manager`.
  - `Kafka:BootstrapServers`: `localhost:9092`; `Kafka:GroupId`: `transaction-service-api`; `Kafka:Topics` with `transactions.created` and `transactions.validated`.
  - `Cors:AllowedOrigins`: `http://localhost:4200` and `https://localhost:4200`.
- `AntiFraudService/src/AntiFraud.Worker/appsettings.json` is the local canonical file:
  - `ConnectionStrings:DefaultConnection`: `Host=localhost;Port=5435;Database=antifraud_service;Username=transaction_manager;Password=transaction_manager`.
  - `Kafka:BootstrapServers`: `localhost:9092`; `Kafka:GroupId`: `antifraud-service-worker`; `Kafka:Topics` with both topics.
- `appsettings.Development.json` of both services stays empty (`{}`).
- Overrides through environment variables, for example `ConnectionStrings__DefaultConnection`, `Kafka__BootstrapServers`, `Kafka__Topics__TransactionsCreated`.
- `TransactionService/src/TransactionService.Api/Properties/launchSettings.json`: `https://localhost:7159;http://localhost:5268` with `ASPNETCORE_ENVIRONMENT=Development` and Swagger at `/swagger`. `AntiFraudService/src/AntiFraud.Worker/Properties/launchSettings.json` runs the worker with `DOTNET_ENVIRONMENT=Development` to apply its migration on startup.

## Tests

```bash
dotnet build TransactionService/TransactionService.sln
dotnet test TransactionService/TransactionService.sln
dotnet build AntiFraudService/AntiFraudService.sln
dotnet test AntiFraudService/AntiFraudService.sln
```

- `TransactionService.Domain.Test` (35): valid creation, empty accounts, non-positive amount, invalid type, `Transaction` status transitions, `ToUtc` with `DateTimeKind` Local/Unspecified/Utc, `AccountId`/`Amount` (`Create` with error, `From`, equality, hash and `ToString`), `TransactionCreatedEvent`/`TransactionValidatedEvent` events, `TransactionSummary` and `TransactionNotFoundException`.
- `TransactionService.Application.Test` (24): creation saves and publishes the event (and tolerates Kafka failure), status update updates or throws `TransactionNotFoundException`, `UpdateTransactionStatusCommandValidator` (empty id, status other than Approved/Rejected, mandatory reason when rejecting), query by id, list with pagination/sorting/search normalization and default values, summary with counts/amounts by status and `ValidationBehavior` (no validators, valid and invalid).
- `TransactionService.Api.Test` (21): `POST/GET /api/transactions`, `summary`, `health` healthy and unhealthy (disposed InMemory context), 400/404 validations through ProblemDetails, successful GET by id, publication of `transactions.created`, list default values and `ExceptionHandlingMiddleware` branches (BadHttpRequest, client cancellation, already started response and empty `PropertyName`).
- `TransactionService.Infrastructure.Test` (23): `TransactionRepository` on EF InMemory (insert, query by id, empty list, filter/sort/pagination, case-insensitive search by status/type/GUID/rejection reason with literal `%` and `_`, all `sortBy` in asc and desc, summary by status), `UnitOfWork`, `KafkaEventPublisher` (publishes `transactions.created` and fails if the topic is missing), camelCase/enum-as-number Kafka serialization and `ApiJsonSerializerOptions`.
- `AntiFraud.Worker.Test` (60): anti-fraud rules by type/day (exact limits, individual/daily/both rejections, invalid type) and `FraudAssessment` (validations, `ToUtc` with the three `DateTimeKind` values, reason trim), `ValidateTransactionCommand` handler (including the external case and failure to publish `transactions.validated`), validator, `ValidationBehavior`, `FraudAssessmentRepository` + `UnitOfWork` on EF InMemory (including the separation of accumulated amounts by type), `AccountId`/`Amount`, Kafka serialization and `KafkaEventPublisher`.

### Code coverage

- Backend: each test project includes `coverlet.collector` and its `coverlet.*.runsettings` next to the `.csproj` (Cobertura format). All suites of a service instrument all production assemblies of that service; `Migrations/**`, `Program.cs`, `DependencyInjection/**`, `*DbContextFactory.cs` and Kafka `Subscriber/**` are excluded as non-testable wiring. Current result: **99.5 % lines (1227/1233) and 100 % branches (146/146)**; only uncovered lines: the EF private constructor of `AccountId.cs:9` in both services and the `const` declarations of `AntiFraudRuleService.cs:7-10` (inlined by the compiler). Each service has its script (they require `dotnet tool install -g dotnet-reportgenerator-globaltool`): `./scripts/transactionservice-coverage.ps1` or `bash scripts/transactionservice-coverage.sh` (4 suites; report at `artifacts/TransactionService/coverage-html/index.html`) and `./scripts/antifraudservice-coverage.ps1` or `bash scripts/antifraudservice-coverage.sh` (worker suite; report at `artifacts/AntiFraudService/coverage-html/index.html`). They run the tests, merge Cobertura per service, generate the HTML and print the path at the end. Raw results in `artifacts/TransactionService/coverage-results/` and `artifacts/AntiFraudService/coverage-results/`.
- Frontend: `npm run test:coverage` in `frontend/` uses `@vitest/coverage-v8` configured in `angular.json` (`src/app/**/*.ts` excluding specs and wiring `src/main.ts`, `src/environments/**`, `src/app/app.config.ts`, `app.routes.ts`, `*.routes.ts`). From the root, `./scripts/frontend-coverage.ps1` or `bash scripts/frontend-coverage.sh` run the tests with coverage and print the path of the HTML report (`frontend/coverage/transaction-manager-frontend/index.html`). Current result: **99.79 % lines (478/479), 98.49 % branches (261/265) and 100 % functions**; only uncovered line: unreachable defensive branch in `http-error.util.ts:51`. Console summary and HTML report in `frontend/coverage/transaction-manager-frontend/index.html`.

## Asynchrony

The whole chain endpoint → handler → repository → EF/Kafka is `async`/`await` with `CancellationToken` propagated; `.Result`, `.Wait()`, `GetAwaiter().GetResult()` and `async void` are not used. Dates are obtained with an injected `TimeProvider` (`TimeProvider.System` in production), which allows deterministic tests.

## Local startup

```bash
docker compose up -d
cd TransactionService/src/TransactionService.Api && dotnet run
cd AntiFraudService/src/AntiFraud.Worker && dotnet run
```

With each service in `Development`, its `InitialPostgres` migration is applied on startup against its own database (`transaction_service` and `antifraud_service`, created by `infra/postgres/init.sql`). Optional Dockerfiles for containers: `TransactionService/src/TransactionService.Api/Dockerfile` (context `TransactionService/`) and `AntiFraudService/src/AntiFraud.Worker/Dockerfile` (context `AntiFraudService/`).
