# Spartan Backend — Contexto para Claude

## Proyecto
API REST del sistema de gestión de gimnasio **Molon Labe**. La consume el frontend Angular del repo hermano `spartan-frontend`.

Implementado hasta ahora: solución base, persistencia base y autenticación con Keycloak. No hay módulos de negocio, entidades, repositorios ni migraciones.

## Stack
- .NET 10 (ASP.NET Core Web API), solución `SpartanGym.sln`, namespace `SpartanGym.*`.
- MediatR (CQRS) y FluentValidation.
- PostgreSQL 17, EF Core con Npgsql y nombres snake_case.
- Keycloak 26.8.4. PostgreSQL y Keycloak corren con `docker compose`.
- Versiones de NuGet centralizadas en `Directory.Packages.props`.

## Estructura y dependencias
Clean Architecture: cuatro proyectos en `src/` más `tests/SpartanGym.Tests`.

| Proyecto | Contiene | Referencia a |
|---|---|---|
| `SpartanGym.Domain` | excepciones de dominio, `IUnitOfWork` (en `Repositories/`) | nadie |
| `SpartanGym.Application` | Commands, Queries, `ValidationBehavior`, `PagedResult<T>`, `AppRoles` | Domain |
| `SpartanGym.Infrastructure` | `SpartanGymDbContext`, `UnitOfWork` | Application, Domain |
| `SpartanGym.Presentation` | controllers, autenticación, errores, JSON, `Program.cs` | Application, Infrastructure, Domain |

Cada operación va en `Application/Features/<Modulo>/Commands|Queries/<Nombre>/`. La única que existe es `Features/Auth/Queries/WhoAmI/`.

Endpoints existentes: `GET /api/health` (público) y `GET /api/auth/whoami`. El prefijo `/api` lo pone `UsePathBase`. OpenAPI se expone solo en Development, en `/api/openapi/v1.json`, sin visor.

## Cómo levantar
1. `cp .env.example .env` y completar las contraseñas (`.env` lo usa `docker compose` y no se versiona).
2. `docker compose up -d`
3. Crear los usuarios de prueba (en Git Bash, anteponer `MSYS_NO_PATHCONV=1`):
   ```bash
   docker compose exec keycloak bash /opt/keycloak/seed/seed-users.sh
   ```
4. Guardar la cadena de conexión con la contraseña en user-secrets (o en la variable `ConnectionStrings__Default`):
   ```bash
   dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=spartan_db;Username=postgres;Password=<la de .env>" --project src/SpartanGym.Presentation
   ```
5. `dotnet run --project src/SpartanGym.Presentation` (queda en `http://localhost:5000`).

Compilar y probar (los tests no necesitan PostgreSQL ni Keycloak):
```bash
dotnet build SpartanGym.sln
dotnet test SpartanGym.sln
```

Configuración: `ConnectionStrings:Default` (sin contraseña en `appsettings.json`), `Keycloak:Authority`, `Keycloak:Audience` y `Cors:AllowedOrigins`. Detalle y problemas frecuentes en [`docs/setup.md`](docs/setup.md).

## Convenciones
- `Handler -> IRepository -> Repository`, sin capa de servicios intermedia. La interfaz va en Domain y la implementación en Infrastructure.
- `IUnitOfWork.SaveChangesAsync` una sola vez, al final del Handler.
- Errores de negocio con domain exceptions, nunca `Result<T>`. FluentValidation valida el formato; las reglas de negocio van en el dominio o en el Handler.
- Controllers sin lógica: solo delegan en MediatR.
- Response DTOs sin `id`, salvo donde el ticket o pedido lo indique.
- Fechas en `DateTimeOffset` UTC; snake_case en base y JSON; enums como string en snake_case.
- Mensajes de error en español.
- Paginación con `page` y `page_size`; respuesta `PagedResult<T>` (`items`, `page`, `page_size`, `total_count`).

Los errores salen como `ProblemDetails` (`DomainExceptionHandler`): FluentValidation y `ValidationException` 400, `UnauthorizedException` 401, `NotFoundException` 404, `DomainException` 409, cualquier otra 500.

## Autenticación
- Keycloak maneja toda la autenticación; la API no guarda contraseñas, solo valida el access token (`Authorization: Bearer`).
- Realm `spartan-gym` (`keycloak/spartan-gym-realm.json`), client del front `spartan-gym-web`, audiencia `spartan-gym-api`.
- La pantalla de ingreso es el tema `molon-labe` (`keycloak/themes/molon-labe/`), con colores solo en `tokens.css`. Cómo aplicarlo y cambiarlo: `docs/setup.md`, "Tema de login".
- Los roles `client`, `employee` y `admin` salen de `realm_access.roles` y pasan a `ClaimTypes.Role`.
- Políticas `Client`, `Employee` y `Admin` (`AuthorizationPolicies`), sin jerarquía.
- Fallback policy: todo endpoint exige token, salvo health y OpenAPI.
- La API todavía no llama a la API de Keycloak. Cuando se agregue la gestión de usuarios, `AuthApiService` será el único punto de contacto.

## Contrato HTTP
`docs/contracts/<modulo>.md` es el único acuerdo con el front: lo que no está escrito ahí no existe para el front. Si un endpoint cambia, se actualiza su contrato.

## Fuera de alcance
No se implementa: XP, rankings, badges, notificaciones/broadcast ni Phalanx Integrity.

## Forma de trabajo
- Los dos integrantes del equipo trabajan en ambos repos; cada uno toma una feature completa (backend y frontend) por vez.
- Antes de empezar, `git pull` para traer los cambios del compañero.
- Ramas: `main` (no se toca) <- `develop` (integración) <- `ticket-<N>-<slug>` (una por ticket, creada desde `develop`).
- Ante una duda de alcance, preguntar antes de asumir. Las decisiones de arquitectura (capas, convenciones HTTP, dependencias) las toma el equipo.

## Documentos
- [`docs/setup.md`](docs/setup.md): arquitectura, pipeline, configuración, Keycloak, convenciones con ejemplos y dependencias.
- [`docs/contracts/`](docs/contracts/): contratos HTTP por módulo.
- [`CHANGELOG.md`](CHANGELOG.md): historial de cambios.
- Diseños de referencia: `spartan-design/` en el repo `spartan-frontend`.
