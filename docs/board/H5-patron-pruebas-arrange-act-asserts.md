# H5 — Estandarizar pruebas con patrón Arrange / Act / Asserts Mocks / Asserts callback

**Estado:** Entregada
**Área:** backend · documentación
**Origen:** pedido del usuario de alinear todas las pruebas con `EventSagaDriven.Application.Test/Account/UseCases/CreateAccountUseCaseTest.cs`: secciones `// Arrange`, `// Act`, `// Asserts Mocks`, `// Asserts callback` y NSubstitute para mocks.

## Alcance

- Refactorizar pruebas de `TransactionService` (Application, Domain, Api, Infrastructure) y `AntiFraud.Worker.Test` (Application, Domain).
- Mocks con `Substitute.For<T>()` y verificaciones `Received()`/`DidNotReceive()`/`When().Do()`; el factory de API usa `IEventPublisher` de NSubstitute en lugar de un fake manual.
- En pruebas sin mocks se conservan las secciones Arrange / Act / Asserts callback.

## Criterios

- [x] Todas las pruebas con `[Fact]`/`[Theory]` tienen secciones `// Arrange`, `// Act` y `// Asserts...`.
- [x] Mocks construidos con NSubstitute.
- [x] Pruebas en verde: TransactionService 39/39 y AntiFraud.Worker 13/13; build sin errores/avisos.

## Hallazgos y pendientes

- Sin pendientes.
