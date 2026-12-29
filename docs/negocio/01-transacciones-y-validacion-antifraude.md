# 01 — Transacciones y validación antifraude

## Problema

TransactionManager registra movimientos de dinero entre cuentas y decide, antes de darlos por aprobados, si representan un riesgo de fraude. La validación no ocurre en la misma petición que registra la transacción: se procesa después, de forma asíncrona, para que el registro no dependa de la disponibilidad del validador.

## Actores

- **Operador o sistema origen**: registra una transacción indicando cuenta origen, cuenta destino, tipo de transferencia y monto.
- **Validador antifraude**: evalúa cada transacción registrada con las reglas de monto individual y acumulado diario.
- **Consultor**: revisa el listado de transacciones, el detalle de una transacción y el resumen por estado.

El producto es una aplicación de demostración: no tiene autenticación, roles ni separación por empresas.

## Flujo

1. Se registra una transacción. Nace en estado **Pendiente** con la fecha y hora del momento del registro en UTC.
2. El validador antifraude consume la transacción registrada y aplica las reglas.
3. El resultado queda en estado **Aprobada** o **Rechazada** con su motivo. El estado de la transacción se actualiza para reflejarlo.
4. Si la validación se recibe más de una vez para la misma transacción, se ignora sin volver a evaluar ni notificar.

## Reglas de negocio

### Registro

- La cuenta origen y la cuenta destino son identificadores obligatorios y no pueden estar vacíos.
- El monto debe ser mayor que cero.
- El tipo de transferencia es uno de: **Internal** o **External**.
- Una transacción válida siempre nace **Pendiente**; el estado inicial no se puede elegir.

### Validación antifraude

Los límites dependen del tipo de transferencia y son inclusivos:

| Tipo | Límite por transacción | Límite diario UTC (misma cuenta origen + tipo) |
|---|---|---|
| **Internal** | `2000` | `20000` |
| **External** | `1000` | `10000` |

- **Límite individual**: si el monto supera el límite del tipo, se rechaza con el motivo `Transaction amount cannot exceed: <límite>` (`2000` para internas, `1000` para externas).
- **Límite diario**: si la suma de los montos ya evaluados para la misma cuenta origen y el mismo tipo durante el día UTC actual, más el monto nuevo, supera el límite diario del tipo, se rechaza con el motivo `Total transactions for the day cannot exceed <límite>` (`20000` para internas, `10000` para externas).
- Si se incumplen ambos límites, se rechaza una sola vez y los motivos se unen con `, ` en ese orden: primero el límite individual y luego el límite diario.
- Los valores exactos de los límites se consideran válidos; se superan solo con valores estrictamente mayores.
- El resultado se guarda con estado **Aprobada** o **Rechazada**, el tipo evaluado, el motivo cuando aplica y las fechas de ocurrencia y evaluación.
- Si ya existe una evaluación para la misma transacción, no se crea otra ni se vuelve a notificar el resultado.

### Actualización de estado

- Al recibir el resultado de la validación se actualiza el estado de la transacción.
- Si la transacción fue rechazada se conserva el motivo. Si fue aprobada, no queda motivo de rechazo.
- Si la transacción no existe se registra el error y el proceso continúa con el siguiente resultado.

## Valor

- El registro de transacciones responde sin esperar la decisión antifraude.
- Las reglas de rechazo son explícitas, reproducibles y auditables mediante el motivo guardado.
- El reintento de un mensaje repetido no duplica evaluaciones ni resultados.

## Límites

- La validación se hace contra la fecha UTC actual, no contra la zona horaria del usuario.
- El límite diario se calcula sobre las evaluaciones ya guardadas para la misma cuenta origen y el mismo tipo de transferencia; cada tipo tiene su propio cupo diario. No existen cuentas como entidades propias.
- No hay alertas, bloqueo de cuentas ni flujos de revisión manual: solo aprobado o rechazado.
- No hay edición ni eliminación de transacciones; solo registro, consulta, listado, resumen y actualización de estado como consecuencia de la validación.
