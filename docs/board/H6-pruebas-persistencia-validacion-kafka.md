# H6 — Pruebas de persistencia, validación y Kafka en AntiFraudService y TransactionService

**Estado:** Entregada
**Área:** backend · documentación
**Origen:** el usuario detectó que `AntiFraud.Worker.Test` no cubría `Persistence/Repositories/FraudAssessmentRepository.cs` ni otras piezas funcionales.

## Alcance

- `AntiFraud.Worker.Test`: `FraudAssessmentRepository` + `UnitOfWork` (EF InMemory), `ValidateTransactionCommandValidator`, `ValidationBehavior`, `KafkaJsonSerializerOptions` y `KafkaEventPublisher` (NSubstitute + `IProducer`).
- `TransactionService` paridad: `ValidationBehavior` en Application.Test; `KafkaJsonSerializerOptions` y `KafkaEventPublisher` en Infrastructure.Test.
- Todas las pruebas siguen Arrange / Act / Asserts Mocks / Asserts callback.

## Criterios

- [x] Build sin avisos/errores.
- [x] TransactionService 46/46 (10 dominio, 15 aplicación, 11 API, 10 infraestructura).
- [x] AntiFraud.Worker 26/26 (8 dominio, 10 aplicación: handler 5 + validator 2 + ValidationBehavior 3, 4 persistencia, 4 Kafka).
- [x] README, docs técnica y tablero actualizados.

## Hallazgos y pendientes

- Sin pendientes.
