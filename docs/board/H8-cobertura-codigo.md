# H8 — Cobertura de código y cierre de brechas

**Área:** backend · frontend · docs  
**Estado:** entregada — validación manual pendiente

## Alcance

- Medir cobertura real de backend (Coverlet + ReportGenerator) y frontend (Vitest v8), con exclusiones justificadas de cableado/infraestructura y pruebas nuevas para toda la lógica de negocio descubierta.
- No cambia reglas de negocio, contrato HTTP ni UI; solo pruebas, configuración de cobertura y traducción pendiente del resumen de Swagger de `/health`.

## Criterios de aceptación

1. **Backend:** cada servicio instrumenta todos sus ensamblados de producción en todas sus suites (dominio, aplicación, infraestructura, API/worker) y cada reporte por servicio (`artifacts/TransactionService/coverage-html/index.html` y `artifacts/AntiFraudService/coverage-html/index.html`) refleja la unión real de las pruebas de ese servicio.
2. **Exclusiones de backend justificadas:** migraciones EF generadas, `Program.cs`, composición de dependencias (`DependencyInjection/`), factories de diseño de EF (`*DbContextFactory.cs`) y consumidores Kafka en segundo plano (`Subscriber/**`). Nada de lógica de negocio queda excluido.
3. **Cobertura backend:** ≥ 95 % de líneas y ≥ 80 % de ramas en los ensamblados incluidos; toda línea/rama descubierta en dominio, aplicación, API, repositorios, validadores, middleware, salud y worker queda cubierta o justificada por el dev en el reporte.
4. **Frontend:** `angular.json` excluye solo cableado/configuración (`main.ts`, `environments/**`, `app.config.ts`, `*.routes.ts`); se agregan pruebas para paginador, mapeo de errores HTTP, listado, alta, detalle y componente raíz. Objetivo ≥ 90 % de líneas/statements y ≥ 80 % de ramas.
5. Suites en verde: `dotnet test TransactionService/TransactionService.sln`, `dotnet test AntiFraudService/AntiFraudService.sln`, `npm test` y `npm run build`; scripts de cobertura ejecutados sin error.
6. Documentación actualizada: `README.md`, `frontend/README.md`, `AGENTS.md`, `docs/tecnica/01-arquitectura-y-api.md`, este tablero (lead).

## Tareas

- **backend-dev:** runsettings por servicio con `Include` de todos los ensamblados de producción y exclusiones acordadas; pruebas faltantes en Domain/Application/Api/Infrastructure/Worker; dejar búsqueda del repositorio completamente cubierta bajo EF InMemory; corregir el summary Swagger en español de `/health`.
- **frontend-dev:** `coverageExclude` de cableado en `angular.json`; specs faltantes de paginador, `http-error.util`, listado, alta, detalle y `AppComponent`.
- **lead:** tablero, README/AGENTS/docs técnicos, verificación y cierre.
- **verifier:** revisión independiente contra estos criterios, ejecución de builds, pruebas y scripts de cobertura.

## Hallazgos y pendientes

- Cobertura inicial backend 64.9 % líneas / 45.9 % ramas: inflada a la baja por instrumentación acotada a un solo ensamblado por suite (eventos de dominio, `TransactionSummary`, `ApiJsonSerializerOptions` aparecían al 0 % aunque se usan en capas superiores) y por consumidores Kafka/factories de diseño/DI sin pruebas (cableado).
- Brechas reales: búsqueda y orden del repositorio (`TransactionRepository.ApplySearch`/`ApplySort`), `UpdateTransactionStatusCommandValidator` sin pruebas, ramas de `ExceptionHandlingMiddleware` (BadHttpRequest, cancelación, respuesta iniciada, PropertyName vacío), `/health` enfermo, endpoint get-by-id exitoso, objetos de valor (`Equals`/`GetHashCode`/`ToString`), `FraudAssessment` (ToUtc/trim), fallo al publicar evento en handler antifraude.
- Frontend inicial 76.8 % líneas: faltan pruebas de `EnglishPaginatorIntl`, `transaction-detail.component.ts` (55 %), `http-error.util.ts` (83 %), ramas de listado/alta y `AppComponent`.

### Resultado final (tras verificación)

- Backend: 163 pruebas (TransactionService 103 = 35 + 24 + 23 + 21; AntiFraud.Worker 60). Cobertura fusionada **99,5 % líneas (1227/1233), 100 % ramas (146/146)**. Sin cubrir solo `AccountId.cs:9` (constructor privado EF, ambos servicios) y `AntiFraudRuleService.cs:7-10` (`const` inlinadas), justificados.
- Frontend: 102 pruebas (antes 47). Cobertura **99,79 % líneas/statements (478/479), 98,49 % ramas (261/265), 100 % funciones**; sin cubrir solo una rama defensiva inalcanzable en `http-error.util.ts:51`.
- Builds y suites en verde; scripts de cobertura ejecutados; reportes por área en `artifacts/TransactionService/coverage-html/index.html`, `artifacts/AntiFraudService/coverage-html/index.html` y `frontend/coverage/transaction-manager-frontend/index.html`.
- `verifier`: código, pruebas, builds y cobertura conformes; hallazgos de documentación desactualizada (`docs/tecnica/01-arquitectura-y-api.md` y bitácora) corregidos por el lead.
- Validación manual pendiente: abrir ambos reportes HTML y probar búsqueda con `%`, `_` y mayúsculas en `/api/transactions` contra PostgreSQL real.
