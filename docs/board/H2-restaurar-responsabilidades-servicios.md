# H2 — Restaurar responsabilidad propia de TransactionService y AntiFraudService

**Estado:** Entregada — validación manual pendiente del usuario
**Área:** backend · documentación
**Origen:** H1 quedó con la lógica centralizada en proyectos `TransactionManager.*` compartidos y un worker sin lógica propia. El usuario corrigió el alcance: cada servicio debe ser dueño de su dominio, aplicación, persistencia y adaptadores Kafka, como en el repositorio original, pero con la arquitectura moderna (Vertical Slices, Hexagonal, CQRS con MediatR, Minimal APIs).

## Alcance

- `TransactionService/` (raíz): solución propia con `TransactionService.Api`, `.Application`, `.Domain`, `.Infrastructure`, pruebas (`Domain.Test`, `Application.Test`, `Test.Data`). Responsable de registrar transacciones, consultarlas/listarlas/resumir y consumir `transactions.validated` para actualizar estado. Publica `transactions.created`. Base PostgreSQL propia `transaction_service`.
- `AntiFraudService/` (raíz): solución propia con `AntiFraud.Worker` como proyecto único con carpetas de arquitectura (`Domain`, `Application/Features/Validate`, `MessageBus/Kafka`, `Persistence`, `Migrations`) + pruebas propias. Responsable de consumir `transactions.created`, aplicar reglas antifraude, persistir `FraudAssessments` y publicar `transactions.validated`. Base PostgreSQL propia `antifraud_service`.
- Sin proyectos compartidos entre servicios ni un worker vacío: `AntiFraud.Worker` contiene su lógica de validación.
- PostgreSQL 16 en Docker Compose con dos bases: `transaction_service` y `antifraud_service` (script `infra/postgres/init.sql`); cada servicio con su cadena de conexión, DbContext y migración `InitialPostgres`.
- MediatR 12.4.1 sin licencia ni configuración/código de licencia (producto de muestra no desplegado). Eliminar referencias a `MediatR:LicenseKey`, `MEDIATR_LICENSE_KEY` y ruido asociado.
- Contrato HTTP del frontend intacto (incluido el resumen con `approvedAmount`, `pendingAmount`, `rejectedAmount`). Frontend sin cambios.
- Actualizar `README.md`, `AGENTS.md`, `docs/negocio`, `docs/tecnica`, tablero y comandos de arranque/pruebas.

## Estructura objetivo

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

## Criterios de aceptación

- [x] `dotnet build` y `dotnet test` en verde para `TransactionService/TransactionService.sln` y `AntiFraudService/AntiFraudService.sln`.
- [x] Cada solución compila de forma independiente y no referencia proyectos de la otra.
- [x] `AntiFraud.Worker` contiene y ejecuta la validación antifraude (dominio, caso de uso, reglas, persistencia, consumidor `transactions.created` y publicador `transactions.validated`).
- [x] `TransactionService.Api` expone el contrato HTTP del frontend y consume `transactions.validated` desde su propia infraestructura.
- [x] Dos DbContext con sus tablas y migraciones independientes (`transaction_service` y `antifraud_service`).
- [x] Sin código/configuración de licencia de MediatR.
- [x] README, AGENTS, docs y tablero reflejan la nueva distribución y los nuevos comandos.
- [x] `verifier` valida el cambio.

## Hallazgos y pendientes

- Verificación `verifier`: hallazgos menores de documentación (tablero desactualizado y nombre de API en `frontend/README.md`); corregidos por `lead`. Sin hallazgos de código. Build y pruebas verdes (TransactionService 22, AntiFraud.Worker 13, frontend 46); migraciones sin cambios pendientes.
- **Pendiente de validación manual del usuario:**
  1. `docker compose up -d` (si reutiliza un volumen anterior sin las dos bases: `docker compose down -v` y volver a subir).
  2. `cd /d/Repositories/TransactionManager/TransactionService/src/TransactionService.Api && dotnet run` (aplica migración de `transaction_service`).
  3. `cd /d/Repositories/TransactionManager/AntiFraudService/src/AntiFraud.Worker && dotnet run` (aplica migración de `antifraud_service`).
  4. `cd /d/Repositories/TransactionManager/frontend && npm start` y validar alta, aprobación (`1500`), rechazo (`2500`), límite diario y resumen con `Monto aprobado` / `rechazado`.
