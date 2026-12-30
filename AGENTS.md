# TransactionManager — reglas específicas

Las reglas comunes están en `C:\Users\ASUS\.config\opencode\AGENTS.md` (se cargan siempre). Este archivo solo agrega lo propio de TransactionManager y las excepciones; no repite la arquitectura ni las convenciones globales. El proyecto activo es `D:\Repositories\TransactionManager`.

## Producto y dominio

- TransactionManager procesa transacciones financieras entre cuentas con validación antifraude asíncrona por Kafka. Es una aplicación de demostración sin autenticación, roles, multi-tenant ni licencia Maat: no se inventan mientras el alcance no lo pida.
- Dos servicios autónomos, cada uno con su solución, su lógica, su base PostgreSQL y sus adaptadores Kafka (sin proyectos compartidos entre ellos):
  - `TransactionService` (`TransactionService/`): Minimal API para registrar, consultar, listar y resumir transacciones; publica `transactions.created`; consume `transactions.validated` y actualiza estados; expone `/health` y Swagger en `Development`. Base `transaction_service`.
  - `AntiFraudService` (`AntiFraudService/`): `AntiFraud.Worker` contiene y ejecuta toda la validación antifraude; consume `transactions.created`, aplica las reglas, persiste `FraudAssessment` y publica `transactions.validated`. Base `antifraud_service`.
- Eventos Kafka: `transactions.created` (API → worker) y `transactions.validated` (worker → API). En eventos los estados/tipos viajan numéricos (`Pending=1`, `Approved=2`, `Rejected=3`; `Internal=1`, `External=2`); en HTTP los enums viajan como texto. Solo existen dos tipos de transferencia: `Internal` y `External`.
- Dominio en inglés (`Transaction`, `FraudAssessment`, `AccountId`, `Amount`, `TransferType`, `Status`). Interfaz y documentación de negocio en español claro.
- **Regla antifraude que no se cambia sin pedido:** los límites dependen del tipo de transferencia y se evalúan por cuenta origen + tipo + día UTC:
  - `Internal`: máximo `2000` por transacción y `20000` acumulados en el día.
  - `External`: máximo `1000` por transacción y `10000` acumulados en el día.
  - Motivos: `Transaction amount cannot exceed: <límite>` y `Total transactions for the day cannot exceed <límite>`; si se incumplen ambos se unen con `, ` en ese orden. Límites exactos permitidos. El worker es idempotente por `transactionId`.
- No commitear secretos ni archivos de entorno locales.

## Fuentes de verdad

| Tema | Fuente |
|---|---|
| Visión general, diagramas y arranque | `README.md` |
| Tablero estándar: historias, alcance, criterios y hallazgos (empezar aquí) | `docs/board/README.md` |
| Reglas de negocio | `docs/negocio/README.md` |
| Arquitectura y contrato técnico | `docs/tecnica/README.md` |
| Referencia externa de arquitectura/UI | `D:\Repositories\orvics\thoth-app` |

## Backend — específico de TransactionManager

- **.NET 11** (`net11.0`), EF Core 11, Npgsql, PostgreSQL 16, MediatR 12.4.1 (sin licencia), FluentValidation 12, Confluent.Kafka 2.9.
- **Dos soluciones independientes con `src/` y `test/` separados:** `TransactionService/TransactionService.sln` (`src/TransactionService.Api`, `.Application`, `.Domain`, `.Infrastructure`; `test/TransactionService.Domain.Test`, `.Application.Test`, `.Test.Data`) y `AntiFraudService/AntiFraudService.sln` (`src/AntiFraud.Worker` con `Domain/`, `Application/Features/Validate/`, `MessageBus/Kafka/`, `Persistence/`, `Migrations/`; `test/AntiFraud.Worker.Test`). Ninguna referencia proyectos de la otra; no hay proyectos compartidos.
- **Minimal APIs obligatorias** en `TransactionService.Api`: prohibidos los Controllers MVC (`ControllerBase`, `[ApiController]`). Cadena endpoint → `ISender` → handler MediatR → dominio/repositorio → EF Core.
- **Vertical slices:** casos de uso en `Features/.../{Caso}/` con Command/Query, Handler, Validator y DTO en archivos separados; un tipo público por archivo. Dominio: `Entities/{Agregado}/` con `ValueObjects`, `Enums`, `Events`, `Exceptions`; contratos en `Repositories`/`Services`; compartido en `SharedKernel` (TransactionService) o carpetas propias del worker.
- **Persistencia y bases separadas:** `TransactionDbContext` con tabla `Transactions` en la base `transaction_service`; `AntiFraudDbContext` con tabla `FraudAssessments` en la base `antifraud_service`. Cada `Program.cs` ejecuta `Database.Migrate()` en `Development` sobre su propia base. PostgreSQL local del compose en `localhost:5435` (usuario/clave `transaction_manager`); overrides por `ConnectionStrings__DefaultConnection`.
- **Migraciones EF:**

