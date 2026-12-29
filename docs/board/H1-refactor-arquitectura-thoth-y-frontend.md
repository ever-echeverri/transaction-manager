# H1 — Refactor backend a arquitectura Thoth y frontend Angular

**Estado:** Entregada — validación manual pendiente del usuario
**Área:** backend · frontend · documentación
**Referencia:** `D:\Repositories\orvics\thoth-app`

## 1. Alcance

Rehacer TransactionManager con la arquitectura, tecnología y distribución de Thoth, conservando la lógica de negocio existente (transacciones financieras, validación antifraude asíncrona por Kafka y actualización de estado) y agregando el frontend Angular que hoy no existe.

- **Backend:** .NET 11, Minimal APIs, CQRS con MediatR, vertical slices, capas tipo hexagonal (`Domain`, `Application`, `Infrastructure`, `Api` + worker), EF Core con PostgreSQL 16, Kafka, Swagger/OpenAPI, health check, migraciones incrementales y pruebas unitarias.
- **Infraestructura local:** `docker-compose.yml` con PostgreSQL 16, Zookeeper y Kafka; el ambiente se levanta con `docker compose up -d`.
- **Frontend:** Angular 22 standalone, Angular Material, feature-first, carga diferida, pantallas de listado/detalle/registro de transacciones con resumen, filtros, búsqueda, orden y paginación; pruebas unitarias.
- **Documentación:** README de GitHub con diagramas Mermaid completos (arquitectura, flujo/eventos, secuencia, modelo de datos, estados), guía de arranque, contratos, reglas de negocio y pareja `docs/negocio` + `docs/tecnica`.
- **Limpieza:** se elimina el backend legacy de la raíz (`TransactionService/`, `AntiFraudService/`) y los archivos SQLite versionados; el backend vive en `backend/` y el frontend en `frontend/`.

## 2. Lógica de negocio que se conserva

1. **Registrar transacción** (`POST /api/transactions`):
   - `sourceAccountId` y `targetAccountId` son GUID no vacíos.
   - `amount` debe ser mayor que 0.
   - `transferType`: `Internal` (1), `External` (2), `Payment` (3).
   - La transacción nace en estado `Pending` con fecha UTC (`occurredAtUtc`).
   - Se publica el evento `transactions.created` en Kafka (camelCase).
2. **Validación antifraude** (`AntiFraud.Worker`, consume `transactions.created`):
   - Monto individual mayor a **2000** → rechazo con motivo `Transaction amount cannot exceed: 2000`.
   - Suma del día UTC para la misma cuenta origen (transacciones ya evaluadas) + monto nuevo mayor a **20000** → rechazo con motivo `Total transactions for the day cannot exceed 20000`.
   - Si se cumplen ambos, se rechaza y los motivos se unen con `, ` en ese orden.
   - Se persiste la evaluación (`FraudAssessment`) con estado `Approved` o `Rejected`, motivo y fecha; se publica `transactions.validated` (`transactionId`, `status`, `rejectionReason`).
   - Se añade tolerancia a redelivery: si ya existe evaluación para el `transactionId`, se omite sin volver a publicar.
3. **Actualizar estado** (`TransactionService`, consume `transactions.validated`):
   - Busca la transacción por id; si no existe registra el error y continúa.
   - Actualiza estado (`Approved`/`Rejected`) y guarda el motivo de rechazo.

## 3. Arquitectura objetivo

```
backend/
  TransactionManager.sln
  src/Core/TransactionManager.Domain
  src/Core/TransactionManager.Application
  src/Infrastructure/TransactionManager.Infrastructure
  src/Infrastructure/TransactionManager.Api
  src/Infrastructure/TransactionManager.AntiFraud.Worker
  test/UnitTest/TransactionManager.Domain.Test
  test/UnitTest/TransactionManager.Application.Test
  test/UnitTest/TransactionManager.Test.Data
frontend/
  src/app/core, shared, features/transactions
docs/negocio, docs/tecnica, docs/board
docker-compose.yml
global.json
```

- Un solo `TransactionManagerDbContext` en PostgreSQL con tablas `Transactions` y `FraudAssessments`; migración `InitialPostgres`; `Database.Migrate()` solo en `Development` al arrancar la API.
- Servicios: API HTTP en `https://localhost:7159` / `http://localhost:5268` (Swagger en `/swagger`); worker antifraude sin puerto HTTP.
- Kafka local en `localhost:9092`; tópicos `transactions.created` y `transactions.validated`; opciones en `appsettings.json`.
- JSON de API camelCase con enums como string; eventos Kafka conservan status numérico (1/2/3) para compatibilidad del contrato.
- CORS explícito para `http://localhost:4200` y `https://localhost:4200`.
- Contrato HTTP:
  - `POST /api/transactions` → 201 con detalle y `Location`; 400 con ProblemDetails si la entrada es inválida.
  - `GET /api/transactions/{id}` → 200 detalle; 404 si no existe.
  - `GET /api/transactions?page&pageSize&searchTerm&status&sortBy&sortOrder` → paginado `{ items, page, pageSize, totalCount, totalPages }`; `pageSize` con tope 100; `sortBy` con whitelist (`createdAtUtc`, `occurredAtUtc`, `amount`, `status`, `transferType`); orden `asc`/`desc`.
  - `GET /api/transactions/summary` → `{ totalCount, pendingCount, approvedCount, rejectedCount, totalAmount }`.
  - `GET /health` → estado del servicio y de la base de datos.
