# 01 — Arquitectura y API

## Arquitectura

Dos servicios .NET 11 autónomos, cada uno con su propia solución, su lógica de dominio y aplicación, su base PostgreSQL y sus adaptadores Kafka. Ninguna solución referencia proyectos de la otra y no existen proyectos compartidos entre servicios. Cada servicio usa arquitectura hexagonal, vertical slices y CQRS con MediatR 12.4.1 (sin licencia ni configuración de licencia).

### TransactionService

Solución `TransactionService/TransactionService.sln`. Registra transacciones (Minimal API), consulta detalle, listado y resumen paginados, publica `transactions.created` y consume `transactions.validated` para actualizar estado y motivo.

| Proyecto | Responsabilidad |
|---|---|
| `TransactionService.Domain` | Entidad `Transaction`, valores `AccountId` y `Amount`, enums, eventos de integración (`TransactionCreatedEvent`, `TransactionValidatedEvent`), excepciones, interfaces de repositorio, unit of work, resumen y publicador de eventos. |
| `TransactionService.Application` | Casos de uso en `Features/Transactions/{Create,UpdateStatus,GetById,List,Summary}`. Cada caso separa Command/Query, Handler, Validator y DTO. `Features/Common/ValidationBehavior` ejecuta FluentValidation en la tubería de MediatR. |
| `TransactionService.Infrastructure` | `TransactionDbContext` (Npgsql/PostgreSQL) con configuración EF, `TransactionRepository`, `UnitOfWork` y `TransactionDbContextFactory` de diseño; opciones y publicador/consumidor de Kafka en `Messaging/Kafka/{Publisher,Subscriber}`; serialización JSON; `Migrations/` y registro de dependencias. |
| `TransactionService.Api` | Minimal APIs, Swagger en `Development`, CORS, ProblemDetails, `/health` y hospeda el consumidor de `transactions.validated`. Ejecuta `Database.Migrate()` en `Development`. |
| `TransactionService.Domain.Test` | Pruebas del dominio de `Transaction`. |
| `TransactionService.Application.Test` | Pruebas de handlers y validadores con NSubstitute. |
| `TransactionService.Api.Test` | Pruebas de endpoints (WebApplicationFactory + EF InMemory), health y `ExceptionHandlingMiddleware`. |
| `TransactionService.Infrastructure.Test` | Pruebas de `TransactionRepository`, `UnitOfWork`, paginación/orden, resumen y DbContext InMemory. |
| `TransactionService.Test.Data` | Objetos madre y `FixedTimeProvider` para pruebas. |

### AntiFraudService

Solución `AntiFraudService/AntiFraudService.sln`. Es dueño de toda la validación antifraude: consume `transactions.created`, aplica las reglas, persiste `FraudAssessment` y publica `transactions.validated`.

| Proyecto / carpeta | Responsabilidad |
|---|---|
| `AntiFraud.Worker` | Proyecto único `Microsoft.NET.Sdk.Worker` con su lógica en carpetas: `Domain` (`FraudAssessment`, `AntiFraudRuleService`, `FraudEvaluationResult`, value objects, enums, eventos, interfaces de repositorio y publicador), `Application/Features/Validate` (Command, Handler, Validator, resultado) y `Application/Common` (`ValidationBehavior`), `MessageBus/Kafka/{Publisher,Subscriber}` (consumidor de `transactions.created`, publicador de `transactions.validated`, opciones y serialización), `Persistence` (`AntiFraudDbContext`, configuraciones, `FraudAssessmentRepository`, `UnitOfWork` y `AntiFraudDbContextFactory` de diseño) y `Migrations`. Ejecuta `Database.Migrate()` en `Development`. |
| `AntiFraud.Worker.Test` | Pruebas propias de reglas antifraude, `FraudAssessment` y handler de validación (incluida la idempotencia). |