```bash
# Desde TransactionService/
dotnet ef migrations add NombreDescriptivo \
  --project src/TransactionService.Infrastructure/TransactionService.Infrastructure.csproj \
  --startup-project src/TransactionService.Api/TransactionService.Api.csproj

# Desde AntiFraudService/
dotnet ef migrations add NombreDescriptivo \
  --project src/AntiFraud.Worker/AntiFraud.Worker.csproj
```

  - Crear y revisar `Up`/`Down`; nunca ejecutar `database update`, `database drop` ni `migrations remove` sin pedido explícito. No borrar `Migrations/` ni regenerar `InitialPostgres`. Las migraciones se aplican arrancando cada servicio en `Development`.
- **Configuración:** `appsettings.json` de cada servicio es el canónico local (conexión a su PostgreSQL, sección `Kafka`); `appsettings.Development.json` queda `{}`. Sin licencia ni configuración de MediatR (producto de muestra no desplegado). Secretos reales fuera de Git. No hardcodear brokers, tópicos ni cadenas de conexión en código.
- **Listados GET:** parámetros `page` (1-based), `pageSize` (default 10, tope 100), `searchTerm`, `status`, `sortBy` (whitelist), `sortOrder` (`asc`/`desc`); respuesta `{ items, page, pageSize, totalCount, totalPages }`. Resumen en `/api/transactions/summary` con conteos y montos `totalAmount`, `pendingAmount`, `approvedAmount`, `rejectedAmount`. Repositorio con `CountAsync` + `Skip`/`Take` + orden por whitelist.
- **Asincronía total:** `async`/`await`, `CancellationToken` propagado, sin `.Result`, `.Wait()`, `GetAwaiter().GetResult()` ni `async void`.
- **Pruebas:** xUnit + NSubstitute + FluentAssertions en los proyectos de prueba de cada solución; toda lógica nueva o cambiada de dominio/aplicación lleva pruebas en el mismo cambio (camino feliz y bordes).
- **Comandos:**

```bash
docker compose up -d
dotnet restore TransactionService/TransactionService.sln
dotnet build TransactionService/TransactionService.sln
dotnet test TransactionService/TransactionService.sln
dotnet build AntiFraudService/AntiFraudService.sln
dotnet test AntiFraudService/AntiFraudService.sln
cd TransactionService/src/TransactionService.Api && dotnet run
cd AntiFraudService/src/AntiFraud.Worker && dotnet run
```

- **Cobertura backend:** cada proyecto de prueba tiene `coverlet.collector` y un `coverlet.*.runsettings` propio junto al `.csproj` (Cobertura). Todas las suites de un servicio instrumentan todos los ensamblados de producción de ese servicio; se excluye como cableado no testeable: `Migrations/**`, `Program.cs`, `DependencyInjection/**`, `*DbContextFactory.cs` y `Subscriber/**` de Kafka. `scripts/transactionservice-coverage.ps1` y `.sh` ejecutan las 4 suites de TransactionService, fusionan Cobertura y generan `artifacts/TransactionService/coverage-html/index.html`; `scripts/antifraudservice-coverage.ps1` y `.sh` hacen lo propio con la suite de AntiFraud.Worker en `artifacts/AntiFraudService/coverage-html/index.html`. Ambos requieren ReportGenerator global (`dotnet tool install -g dotnet-reportgenerator-globaltool`) e imprimen la ruta del informe al final. No se excluye lógica de negocio.

