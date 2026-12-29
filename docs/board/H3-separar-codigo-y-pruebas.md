# H3 — Separar código principal y pruebas en `src/` y `test/`

**Estado:** Entregada — validación manual pendiente del usuario
**Área:** backend · documentación
**Origen:** pedido del usuario de replicar la distribución del proyecto de referencia `D:\Repositories\ddd-hexagonal-cqrs-event-driven`: los proyectos de prueba no deben mezclarse con los principales.

## Alcance

- `TransactionService/`: `src/` para Api, Application, Domain e Infrastructure; `test/` para Domain.Test, Application.Test y Test.Data. Solución `TransactionService.sln` actualizada con las nuevas rutas y referencias.
- `AntiFraudService/`: `src/AntiFraud.Worker` y `test/AntiFraud.Worker.Test`. Solución `AntiFraudService.sln` actualizada.
- Ajustar factories de diseño (`ApplicationSettings`/`appsettings`) a las nuevas rutas, Dockerfiles y comandos de documentación (`README`, `AGENTS`, `docs/tecnica`).

## Criterios

- [x] Cada solución compila y sus pruebas pasan desde las nuevas rutas (`TransactionService` 22/22; `AntiFraudService` 13/13; 0 avisos/errores).
- [x] `src/` y `test/` separados en ambos servicios, sin referencias cruzadas.
- [x] Dockerfiles y factories actualizados.
- [x] README, AGENTS y docs técnicas con los comandos nuevos.

## Hallazgos y pendientes

- Build y pruebas en verde tras el movimiento.
- Pendiente validación manual del usuario con los nuevos comandos (`cd .../src/... && dotnet run`).
