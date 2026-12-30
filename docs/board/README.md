# Board - TransactionManager

> Project standard board. Stories, their scope, acceptance criteria, tasks and open findings are read and written here. Any new session starts here.

## 1. Sources of truth

| Topic | Document |
|---|---|
| Startup and service flow | [`README.md`](../../README.md) |
| Project rules | [`AGENTS.md`](../../AGENTS.md) and the global `AGENTS.md` |
| Business documentation | [`docs/business/README.md`](../business/README.md) |
| Technical documentation | [`docs/technical/README.md`](../technical/README.md) |

## 2. Current status

- .NET 11 backend with two autonomous services at the root: `TransactionService/` (`src/` with Api, Application, Domain, Infrastructure; `test/` with Domain.Test, Application.Test, Api.Test, Infrastructure.Test and Test.Data; `transaction_service` database; 103 tests) and `AntiFraudService/` (`src/AntiFraud.Worker` with the anti-fraud validation; `test/AntiFraud.Worker.Test`; `antifraud_service` database; 60 tests). EF Core/PostgreSQL 16, Kafka, own `InitialPostgres` migration in each service (and `AddTransferTypeToFraudAssessments` in AntiFraudService).
- Angular 22 frontend in `frontend/` with transaction list, create and detail screens, on Angular Material (102 tests), all in English.
- Local infrastructure in `docker-compose.yml` (PostgreSQL 16 on 5435 with two databases via `infra/postgres/init.sql`, Kafka 9092, Zookeeper 2181).
- Documentation in `README.md`, `docs/business/`, `docs/technical/` and `docs/board/`, all in English.

## 3. Decisions

| # | Decision | Reason | Where it was reflected |
|---|---|---|---|
| D1 | **PostgreSQL 16 in Docker Compose** with one database per service (`transaction_service`, `antifraud_service`) instead of SQLite. | The environment already requires Docker for Kafka; each service keeps its own persistence. | `docker-compose.yml`, `infra/postgres/init.sql`, H1, H2 |
| D2 | **Two autonomous services at the root** (`TransactionService/` and `AntiFraudService/`) and Angular frontend in `frontend/`. | Fixes H1: each service must own its logic, persistence and Kafka adapters as in the original project. | H2, `AGENTS.md`, `README.md` |
| D3 | **Kafka events with numeric status (1/2/3)** and JSON API with enums as string. | Keeps the existing event contract and improves the HTTP contract for the UI. | H1, H2 |
| D4 | **MediatR 12.4.1 without license** and `transaction_manager`/`antifraud_service` with `totalAmount`, `pendingAmount`, `approvedAmount`, `rejectedAmount` in the summary. | Sample product not deployed; no license noise and clear amounts per status. | H2, `README.md` |

## 4. Stories

| ID | Story | Area | Status |
|---|---|---|---|
| [H1](H1-thoth-architecture-refactor-and-angular-frontend.md) | Backend refactor to Thoth architecture and Angular frontend | backend · frontend · docs | Corrected by H2 |
| [H2](H2-restore-service-responsibilities.md) | Restore own responsibility of TransactionService and AntiFraudService | backend · docs | Delivered - manual validation pending |
| [H3](H3-separate-code-and-tests.md) | Separate main code and tests into `src/` and `test/` | backend · docs | Delivered - manual validation pending |
| [H4](H4-api-and-infrastructure-tests.md) | Add tests for TransactionService.Api and TransactionService.Infrastructure | backend · docs | Delivered |
| [H5](H5-arrange-act-asserts-test-pattern.md) | Standardize tests with Arrange / Act / Asserts Mocks / Asserts callback and NSubstitute | backend · docs | Delivered |
| [H6](H6-persistence-validation-kafka-tests.md) | Complete persistence, validation and Kafka tests in AntiFraudService and TransactionService | backend · docs | Delivered |
| [H7](H7-transfer-type-limits.md) | Anti-fraud limits by transfer type (Internal/External) | backend · frontend · docs | Delivered |
| [H8](H8-code-coverage.md) | Code coverage and gap closure | backend · frontend · docs | Delivered - manual validation pending |
| [H9](H9-english-docs-and-dashes.md) | English documentation and dash cleanup | docs · frontend · backend | Delivered - manual validation pending |

## 5. Log

### Session 1 - 22 Dec 2026
- Initial repository agent setup: `AGENTS.md` was created with TransactionManager-specific rules and the standard board was set up.
- The target path was recorded: brief refactor to `backend/` and Angular frontend in `frontend/` (reference `thoth-app`), pending definition of scope and criteria.

### Session 2 - 22 Dec 2026
- The user approved PostgreSQL 16 in Docker Compose and high-value graphical documentation for GitHub.
- Story H1 was recorded and started (full refactor to Thoth architecture + Angular frontend).
- H1 implemented and verified (2 rounds of `verifier`: READY). .NET 11 backend with PostgreSQL/Kafka, Angular 22 frontend, README with diagrams and business/technical documentation. Manual validation pending from the user.

### Session 3 - 29 Dec 2026
- The user detected that H1 had centralized logic in shared projects and left the worker without its own responsibility.
- H2: `TransactionService/` and `AntiFraudService/` were separated as autonomous solutions, each with its own domain, application, PostgreSQL persistence, Kafka and tests; two databases in compose; MediatR 12.4.1 without license; HTTP contract and frontend unchanged.
- `verifier` check: first round with minor documentation findings (board and `frontend/README.md`), fixed by the lead; build and tests green (22 + 13 + 46). Manual validation pending from the user with the new commands.

