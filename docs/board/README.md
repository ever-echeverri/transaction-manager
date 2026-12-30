# Tablero — TransactionManager

> Tablero estándar del proyecto. Aquí se leen y escriben las historias, su alcance, criterios de aceptación, tareas y hallazgos abiertos. Cualquier sesión nueva empieza por aquí.

## 1. Fuentes de verdad

| Tema | Documento |
|---|---|
| Arranque y flujo de servicios | [`README.md`](../../README.md) |
| Reglas del proyecto | [`AGENTS.md`](../../AGENTS.md) y el `AGENTS.md` global |
| Documentación de negocio | [`docs/negocio/README.md`](../negocio/README.md) |
| Documentación técnica | [`docs/tecnica/README.md`](../tecnica/README.md) |

## 2. Estado actual

- Backend .NET 11 con dos servicios autónomos en la raíz: `TransactionService/` (`src/` con Api, Application, Domain, Infrastructure; `test/` con Domain.Test, Application.Test, Api.Test, Infrastructure.Test y Test.Data; base `transaction_service`; 103 pruebas) y `AntiFraudService/` (`src/AntiFraud.Worker` con la validación antifraude; `test/AntiFraud.Worker.Test`; base `antifraud_service`; 60 pruebas). EF Core/PostgreSQL 16, Kafka, migración `InitialPostgres` propia en cada servicio (y `AddTransferTypeToFraudAssessments` en AntiFraudService).
- Frontend Angular 22 en `frontend/` con pantallas de listado, alta y detalle de transacciones, sobre Angular Material (102 pruebas), todo en inglés.
- Infraestructura local en `docker-compose.yml` (PostgreSQL 16 en 5435 con dos bases vía `infra/postgres/init.sql`, Kafka 9092, Zookeeper 2181).
- Documentación en `README.md`, `docs/negocio/` y `docs/tecnica/`.

## 3. Decisiones

| # | Decisión | Motivo | Dónde se reflejó |
|---|---|---|---|
| D1 | **PostgreSQL 16 en Docker Compose** con una base por servicio (`transaction_service`, `antifraud_service`) en lugar de SQLite. | El entorno ya exige Docker para Kafka; cada servicio conserva su propia persistencia. | `docker-compose.yml`, `infra/postgres/init.sql`, H1, H2 |
| D2 | **Dos servicios autónomos en la raíz** (`TransactionService/` y `AntiFraudService/`) y frontend Angular en `frontend/`. | Corrige H1: cada servicio debe ser dueño de su lógica, persistencia y adaptadores Kafka como en el proyecto original. | H2, `AGENTS.md`, `README.md` |
| D3 | **Eventos Kafka con status numérico (1/2/3)** y API JSON con enums como string. | Conserva el contrato de eventos existente y mejora el contrato HTTP para la interfaz. | H1, H2 |
| D4 | **MediatR 12.4.1 sin licencia** y `transaction_manager`/`antifraud_service` con `totalAmount`, `pendingAmount`, `approvedAmount`, `rejectedAmount` en el resumen. | Producto de muestra no desplegado; sin ruido de licencia y montos claros por estado. | H2, `README.md` |

## 4. Historias

| ID | Historia | Área | Estado |
|---|---|---|---|
| [H1](H1-refactor-arquitectura-thoth-y-frontend.md) | Refactor backend a arquitectura Thoth y frontend Angular | backend · frontend · docs | Corregida por H2 |
| [H2](H2-restaurar-responsabilidades-servicios.md) | Restaurar responsabilidad propia de TransactionService y AntiFraudService | backend · docs | Entregada — validación manual pendiente |
| [H3](H3-separar-codigo-y-pruebas.md) | Separar código principal y pruebas en `src/` y `test/` | backend · docs | Entregada — validación manual pendiente |
| [H4](H4-pruebas-api-e-infraestructura.md) | Agregar pruebas para TransactionService.Api y TransactionService.Infrastructure | backend · docs | Entregada |
| [H5](H5-patron-pruebas-arrange-act-asserts.md) | Estandarizar pruebas con Arrange / Act / Asserts Mocks / Asserts callback y NSubstitute | backend · docs | Entregada |
| [H6](H6-pruebas-persistencia-validacion-kafka.md) | Completar pruebas de persistencia, validación y Kafka en AntiFraudService y TransactionService | backend · docs | Entregada |
| [H7](H7-limites-por-tipo-transferencia.md) | Límites antifraude por tipo de transferencia (Internal/External) | backend · frontend · docs | Entregada |
| [H8](H8-cobertura-codigo.md) | Cobertura de código y cierre de brechas | backend · frontend · docs | Entregada — validación manual pendiente |

## 5. Bitácora

### Sesión 1 — 22 dic 2026
- Configuración inicial de agentes del repositorio: se creó `AGENTS.md` con reglas específicas de TransactionManager y se levantó el tablero estándar.
- Se registró la ruta objetivo: refactor breve a `backend/` y frontend Angular en `frontend/` (referencia `thoth-app`), pendiente de definir alcance y criterios.

### Sesión 2 — 22 dic 2026
- Usuario aprobó PostgreSQL 16 en Docker Compose y documentación gráfica de alto valor para GitHub.
- Se registró y arrancó la historia H1 (refactor completo a arquitectura Thoth + frontend Angular).
- H1 implementada y verificada (2 vueltas de `verifier`: LISTO). Backend .NET 11 con PostgreSQL/Kafka, frontend Angular 22, README con diagramas y documentación de negocio/técnica. Validación manual pendiente del usuario.

