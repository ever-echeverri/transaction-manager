# H6 - Persistence, validation and Kafka tests in AntiFraudService and TransactionService

**Status:** Delivered
**Area:** backend · documentation
**Origin:** the user detected that `AntiFraud.Worker.Test` did not cover `Persistence/Repositories/FraudAssessmentRepository.cs` or other functional pieces.

## Scope

- `AntiFraud.Worker.Test`: `FraudAssessmentRepository` + `UnitOfWork` (EF InMemory), `ValidateTransactionCommandValidator`, `ValidationBehavior`, `KafkaJsonSerializerOptions` and `KafkaEventPublisher` (NSubstitute + `IProducer`).
- `TransactionService` parity: `ValidationBehavior` in Application.Test; `KafkaJsonSerializerOptions` and `KafkaEventPublisher` in Infrastructure.Test.
- All tests follow Arrange / Act / Asserts Mocks / Asserts callback.

## Criteria

- [x] Build without warnings/errors.
- [x] TransactionService 46/46 (10 domain, 15 application, 11 API, 10 infrastructure).
- [x] AntiFraud.Worker 26/26 (8 domain, 10 application: handler 5 + validator 2 + ValidationBehavior 3, 4 persistence, 4 Kafka).
- [x] README, technical docs and board updated.

## Findings and pending items

- No pending items.
