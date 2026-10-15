# Changelog — SpartanGym Backend

## [2026-10-15] — T-002 Persistencia base (PostgreSQL, DbContext y Unit of Work)

### Agregado
- La API queda conectada a PostgreSQL 17 para guardar datos; todavía no expone datos nuevos.
- Unidad de trabajo (`IUnitOfWork`): los casos de uso confirman sus cambios con una sola llamada, sobre la misma conexión del pedido.
- Convención de nombres snake_case para tablas y columnas de la base de datos.
- Cada módulo puede declarar la configuración de sus entidades y la API la descubre sola, sin registro manual.
- Documentación para levantar PostgreSQL local con Docker y configurar la cadena de conexión (`docs/setup.md`).

### Cambiado
- La cadena de conexión se configura con user-secrets o con la variable de entorno `ConnectionStrings__Default`. Si falta, la API no arranca y muestra un mensaje de configuración en español.
- La contraseña de PostgreSQL de `docker compose` sale de un archivo `.env` no versionado (`POSTGRES_PASSWORD`; plantilla en `.env.example`).
- `.gitignore`: se agrega `.env`.

### Eliminado
- Contraseña de PostgreSQL escrita en texto plano en `appsettings.json` y `docker-compose.yml`.

## [2026-10-05] — T-001 Solución .NET base: capas, pipeline y convenciones HTTP

### Agregado
- Solución .NET 10 con cuatro capas de Clean Architecture: Domain, Application, Infrastructure, Presentation.
- Excepciones de dominio: `NotFoundException`, `ValidationException`, `DomainException`, `UnauthorizedException`.
- Pipeline de validación integrado con MediatR 12.5.0; un error de validación responde 400 con detalle de campos en snake_case.
- Manejo global de excepciones de dominio: 404, 400, 401, 409 y 500, con mensajes en español.
- Convenciones HTTP transversales: JSON en snake_case, enums como string snake_case, respuestas en formato `ProblemDetails`.
- `PagedResult<T>` disponible para listados paginados.
- Endpoint público `GET /api/health` para prueba del pipeline HTTP.
- OpenAPI disponible en desarrollo en `/api/openapi/v1.json`.
- CORS configurado para `http://localhost:4200` (frontend local).
- Tests unitarios e integración para validación y manejo de errores (27 tests verdes).

### Cambiado
- `.gitignore`: agregadas entradas para `TestResults/` y `*.coverage`.

### Eliminado
- Código monolítico anterior: `SpartanBackend.csproj`, Controllers del tipo Service+DTO, módulos hardcodeados, DbContext y Entities (reemplazados por T-002).
- Dependencias JWT propio, BCrypt, Google OAuth (migran a T-006 Keycloak).
- Paquetes Scalar (documentación de API).
