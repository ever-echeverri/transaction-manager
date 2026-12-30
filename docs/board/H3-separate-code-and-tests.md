# H3 - Separate main code and tests into `src/` and `test/`

**Status:** Delivered - manual validation pending from the user
**Area:** backend · documentation
**Origin:** user request to replicate the layout of the reference project `D:\Repositories\ddd-hexagonal-cqrs-event-driven`: test projects must not be mixed with the main ones.

## Scope

- `TransactionService/`: `src/` for Api, Application, Domain and Infrastructure; `test/` for Domain.Test, Application.Test and Test.Data. `TransactionService.sln` solution updated with the new paths and references.
- `AntiFraudService/`: `src/AntiFraud.Worker` and `test/AntiFraud.Worker.Test`. `AntiFraudService.sln` solution updated.
- Adjust design factories (`ApplicationSettings`/`appsettings`) to the new paths, Dockerfiles and documentation commands (`README`, `AGENTS`, `docs/technical`).

## Criteria

- [x] Each solution builds and its tests pass from the new paths (`TransactionService` 22/22; `AntiFraudService` 13/13; 0 warnings/errors).
- [x] `src/` and `test/` separated in both services, without cross references.
- [x] Dockerfiles and factories updated.
- [x] README, AGENTS and technical docs with the new commands.

## Findings and pending items

- Build and tests green after the move.
- Pending user manual validation with the new commands (`cd .../src/... && dotnet run`).