### Sesión 3 — 29 dic 2026
- Usuario detectó que H1 había centralizado la lógica en proyectos compartidos y dejado el worker sin responsabilidad propia.
- H2: se separaron `TransactionService/` y `AntiFraudService/` como soluciones autónomas, cada una con dominio, aplicación, persistencia PostgreSQL, Kafka y pruebas propios; dos bases en compose; MediatR 12.4.1 sin licencia; contrato HTTP y frontend intactos.
- Verificación `verifier`: primera vuelta con hallazgos menores de documentación (tablero y `frontend/README.md`), corregidos por lead; build y pruebas en verde (22 + 13 + 46). Pendiente validación manual del usuario con los nuevos comandos.

### Sesión 4 — 29 dic 2026
- H3: se separaron `src/` y `test/` en `TransactionService/` y `AntiFraudService/` siguiendo la distribución del proyecto de referencia; soluciones, csproj, factories, Dockerfiles, README, AGENTS y documentación técnica actualizados.
- Build y pruebas en verde tras el movimiento: TransactionService 22/22 y AntiFraud.Worker 13/13.

### Sesión 5 — 29 dic 2026
- H4: se agregaron `TransactionService.Api.Test` (11 pruebas: endpoints, health, ProblemDetails y middleware) y `TransactionService.Infrastructure.Test` (6 pruebas: repositorio EF InMemory, paginación, resumen y UnitOfWork).
- Total TransactionService 39/39; AntiFraud.Worker 13/13; frontend 46/46.

### Sesión 6 — 29 dic 2026
- H5: todas las pruebas backend quedaron con patrón Arrange / Act / Asserts Mocks / Asserts callback; mocks con NSubstitute (incluido `IEventPublisher` en `TransactionService.Api.Test`).
- Suites en verde: TransactionService 39/39 y AntiFraud.Worker 13/13.

### Sesión 7 — 29 dic 2026
- H6: pruebas faltantes de `AntiFraud.Worker` (repositorio EF InMemory, `UnitOfWork`, validator, `ValidationBehavior`, serialización Kafka y `KafkaEventPublisher`) y paridad en `TransactionService` (`ValidationBehavior`, serialización Kafka y `KafkaEventPublisher`).
- Suites en verde: TransactionService 46/46 y AntiFraud.Worker 26/26 (72 backend).

### Sesión 8 — 29 dic 2026
- H7: se retiró el tipo `Payment` y quedaron `Internal` y `External`.
- Límites por tipo: `Internal` 2000 por transacción / 20000 diarios; `External` 1000 por transacción / 10000 diarios. Acumulado diario UTC por cuenta origen + tipo.
- `FraudAssessment` guarda `TransferType`; migración `AddTransferTypeToFraudAssessments` en `antifraud_service`; `AntiFraudRuleService`, handler, repositorio, UI y docs actualizados con pruebas por tipo.
- Suites en verde: TransactionService 46/46, AntiFraud.Worker 33/33, frontend 47/47. Todo el frontend y mensajes de error en inglés; estándar de API no disponible agregado.

### Sesión 9 — 29 dic 2026
- H8: cobertura de código equivalente a la configuración de Thoth. Backend con `coverlet.collector` + `coverlet.*.runsettings` por proyecto de prueba; scripts de cobertura por área: `scripts/transactionservice-coverage.*` (reporte en `artifacts/TransactionService/coverage-html/index.html`), `scripts/antifraudservice-coverage.*` (reporte en `artifacts/AntiFraudService/coverage-html/index.html`) y `scripts/frontend-coverage.*` (`frontend/coverage/transaction-manager-frontend/index.html`), todos ejecutan las pruebas de su área con ReportGenerator/npm y muestran la ruta del informe.
- Verificación (línea base previa a H8): scripts ejecutados; 5 suites backend en verde (46 + 33) y frontend 47/47; cobertura inicial backend 64.9% de líneas; frontend 76.78% líneas. Documentado en `README.md`, `frontend/README.md`, `AGENTS.md` y `docs/tecnica/01-arquitectura-y-api.md`.

### Sesión 10 — 29 dic 2026
- H8: cobertura real y cierre de brechas. Runsettings por servicio instrumentando todos los ensamblados de producción; excluidos migraciones, `Program.cs`, DI, factories de diseño EF y subscribers Kafka; 84 pruebas backend nuevas (79 → 163) y 55 frontend (47 → 102); búsqueda de repositorio portable/testeable con EF InMemory (`ToLower().Contains`, comportamiento case-insensitive y `%`/`_` literales conservado); summary Swagger de `/health` traducido a inglés.
- Resultado: backend **99,5 % líneas (1227/1233) y 100 % ramas (146/146)**; frontend **99,79 % líneas (478/479), 98,49 % ramas (261/265) y 100 % funciones**. Sin cubrir solo: constructor privado EF de `AccountId.cs:9` (ambos servicios), constantes `const` de `AntiFraudRuleService.cs:7-10` y una rama defensiva inalcanzable en `http-error.util.ts:51`.
- Verificación `verifier`: código, pruebas, builds y cobertura conformes; hallazgo de documentación técnica/bitácora desactualizada corregido por el lead. Suites en verde: TransactionService 103/103, AntiFraud.Worker 60/60, frontend 102/102. Estado: entregada, validación manual pendiente.
