# H4 — Pruebas para TransactionService.Api y TransactionService.Infrastructure

**Estado:** Entregada
**Área:** backend · documentación
**Origen:** el usuario señaló que `TransactionService.Api` y `TransactionService.Infrastructure` no tenían proyectos de pruebas.

## Alcance

- `TransactionService/test/TransactionService.Api.Test`: pruebas con `WebApplicationFactory<Program>` + EF InMemory y Fake `IEventPublisher`; cubre endpoints `/api/transactions` (crear, detalle, listado, filtro inválido, resumen, health) y `ExceptionHandlingMiddleware` (400/404/400 dominio/500).
- `TransactionService/test/TransactionService.Infrastructure.Test`: pruebas de `TransactionRepository` con `TransactionDbContext` InMemory (alta/consulta, lista vacía, filtro por estado, orden, paginación, resumen por estado) y `UnitOfWork`.
- `Program.cs` expone `public partial class Program` para el factory de pruebas; ambos proyectos agregados a `TransactionService.sln`.

## Criterios

- [x] Build sin errores/avisos y pruebas en verde: API 11/11, Infrastructure 6/6, total TransactionService 39/39.
- [x] README, docs técnica y tablero con los nuevos proyectos y conteos.

## Hallazgos y pendientes

- Sin pendientes.