- **Docker Compose local (raíz):** PostgreSQL 16 en `5435` con dos bases (`transaction_service` y `antifraud_service`, inicializadas por `infra/postgres/init.sql`), Kafka en `9092`, Zookeeper en `2181`. No usar `docker compose down -v` salvo pedido (borra el volumen de datos).

## Frontend — específico de TransactionManager

- Angular 22 standalone, Angular Material, SCSS, feature-first: `frontend/src/app/core`, `shared` y `features/transactions` con `data-access/`; rutas con carga diferida (`loadComponent`). Sin NgModules nuevos.
- Textos directos en inglés (sin Transloco ni multi-idioma); no exponer infraestructura (Kafka, brokers, PostgreSQL, rutas internas, logs) en la interfaz.
- Local: `http://localhost:4200`; `environment.ts` con `apiUrl: 'http://localhost:5268/api'` (llamada directa, CORS habilitado en la API); `environment.prod.ts` con `apiUrl: '/api'`.
- Fechas: ISO UTC en la API y `DatePipe` con locale `en-US` en pantalla; montos con `currency:'COP'`; no hardcodear offsets ni hacer aritmética de fechas con `toISOString().slice`.
- Listados: búsqueda con debounce de 300 ms (sin botón "Filtrar"; Enter/lupa fuerza la búsqueda), filtro por estado, orden por cabecera con `mat-sort-header`, paginación de servidor con `DEFAULT_PAGE_SIZE`/opciones; zebra/hover; al filtrar u ordenar vuelve a página 1; estados de carga, vacío y error. Refresco automático mientras haya transacciones pendientes, con limpieza con `takeUntilDestroyed()`.
- Angular 22 corre zoneless por defecto: tras callbacks asíncronos (HTTP, timers, polling) actualiza la vista con señales o `ChangeDetectorRef.markForCheck()`; no dependas de Zone.js.
- Pruebas: lógica no trivial lleva `*.spec.ts` junto al archivo; `npm test` y `npm run build` deben pasar. Cobertura con `npm run test:coverage` (`@vitest/coverage-v8` en `angular.json`; excluye solo specs y cableado `main.ts`, `environments/**`, `app.config.ts`, `*.routes.ts`), HTML en `frontend/coverage/transaction-manager-frontend/index.html`; `scripts/frontend-coverage.ps1` y `scripts/frontend-coverage.sh` ejecutan las pruebas, generan el informe e imprimen su ruta.

## Documentación — específico de TransactionManager

- Cada funcionalidad entregada o ampliada actualiza su pareja `docs/negocio/NN-slug.md` + `docs/tecnica/NN-slug.md` e índices `docs/negocio/README.md` y `docs/tecnica/README.md`.
- `README.md` raíz es la vitrina de GitHub: diagramas Mermaid actualizados, arranque verificado, contratos y enlaces; sin texto de relleno ni funcionalidades no implementadas.
- El tablero es `docs/board/README.md` y las historias viven allí. No hay carpeta de bugs.

## Entorno local

- `TransactionService.Api`: HTTP **5268**, HTTPS **7159**; Swagger `/swagger` en `Development`. `AntiFraud.Worker`: sin puerto HTTP.
- Frontend: **http://localhost:4200**.
- PostgreSQL: **5435** (bases `transaction_service` y `antifraud_service`, usuario/clave `transaction_manager`); Kafka: **9092**; Zookeeper: **2181**.
- Antes de detener procesos o contenedores, identifica que sean de este proyecto; no toques los PostgreSQL de otros repositorios del ecosistema que ya ocupan 5432–5434.
