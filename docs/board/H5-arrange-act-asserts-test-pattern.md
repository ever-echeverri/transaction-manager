# H5 - Standardize tests with Arrange / Act / Asserts Mocks / Asserts callback pattern

**Status:** Delivered
**Area:** backend · documentation
**Origin:** user request to align all tests with `EventSagaDriven.Application.Test/Account/UseCases/CreateAccountUseCaseTest.cs`: sections `// Arrange`, `// Act`, `// Asserts Mocks`, `// Asserts callback` and NSubstitute for mocks.

## Scope

- Refactor tests of `TransactionService` (Application, Domain, Api, Infrastructure) and `AntiFraud.Worker.Test` (Application, Domain).
- Mocks with `Substitute.For<T>()` and verifications `Received()`/`DidNotReceive()`/`When().Do()`; the API factory uses NSubstitute `IEventPublisher` instead of a manual fake.
- In tests without mocks, the Arrange / Act / Asserts callback sections are kept.

## Criteria

- [x] All tests with `[Fact]`/`[Theory]` have `// Arrange`, `// Act` and `// Asserts...` sections.
- [x] Mocks built with NSubstitute.
- [x] Tests green: TransactionService 39/39 and AntiFraud.Worker 13/13; build without errors/warnings.

## Findings and pending items

- No pending items.