Flujo de una petición: endpoint (`MapGet`/`MapPost`) → `ISender` → handler MediatR → dominio/repositorio → EF Core. Los consumidores abren un scope por mensaje, resuelven `ISender` y ejecutan el caso de uso correspondiente. Las interfaces de dominio se implementan en cada servicio y se registran en su `Program.cs` o extensión de dependencias.

## Dominio y persistencia

Cada servicio tiene su propio `DbContext` y su propia base PostgreSQL:

| Servicio | DbContext | Base de datos | Tabla |
|---|---|---|---|
| TransactionService | `TransactionDbContext` | `transaction_service` | `Transactions` |
| AntiFraudService | `AntiFraudDbContext` | `antifraud_service` | `FraudAssessments` |

### `Transactions` (base `transaction_service`)

| Columna | Tipo PostgreSQL | Notas |
|---|---|---|
| `Id` | `uuid` | PK, generada en dominio. |
| `SourceAccountId` | `uuid` | Obligatoria. |
| `TargetAccountId` | `uuid` | Obligatoria. |
| `Amount` | `numeric(18,2)` | Mayor que cero. |
| `TransferType` | `character varying(20)` | `Internal` o `External`. |
| `Status` | `character varying(20)` | `Pending`, `Approved`, `Rejected`. |
| `OccurredAtUtc` | `timestamp with time zone` | Fecha UTC de ocurrencia. |
| `CreatedAtUtc` | `timestamp with time zone` | Fecha UTC de registro. |
| `UpdatedAtUtc` | `timestamp with time zone` | Fecha UTC de última actualización. |
| `RejectionReason` | `character varying(500)` | Nulo salvo rechazo. |

Índices: `IX_Transactions_CreatedAtUtc` y `IX_Transactions_Status`.

### `FraudAssessments` (base `antifraud_service`)

| Columna | Tipo PostgreSQL | Notas |
|---|---|---|
| `TransactionId` | `uuid` | PK; garantiza una evaluación por transacción. |
| `SourceAccountId` | `uuid` | Cuenta origen evaluada. |
| `Amount` | `numeric(18,2)` | Monto evaluado. |
| `TransferType` | `character varying(20)` | Tipo evaluado: `Internal` o `External`. |
| `Status` | `character varying(20)` | `Approved` o `Rejected`. |
| `OccurredAtUtc` | `timestamp with time zone` | Fecha UTC de la transacción. |
| `EvaluatedAtUtc` | `timestamp with time zone` | Fecha UTC de la evaluación. |
| `RejectionReason` | `character varying(500)` | Nulo si aprobada. |

Índice: `IX_FraudAssessments_SourceAccountId_TransferType_OccurredAtUtc`.

`AccountId` y `Amount` son value objects que se validan al crearse (`Source account ID cannot be empty.`, `Target account ID cannot be empty.`, `Transaction amount must be greater than zero.`). Las fechas se persisten en UTC (`timestamp with time zone`).

### Migraciones

Cada servicio tiene sus migraciones y snapshot en su propio proyecto:

- `TransactionService/src/TransactionService.Infrastructure/Migrations/` (contexto `TransactionDbContext`): `InitialPostgres`.
- `AntiFraudService/src/AntiFraud.Worker/Migrations/` (contexto `AntiFraudDbContext`): `InitialPostgres` y `AddTransferTypeToFraudAssessments` (columna `TransferType` e índice por cuenta, tipo y fecha).

Cada `Program.cs` ejecuta `Database.Migrate()` solo cuando el entorno es `Development`: la API sobre `transaction_service` y el worker sobre `antifraud_service`. No se ejecuta `database update` ni `database drop` desde herramientas; el usuario aplica las migraciones arrancando cada servicio en `Development`. Los `*DbContextFactory` de diseño leen `ConnectionStrings:DefaultConnection` de `appsettings.json` del servicio o de la variable de entorno `ConnectionStrings__DefaultConnection`.

```bash
# Desde TransactionService/
dotnet ef migrations add NombreDescriptivo \
  --project src/TransactionService.Infrastructure/TransactionService.Infrastructure.csproj \
  --startup-project src/TransactionService.Api/TransactionService.Api.csproj

# Desde AntiFraudService/
dotnet ef migrations add NombreDescriptivo \
  --project src/AntiFraud.Worker/AntiFraud.Worker.csproj
```

