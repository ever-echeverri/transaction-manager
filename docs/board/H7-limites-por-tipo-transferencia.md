# H7 — Límites antifraude por tipo de transferencia (Internal/External)

**Estado:** Entregada — validación manual pendiente del usuario
**Área:** backend · frontend · documentación
**Origen:** el tipo de transferencia no afectaba la validación; el usuario definió dejar solo dos tipos con límites distintos y documentarlo.

## Reglas implementadas

| Tipo | Límite por transacción | Límite diario UTC (misma cuenta origen + tipo) |
|---|---|---|
| `Internal` | `2000` | `20000` |
| `External` | `1000` | `10000` |

- Se elimina `Payment`; solo existen `Internal` y `External` (valores 1 y 2).
- El acumulado diario se calcula por cuenta origen + tipo y fecha UTC.
- Motivos: `Transaction amount cannot exceed: <límite>` y `Total transactions for the day cannot exceed <límite>`; si ambos aplican se unen con `, ` en ese orden. Límites exactos válidos.
- `FraudAssessment` persiste `TransferType` (columna e índice nuevos) para separar el acumulado diario por tipo.

## Criterios

- [x] Reglas por tipo en `AntiFraudRuleService` y handler con pruebas para internas y externas (límites exactos, individual, diario, ambos motivos).
- [x] Migración incremental `AddTransferTypeToFraudAssessments` en AntiFraudService.
- [x] Repositorio y pruebas de separación de acumulados por tipo; validadores actualizados (`Internal` o `External`).
- [x] Frontend sin `Payment`, ayuda del formulario con límites por tipo, pruebas actualizadas.
- [x] README, AGENTS, docs de negocio/técnica actualizados.
- [x] Build y suites: TransactionService 46/46, AntiFraud.Worker 33/33, frontend 46/46.

## Hallazgos y pendientes

- Validación manual pendiente: migración del worker al arrancar, alta `Internal`/`External` y rechazos con límites 1000/10000 y 2000/20000.
