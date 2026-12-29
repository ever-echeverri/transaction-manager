# TransactionManager — Interfaz web

Aplicación Angular 22 (standalone, Angular Material, SCSS) para operar TransactionManager contra la API local de `TransactionService.Api`. Consume únicamente la API HTTP: nunca Kafka, la base de datos ni servicios de infraestructura.

## Comandos

```bash
cd frontend
npm install
npm start          # http://localhost:4200 con proxy /api -> http://localhost:5268
npm run build      # compilación de producción
npm test           # pruebas unitarias (vitest, sin modo watch)
```

Requisitos: Node `^22.22.3 || ^24.15.0 || ^26.0.0` y la API local disponible en `http://localhost:5268` para usar la aplicación en desarrollo.

## Pantallas

| Ruta | Descripción |
|---|---|
| `/transactions` (ruta inicial) | Resumen de conteos y monto total, búsqueda con retardo de 300 ms (Enter o lupa fuerza la búsqueda), filtro por estado, orden por cabeceras, paginación de servidor (10 por defecto; 10, 25, 50 y 100), refresco automático cada 5 s mientras haya transacciones pendientes, estados de carga, vacío y error. |
| `/transactions/new` | Formulario para registrar una transacción: cuentas origen y destino (identificador único), tipo de transferencia (Interna o Externa) y monto mayor que cero; la ayuda indica los límites de cada tipo. Al guardar navega al detalle. |
| `/transactions/:id` | Detalle con estado, cuentas, tipo, monto, fechas, motivo de rechazo destacado y línea de tiempo del ciclo (Registrada → En validación antifraude → Aprobada o Rechazada). Si está pendiente, consulta el estado cada 4 s. Estado 404 claro. |

## Organización

- `src/app/core`: constantes de paginación, traducción de errores HTTP y etiquetas del paginador.
- `src/app/shared`: componentes y validadores reutilizables sin dominio.
- `src/app/features/transactions`: modelo, acceso a datos (`data-access/`), utilidades de formato/etiquetas, componentes y páginas; rutas propias con carga diferida.
- `src/environments`: `apiUrl` (`/api` en ambos ambientes); `proxy.conf.json` redirige `/api` a la API local.

## Presentación

- Fechas: la API entrega ISO UTC y la interfaz las muestra con `DatePipe` y locale `es-CO`.
- Montos: `currency:'COP'` con locale `es-CO`; la API recibe números.
- Errores: ProblemDetails se traducen a mensajes claros en español; nunca se muestran detalles técnicos de infraestructura.