- Frontend Angular en `http://localhost:4200` con proxy `/api` → `http://localhost:5268`; pantallas `/transactions` (resumen + listado filtrable), `/transactions/new` (formulario) y `/transactions/:id` (detalle y seguimiento de estado); refresco automático mientras haya transacciones pendientes.

## 4. Criterios de aceptación

- [x] `dotnet build backend/TransactionManager.sln` sin errores y `dotnet test backend/TransactionManager.sln` en verde.
- [x] Pruebas de dominio y aplicación cubren: creación válida, cuenta vacía, monto inválido, límite individual, límite diario, ambos motivos, aprobación, actualización de estado y transacción inexistente.
- [x] Migración `InitialPostgres` presente y revisada; sin `database update` ni bases SQLite.
- [x] `docker compose config` válido; `README.md` explica `docker compose up -d`, arranque de API, worker y frontend.
- [x] API usa Minimal APIs, MediatR y vertical slices; no quedan Controllers MVC ni interfaces de caso de uso legacy.
- [x] Frontend: `npm run build` y `npm test` en verde; listado con búsqueda, filtro, orden y paginación; alta y detalle funcionales contra el contrato; estilos consistentes y responsivos.
- [x] README con diagramas Mermaid de arquitectura, flujo Kafka, secuencia, modelo de datos y estados; sin relleno.
- [x] Pareja `docs/negocio/01-...` + `docs/tecnica/01-...` e índices actualizados.
- [x] `verifier` revisa y emite veredicto; hallazgos corregidos antes de cerrar.
- [x] Validación manual del usuario listada (no marcada como ✅).

## 5. Tareas por área

### Lead
- Reorganizar el repositorio a `backend/` y `frontend/`; eliminar legacy; `global.json`; `docker-compose.yml`; `.gitignore`.
- Mantener el tablero y coordinar encargos.
- Redactar README raíz con diagramas y enlazar documentación.
- Actualizar `AGENTS.md` con el estado final.

### backend-dev
- Crear solución, proyectos y código completo en `backend/`.
- Lógica de dominio, handlers MediatR, validadores, repositorios, DbContext/PostgreSQL, migración `InitialPostgres`, Kafka publisher/consumers, endpoints, Swagger, health, configuración y Dockerfiles.
- Pruebas unitarias en `backend/test/UnitTest/`.
- Documentación asignada: `docs/negocio/01-transacciones-y-validacion-antifraude.md`, `docs/tecnica/01-arquitectura-y-api.md` y actualización de ambos índices.

### frontend-dev
- Crear app Angular 22 standalone + Material en `frontend/` con la estructura feature-first.
- Pantallas, servicios HTTP, proxy, estilos, manejo de estados de carga/error/vacío, pruebas unitarias.
- Archivos permitidos: solo `frontend/`.

### verifier
- Revisar el cambio completo contra este documento y `AGENTS.md`; ejecutar build y pruebas de backend y frontend; verificar migración y compose; devolver veredicto.

## 6. Hallazgos y pendientes

- **Verificación (vuelta 1):** `HAY QUE CAMBIAR` por 4 hallazgos Media y 1 Baja. Corregidos: regla origen ≠ destino añadida por error en el formulario (eliminada); carrera del debounce al limpiar filtros; refresco automático basado solo en la página visible (ahora usa `summary.pendingCount`); estado desactualizado del tablero; redacción de búsqueda en la documentación técnica.
- **Verificación (vuelta 2):** `LISTO`. Sin hallazgos Alta ni Media. Quedaba 1 Baja no bloqueante (un `pendingCount` obsoleto podía mantener el refresco activo si fallaba `/summary`), corregida por `lead` en `transactions-list.component.ts`; `npm test` (45/45) y `npm run build` en verde tras el ajuste.
- **Pendiente de validación manual del usuario (no certificado):**
  1. `docker compose up -d` y comprobar `postgres` (5435) y `kafka` (9092) saludables.
  2. Arrancar la API en `Development` (aplica la migración `InitialPostgres`), abrir `http://localhost:5268/health` y `http://localhost:5268/swagger`.
  3. Arrancar `TransactionManager.AntiFraud.Worker`.
  4. `cd frontend && npm install && npm start`, abrir `http://localhost:4200`.
  5. Crear una transacción con monto ≤ 2000 (debe terminar `Approved`); crear una con monto > 2000 (debe terminar `Rejected` con su motivo); crear varias hasta superar 20000 en el día para validar el límite diario.
  6. Probar búsqueda, filtro por estado, orden por columnas, paginación y refresco automático; revisar el diseño responsivo.
  7. Detener los servicios y `docker compose down` al terminar.
