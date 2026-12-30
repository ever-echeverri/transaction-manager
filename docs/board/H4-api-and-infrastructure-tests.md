# H4 - Tests for TransactionService.Api and TransactionService.Infrastructure

**Status:** Delivered
**Area:** backend · documentation
**Origin:** the user pointed out that `TransactionService.Api` and `TransactionService.Infrastructure` had no test projects.

## Scope

- `TransactionService/test/TransactionService.Api.Test`: tests with `WebApplicationFactory<Program>` + EF InMemory and Fake `IEventPublisher`; covers `/api/transactions` endpoints (create, detail, list, invalid filter, summary, health) and `ExceptionHandlingMiddleware` (400/404/400 domain/500).
- `TransactionService/test/TransactionService.Infrastructure.Test`: tests of `TransactionRepository` with `TransactionDbContext` InMemory (create/query, empty list, status filter, sort, paging, summary by status) and `UnitOfWork`.
- `Program.cs` exposes `public partial class Program` for the test factory; both projects added to `TransactionService.sln`.

## Criteria

- [x] Build without errors/warnings and tests green: API 11/11, Infrastructure 6/6, TransactionService total 39/39.
- [x] README, technical docs and board with the new projects and counts.

## Findings and pending items

- No pending items.
