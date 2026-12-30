# H2 - Restore own responsibility of TransactionService and AntiFraudService

**Status:** Delivered - manual validation pending from the user
**Area:** backend · documentation
**Origin:** H1 left the logic centralized in shared `TransactionManager.*` projects and a worker without its own logic. The user corrected the scope: each service must own its domain, application, persistence and Kafka adapters, as in the original repository, but with modern architecture (Vertical Slices, Hexagonal, CQRS with MediatR, Minimal APIs).

## Scope

- `TransactionService/` (root): own solution with `TransactionService.Api`, `.Application`, `.Domain`, `.Infrastructure`, tests (`Domain.Test`, `Application.Test`, `Test.Data`). Responsible for registering transactions, querying/listing/summarizing them and consuming `transactions.validated` to update status. Publishes `transactions.created`. Own PostgreSQL database `transaction_service`.
- `AntiFraudService/` (root): own solution with `AntiFraud.Worker` as a single project with architecture folders (`Domain`, `Application/Features/Validate`, `MessageBus/Kafka`, `Persistence`, `Migrations`) + own tests. Responsible for consuming `transactions.created`, applying anti-fraud rules, persisting `FraudAssessments` and publishing `transactions.validated`. Own PostgreSQL database `antifraud_service`.
- No shared projects between services and no empty worker: `AntiFraud.Worker` contains its validation logic.
- PostgreSQL 16 in Docker Compose with two databases: `transaction_service` and `antifraud_service` (script `infra/postgres/init.sql`); each service with its connection string, DbContext and `InitialPostgres` migration.
- MediatR 12.4.1 without license or license configuration/code (sample product not deployed). Remove references to `MediatR:LicenseKey`, `MEDIATR_LICENSE_KEY` and associated noise.
- Frontend HTTP contract intact (including the summary with `approvedAmount`, `pendingAmount`, `rejectedAmount`). Frontend unchanged.
- Update `README.md`, `AGENTS.md`, `docs/business`, `docs/technical`, the board and the startup/test commands.

## Target structure

```text
TransactionService/
├── TransactionService.sln
├── TransactionService.Api/
├── TransactionService.Application/
├── TransactionService.Domain/
├── TransactionService.Infrastructure/
├── TransactionService.Domain.Test/
├── TransactionService.Application.Test/
└── TransactionService.Test.Data/

AntiFraudService/
├── AntiFraudService.sln
├── AntiFraud.Worker/
│   ├── Application/Features/Validate/
│   ├── Domain/
│   ├── MessageBus/Kafka/{Publisher,Subscriber}/
│   ├── Migrations/
│   ├── Persistence/
│   ├── Program.cs
│   └── appsettings.json
└── AntiFraud.Worker.Test/
```

## Acceptance criteria

- [x] `dotnet build` and `dotnet test` green for `TransactionService/TransactionService.sln` and `AntiFraudService/AntiFraudService.sln`.
- [x] Each solution builds independently and does not reference projects of the other.
- [x] `AntiFraud.Worker` contains and runs the anti-fraud validation (domain, use case, rules, persistence, `transactions.created` consumer and `transactions.validated` publisher).
- [x] `TransactionService.Api` exposes the frontend HTTP contract and consumes `transactions.validated` from its own infrastructure.
- [x] Two DbContexts with their tables and independent migrations (`transaction_service` and `antifraud_service`).
- [x] No MediatR license code/configuration.
- [x] README, AGENTS, docs and board reflect the new layout and the new commands.
- [x] `verifier` validates the change.

## Findings and pending items

- `verifier` check: minor documentation findings (outdated board and API name in `frontend/README.md`); fixed by `lead`. No code findings. Build and tests green (TransactionService 22, AntiFraud.Worker 13, frontend 46); no pending migration changes.
- **Pending user manual validation:**
  1. `docker compose up -d` (if it reuses an older volume without the two databases: `docker compose down -v` and start it again).
  2. `cd /d/Repositories/TransactionManager/TransactionService/src/TransactionService.Api && dotnet run` (applies the `transaction_service` migration).
  3. `cd /d/Repositories/TransactionManager/AntiFraudService/src/AntiFraud.Worker && dotnet run` (applies the `antifraud_service` migration).
  4. `cd /d/Repositories/TransactionManager/frontend && npm start` and validate create, approval (`1500`), rejection (`2500`), daily limit and summary with `Approved amount` / `rejected`.
