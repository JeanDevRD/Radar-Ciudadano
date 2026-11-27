# Radar Ciudadano — Public Web API (`/api/v1`)

API pública sin autenticación (solo lectura de catálogo y recepción/seguimiento ciudadano), construida con **CQRS** en la capa de presentación de la API y reutilizando los servicios de `RadarCiudadano.Core.Application`.

## Arquitectura y decisiones clave

- **CQRS en la Web API:** Las operaciones se modelan como `Commands` y `Queries` despachados por `IDispatcher` (`Application/Abstractions/CQRS.cs`):
  - `GetActiveInstitutionsQuery` → `GetActiveInstitutionsHandler`
  - `CreateReportCommand` → `CreateReportHandler`
  - `GetReportByCodeQuery` → `GetReportByCodeHandler`
- **Sin duplicación de jobs en segundo plano:** `AiRetryJob` y `SourceIngestionJob` se registran mediante `AddBackgroundJobs()` únicamente en `RadarCiudadano.WebApp` (MVC), evitando que la Web API ejecute los mismos jobs en paralelo.
- **Solo JSON (sin adjuntos):** `POST /api/v1/reports` recibe JSON para evitar conflictos de almacenamiento efímero entre servicios separados en Render.
- **Errores RFC 7807:** Todas las respuestas de error (`400`, `404`, `409`, `429`, `500`) devuelven `application/problem+json`.
- **Rate Limiting por IP:**
  - `GET /api/v1/reports/{code}`: `10 req/min` (el más estricto para evitar enumeración de códigos).
  - `POST /api/v1/reports`: `15 req/min`.
  - `GET /api/v1/institutions`: `60 req/min`.
- **CORS configurable:** Por defecto `Cors:AllowedOrigins` está vacío (ningún origen externo permitido).

## Endpoints

| Método | Ruta | Descripción | Respuestas |
| :--- | :--- | :--- | :--- |
| `GET` | `/health` | Comprobación de estado del servicio | `200` |
| `GET` | `/api/v1/institutions` | Lista instituciones activas | `200`, `429` |
| `POST` | `/api/v1/reports` | Crea un reporte ciudadano (JSON) | `201`, `400`, `404`, `409`, `429`, `500` |
| `GET` | `/api/v1/reports/{code}` | Consulta estado, fechas y respuestas públicas | `200`, `404`, `429` |

## Ejecución local

1. Configura la cadena de conexión, `MailSettings` y `AiSettings` en `appsettings.json` o `User Secrets` / variables de entorno:
   - `ConnectionStrings__DefaultConnection`
   - `AiSettings__ApiKey`
   - `AiSettings__FallbackApiKeys__0` (opcional, claves de respaldo)
   - `Cors__AllowedOrigins__0` (opcional, orígenes permitidos)
2. Ejecuta el proyecto:
   ```bash
   dotnet run --project Radar_Ciudadano/Radar_Ciudadano.WebApi.csproj
   ```
3. En entorno `Development`, el documento OpenAPI queda disponible en `/openapi/v1.json`.
4. Importa `RadarCiudadano.WebApi.postman_collection.json` en Postman para probar todos los endpoints.