### Session 4 - 29 Dec 2026
- H3: `src/` and `test/` were separated in `TransactionService/` and `AntiFraudService/` following the reference project layout; solutions, csproj, factories, Dockerfiles, README, AGENTS and technical documentation updated.
- Build and tests green after the move: TransactionService 22/22 and AntiFraud.Worker 13/13.

### Session 5 - 29 Dec 2026
- H4: `TransactionService.Api.Test` (11 tests: endpoints, health, ProblemDetails and middleware) and `TransactionService.Infrastructure.Test` (6 tests: EF InMemory repository, paging, summary and UnitOfWork) were added.
- TransactionService total 39/39; AntiFraud.Worker 13/13; frontend 46/46.

### Session 6 - 29 Dec 2026
- H5: all backend tests now follow the Arrange / Act / Asserts Mocks / Asserts callback pattern; mocks with NSubstitute (including `IEventPublisher` in `TransactionService.Api.Test`).
- Suites green: TransactionService 39/39 and AntiFraud.Worker 13/13.

### Session 7 - 29 Dec 2026
- H6: missing tests in `AntiFraud.Worker` (EF InMemory repository, `UnitOfWork`, validator, `ValidationBehavior`, Kafka serialization and `KafkaEventPublisher`) and parity in `TransactionService` (`ValidationBehavior`, Kafka serialization and `KafkaEventPublisher`).
- Suites green: TransactionService 46/46 and AntiFraud.Worker 26/26 (72 backend).

### Session 8 - 29 Dec 2026
- H7: the `Payment` type was removed and `Internal` and `External` remained.
- Limits by type: `Internal` 2000 per transaction / 20000 daily; `External` 1000 per transaction / 10000 daily. Daily UTC accumulated by source account + type.
- `FraudAssessment` stores `TransferType`; `AddTransferTypeToFraudAssessments` migration in `antifraud_service`; `AntiFraudRuleService`, handler, repository, UI and docs updated with tests per type.
- Suites green: TransactionService 46/46, AntiFraud.Worker 33/33, frontend 47/47. All frontend and error messages in English; standard "API not available" message added.

### Session 9 - 29 Dec 2026
- H8: code coverage equivalent to Thoth configuration. Backend with `coverlet.collector` + `coverlet.*.runsettings` per test project; coverage scripts per area: `scripts/transactionservice-coverage.*` (report at `artifacts/TransactionService/coverage-html/index.html`), `scripts/antifraudservice-coverage.*` (report at `artifacts/AntiFraudService/coverage-html/index.html`) and `scripts/frontend-coverage.*` (`frontend/coverage/transaction-manager-frontend/index.html`), all run the tests of their area with ReportGenerator/npm and show the report path.
- Verification (baseline before H8): scripts run; 5 backend suites green (46 + 33) and frontend 47/47; initial backend coverage 64.9% lines; frontend 76.78% lines. Documented in `README.md`, `frontend/README.md`, `AGENTS.md` and `docs/technical/01-architecture-and-api.md`.

### Session 10 - 29 Dec 2026
- H8: real coverage and gap closure. Runsettings per service instrumenting all production assemblies; excluded migrations, `Program.cs`, DI, EF design factories and Kafka subscribers; 84 new backend tests (79 -> 163) and 55 frontend tests (47 -> 102); portable/testable repository search with EF InMemory (`ToLower().Contains`, case-insensitive behavior and literal `%`/`_` preserved); Swagger summary of `/health` translated to English.
- Result: backend **99.5% lines (1227/1233) and 100% branches (146/146)**; frontend **99.79% lines (478/479), 98.49% branches (261/265) and 100% functions**. Only uncovered: private EF constructor of `AccountId.cs:9` (both services), `const` constants of `AntiFraudRuleService.cs:7-10` and an unreachable defensive branch in `http-error.util.ts:51`.
- `verifier` check: code, tests, builds and coverage compliant; finding of outdated technical documentation/log fixed by the lead. Suites green: TransactionService 103/103, AntiFraud.Worker 60/60, frontend 102/102. Status: delivered, manual validation pending.

### Session 11 - 30 Dec 2026
- H9: full English documentation pass. Translated `docs/business/*`, `docs/technical/*`, `docs/board/*` (including H1..H8), `AGENTS.md`; cleaned `README.md` and `frontend/README.md`; updated the stale "Spanish error mapping" note to "English error mapping".
- Removed every em dash (U+2014) and en dash (U+2013) from tracked text files: documentation uses plain hyphens/punctuation; frontend placeholders use `-`; paginator range uses `-`; page title is `Transaction Manager`.
- Verified zero em/en dash matches and no Spanish accents in Markdown; frontend 102/102 tests and build OK.
- Reported to user: `azurewebsites.net` does not exist in this repository (sources, tracked files or history); it must come from the portfolio/deployment repository outside the active project.

### Session 12 - 30 Dec 2026
- Second English sweep across the whole repository: translated `frontend/src/styles.scss` and `docker-compose.yml` comments; removed legacy Spanish branches from `http-error.util.ts`; renamed test literals to English.
- Renamed documentation paths to English and updated all links: `docs/business/01-transactions-and-anti-fraud-validation.md` (+ README), `docs/technical/01-architecture-and-api.md` (+ README), and board stories `H1`..`H8` to English slugs.
- Verified: zero Spanish accents, em/en dashes or Spanish words in documentation, source, tests, scripts and configuration; frontend tests and build green.