Se requiere `dotnet-ef` 11.0.1 (compatible con EF Core 11).

## Contrato HTTP

Servicio `TransactionService.Api`. Base local: `https://localhost:7159` y `http://localhost:5268`. JSON en `camelCase`; los enums se serializan como texto (`Internal`, `Pending`, `Approved`, …). CORS permitido para `http://localhost:4200` y `https://localhost:4200`. Swagger en `/swagger` cuando el entorno es `Development`.

### `POST /api/transactions`

Registra una transacción `Pending` y publica `transactions.created`. Responde `201` con `Location: /api/transactions/{id}` y el detalle.

```json
{
  "sourceAccountId": "11111111-1111-1111-1111-111111111111",
  "targetAccountId": "22222222-2222-2222-2222-222222222222",
  "transferType": "Internal",
  "amount": 150.5
}
```

Respuesta (`201`):

```json
{
  "id": "0f0b7d5e-3a51-4b2d-9e1b-2b1f7f7f0001",
  "sourceAccountId": "11111111-1111-1111-1111-111111111111",
  "targetAccountId": "22222222-2222-2222-2222-222222222222",
  "transferType": "Internal",
  "amount": 150.5,
  "status": "Pending",
  "occurredAtUtc": "2026-04-20T15:00:00Z",
  "createdAtUtc": "2026-04-20T15:00:00Z",
  "updatedAtUtc": "2026-04-20T15:00:00Z",
  "rejectionReason": null
}
```

Errores de validación (`400` ProblemDetails): cuentas vacías, monto menor o igual a cero, tipo de transferencia inexistente o cuerpo inválido. Si Kafka no está disponible, el error se registra en el log y la transacción queda creada igualmente.

### `GET /api/transactions/{id}`

`200` con el detalle (`TransactionDto`); `404` ProblemDetails si no existe.

### `GET /api/transactions`

Parámetros de consulta:

| Parámetro | Regla |
|---|---|
| `page` | 1-based; menor que 1 se normaliza a 1. |
| `pageSize` | Por defecto 10; menor o igual a 0 usa 10; tope 100. |
| `searchTerm` | Texto opcional; se recorta. Busca por identificador de transacción o cuenta (GUID completo), por nombre de tipo/estado y por motivo de rechazo (sin distinguir mayúsculas). |
| `status` | Opcional: `Pending`, `Approved` o `Rejected`; un valor inválido responde `400` ProblemDetails. |
| `sortBy` | Whitelist: `createdAtUtc` (por defecto), `occurredAtUtc`, `amount`, `status`, `transferType`; un valor fuera de la lista usa `createdAtUtc`. |
| `sortOrder` | `asc` o `desc` (por defecto `desc`). |

Respuesta:

```json
{
  "items": [ { "id": "…", "status": "Approved", "amount": 150.5 } ],
  "page": 1,
  "pageSize": 10,
  "totalCount": 1,
  "totalPages": 1
}
```

El repositorio ejecuta `CountAsync`, ordena por la columna permitida y aplica `Skip`/`Take`. La búsqueda de tipo/estado compara contra los nombres de los enums en inglés (`Pending`, `Approved`, `Rejected`, `Internal`, `External`) y el texto libre se compara con `ILike` sobre `RejectionReason` (también en inglés); los GUID completos se comparan como `uuid`, por lo que la consulta se traduce en PostgreSQL sin conversiones de columna.

### `GET /api/transactions/summary`

```json
{
  "totalCount": 10,
  "pendingCount": 2,
  "approvedCount": 5,
  "rejectedCount": 3,
  "totalAmount": 12345.67,
  "pendingAmount": 1500.00,
  "approvedAmount": 8000.00,
  "rejectedAmount": 2845.67
}
```

