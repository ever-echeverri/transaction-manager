# H8 - Code coverage and gap closure

**Area:** backend · frontend · docs  
**Status:** delivered - manual validation pending

## Scope

- Measure real coverage of backend (Coverlet + ReportGenerator) and frontend (Vitest v8), with justified exclusions of wiring/infrastructure and new tests for all discovered business logic.
- Does not change business rules, HTTP contract or UI; only tests, coverage configuration and pending translation of the Swagger summary of `/health`.

## Acceptance criteria

1. **Backend:** each service instruments all its production assemblies in all its suites (domain, application, infrastructure, API/worker) and each per-service report (`artifacts/TransactionService/coverage-html/index.html` and `artifacts/AntiFraudService/coverage-html/index.html`) reflects the real union of that service's tests.
2. **Justified backend exclusions:** generated EF migrations, `Program.cs`, dependency composition (`DependencyInjection/`), EF design factories (`*DbContextFactory.cs`) and background Kafka consumers (`Subscriber/**`). No business logic is excluded.
3. **Backend coverage:** >= 95% lines and >= 80% branches in the included assemblies; every line/branch discovered in domain, application, API, repositories, validators, middleware, health and worker is covered or justified by the dev in the report.
4. **Frontend:** `angular.json` excludes only wiring/configuration (`main.ts`, `environments/**`, `app.config.ts`, `*.routes.ts`); tests are added for paginator, HTTP error mapping, list, create, detail and root component. Target >= 90% lines/statements and >= 80% branches.
5. Suites green: `dotnet test TransactionService/TransactionService.sln`, `dotnet test AntiFraudService/AntiFraudService.sln`, `npm test` and `npm run build`; coverage scripts run without error.
6. Documentation updated: `README.md`, `frontend/README.md`, `AGENTS.md`, `docs/technical/01-architecture-and-api.md`, this board (lead).

## Tasks

- **backend-dev:** runsettings per service with `Include` of all production assemblies and the agreed exclusions; missing tests in Domain/Application/Api/Infrastructure/Worker; leave repository search fully covered under EF InMemory; fix the Spanish Swagger summary of `/health`.
- **frontend-dev:** wiring `coverageExclude` in `angular.json`; missing specs for paginator, `http-error.util`, list, create, detail and `AppComponent`.
- **lead:** board, README/AGENTS/technical docs, verification and closure.
- **verifier:** independent review against these criteria, execution of builds, tests and coverage scripts.

## Findings and pending items

- Initial backend coverage 64.9% lines / 45.9% branches: artificially lowered by instrumentation limited to a single assembly per suite (domain events, `TransactionSummary`, `ApiJsonSerializerOptions` appeared at 0% although used in upper layers) and by Kafka consumers/design factories/DI without tests (wiring).
- Real gaps: repository search and sort (`TransactionRepository.ApplySearch`/`ApplySort`), `UpdateTransactionStatusCommandValidator` without tests, `ExceptionHandlingMiddleware` branches (BadHttpRequest, cancellation, response started, empty PropertyName), unhealthy `/health`, successful get-by-id endpoint, value objects (`Equals`/`GetHashCode`/`ToString`), `FraudAssessment` (ToUtc/trim), failure to publish the event in the anti-fraud handler.
- Initial frontend 76.8% lines: missing tests for `EnglishPaginatorIntl`, `transaction-detail.component.ts` (55%), `http-error.util.ts` (83%), list/create branches and `AppComponent`.

### Final result (after verification)

- Backend: 163 tests (TransactionService 103 = 35 + 24 + 23 + 21; AntiFraud.Worker 60). Merged coverage **99.5% lines (1227/1233), 100% branches (146/146)**. Only uncovered `AccountId.cs:9` (private EF constructor, both services) and `AntiFraudRuleService.cs:7-10` (inlined `const`), justified.
- Frontend: 102 tests (previously 47). Coverage **99.79% lines/statements (478/479), 98.49% branches (261/265), 100% functions**; only uncovered an unreachable defensive branch in `http-error.util.ts:51`.
- Builds and suites green; coverage scripts run; per-area reports at `artifacts/TransactionService/coverage-html/index.html`, `artifacts/AntiFraudService/coverage-html/index.html` and `frontend/coverage/transaction-manager-frontend/index.html`.
- `verifier`: code, tests, builds and coverage compliant; findings of outdated documentation (`docs/technical/01-architecture-and-api.md` and log) fixed by the lead.
- Pending manual validation: open both HTML reports and test search with `%`, `_` and uppercase in `/api/transactions` against real PostgreSQL.