`totalAmount` suma los montos de todas las transacciones registradas; `approvedAmount`, `pendingAmount` y `rejectedAmount` desglosan el monto por estado. El frontend muestra el monto aprobado como indicador principal y el rechazado como referencia.

### `GET /health`

Comprueba la conexión a la base de datos `transaction_service` y responde `200` si está disponible o `503` si no:

```json
{
  "status": "Healthy",
  "timestampUtc": "2026-04-20T15:00:00Z"
}
```

`status` es `Healthy` o `Unhealthy`; `timestampUtc` es la fecha UTC actual.

### Errores

Todos los errores de negocio y de validación responden `application/problem+json` con `status`, `title`, `detail` e `instance`; los errores de validación agregan `errors` con los campos en `camelCase`. Excepciones no controladas responden `500` con mensaje genérico; el detalle queda en el log.

## Kafka

Cada servicio tiene su propia sección `Kafka` en su `appsettings.json`:

```json
{
  "Kafka": {
    "BootstrapServers": "localhost:9092",
    "GroupId": "transaction-service-api",
    "Topics": {
      "TransactionsCreated": "transactions.created",
      "TransactionsValidated": "transactions.validated"
    }
  }
}
```

`TransactionService.Api` usa `GroupId` `transaction-service-api`; `AntiFraud.Worker` usa `antifraud-service-worker`.

- `transactions.created` (TransactionService → AntiFraud.Worker), publicado por `TransactionService/src/TransactionService.Infrastructure/Messaging/Kafka/Publisher/KafkaEventPublisher.cs` tras guardar la transacción y consumido por `AntiFraudService/src/AntiFraud.Worker/MessageBus/Kafka/Subscriber/TransactionsCreatedConsumer.cs`. JSON `camelCase`, enums como número:

```json
{
  "transactionId": "0f0b7d5e-3a51-4b2d-9e1b-2b1f7f7f0001",
  "sourceAccountId": "11111111-1111-1111-1111-111111111111",
  "targetAccountId": "22222222-2222-2222-2222-222222222222",
  "transferType": 1,
  "amount": 150.5,
  "status": 1,
  "occurredAtUtc": "2026-04-20T15:00:00Z"
}
```

- `transactions.validated` (AntiFraud.Worker → TransactionService), publicado por `AntiFraudService/src/AntiFraud.Worker/MessageBus/Kafka/Publisher/KafkaEventPublisher.cs` tras guardar la evaluación y consumido por `TransactionService/src/TransactionService.Infrastructure/Messaging/Kafka/Subscriber/TransactionsValidatedConsumer.cs`:

```json
{
  "transactionId": "0f0b7d5e-3a51-4b2d-9e1b-2b1f7f7f0001",
  "status": 2,
  "rejectionReason": null
}
```

Estados: `Pending=1`, `Approved=2`, `Rejected=3`; tipos: `Internal=1`, `External=2`. Reglas por tipo: `Internal` máximo `2000` por transacción y `20000` diarios; `External` máximo `1000` por transacción y `10000` diarios; el acumulado diario es por cuenta origen + tipo.

Los consumidores son `BackgroundService` (`KafkaConsumerBackgroundService<TMessage>`) con `IServiceScopeFactory`, `Consume(TimeSpan)` y cancelación. Cada mensaje abre un scope, resuelve `ISender` y ejecuta el caso de uso. Mensajes inválidos, errores de Kafka o fallos al procesar se registran en el log y el consumidor continúa. Si ya existe evaluación para el `transactionId`, el worker omite el mensaje sin publicar de nuevo. Si la transacción no existe al recibir `transactions.validated`, el consumidor registra el error y continúa.

## Configuración

- `TransactionService/src/TransactionService.Api/appsettings.json` es el canónico local:
  - `ConnectionStrings:DefaultConnection`: `Host=localhost;Port=5435;Database=transaction_service;Username=transaction_manager;Password=transaction_manager`.
  - `Kafka:BootstrapServers`: `localhost:9092`; `Kafka:GroupId`: `transaction-service-api`; `Kafka:Topics` con `transactions.created` y `transactions.validated`.
  - `Cors:AllowedOrigins`: `http://localhost:4200` y `https://localhost:4200`.
- `AntiFraudService/src/AntiFraud.Worker/appsettings.json` es el canónico local:
  - `ConnectionStrings:DefaultConnection`: `Host=localhost;Port=5435;Database=antifraud_service;Username=transaction_manager;Password=transaction_manager`.
  - `Kafka:BootstrapServers`: `localhost:9092`; `Kafka:GroupId`: `antifraud-service-worker`; `Kafka:Topics` con ambos tópicos.
- `appsettings.Development.json` de ambos servicios queda vacío (`{}`).
- Overrides por variables de entorno, por ejemplo `ConnectionStrings__DefaultConnection`, `Kafka__BootstrapServers`, `Kafka__Topics__TransactionsCreated`.
- `TransactionService/src/TransactionService.Api/Properties/launchSettings.json`: `https://localhost:7159;http://localhost:5268` con `ASPNETCORE_ENVIRONMENT=Development` y Swagger en `/swagger`. `AntiFraudService/src/AntiFraud.Worker/Properties/launchSettings.json` ejecuta el worker con `DOTNET_ENVIRONMENT=Development` para aplicar su migración al arrancar.

## Pruebas

```bash
dotnet build TransactionService/TransactionService.sln
dotnet test TransactionService/TransactionService.sln
dotnet build AntiFraudService/AntiFraudService.sln
dotnet test AntiFraudService/AntiFraudService.sln
```

- `TransactionService.Domain.Test` (10): creación válida, cuentas vacías, monto no positivo, tipo inválido y transiciones de estado de `Transaction`.
- `TransactionService.Application.Test` (15): creación guarda y publica evento (y tolera fallo de Kafka), actualización de estado actualiza o lanza `TransactionNotFoundException`, consulta por id, listado con normalización de paginación/orden/búsqueda, resumen con conteos/montos por estado y `ValidationBehavior` (sin validadores, válido e inválido).
- `TransactionService.Api.Test` (11): `POST/GET /api/transactions`, `summary`, `health`, validaciones 400/404 vía ProblemDetails, publicación de `transactions.created` y respuestas del middleware de excepciones.
- `TransactionService.Infrastructure.Test` (10): `TransactionRepository` sobre EF InMemory (alta, consulta por id, lista vacía, filtro/orden/paginación, resumen por estado), `UnitOfWork`, `KafkaEventPublisher` (publica `transactions.created` y falla si falta el tópico) y serialización Kafka camelCase/enums numéricos.
- `AntiFraud.Worker.Test` (33): reglas antifraude por tipo/día y `FraudAssessment` (14), `ValidateTransactionCommand` handler (6, incluido el caso externo), validator (2), `ValidationBehavior` (3), `FraudAssessmentRepository` + `UnitOfWork` sobre EF InMemory (4, incluida la separación de acumulados por tipo), serialización Kafka (2) y `KafkaEventPublisher` (2).

## Asincronía

Toda la cadena endpoint → handler → repositorio → EF/Kafka es `async`/`await` con `CancellationToken` propagado; no se usa `.Result`, `.Wait()`, `GetAwaiter().GetResult()` ni `async void`. Las fechas se obtienen con `TimeProvider` inyectado (`TimeProvider.System` en producción), lo que permite pruebas deterministas.

## Arranque local

```bash
docker compose up -d
cd TransactionService/src/TransactionService.Api && dotnet run
cd AntiFraudService/src/AntiFraud.Worker && dotnet run
```

Con cada servicio en `Development`, su migración `InitialPostgres` se aplica al arrancar sobre su propia base (`transaction_service` y `antifraud_service`, creadas por `infra/postgres/init.sql`). Dockerfiles opcionales para contenedores: `TransactionService/src/TransactionService.Api/Dockerfile` (contexto `TransactionService/`) y `AntiFraudService/src/AntiFraud.Worker/Dockerfile` (contexto `AntiFraudService/`).
