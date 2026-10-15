# Módulo Setup — Solución .NET base (T-001)

## Descripción

Ticket T-001 completa la infraestructura base de la solución `spartan-backend`: cuatro capas de Clean Architecture, pipeline transversal de validación y manejo de errores, convenciones HTTP unificadas y OpenAPI en desarrollo.

No contiene lógica de negocio; es la plataforma que todos los tickets posteriores (T-002, T-006, módulos) heredan y usan.

---

## Arquitectura

### Capas

```
Domain
  ↑
Application
  ↑
Infrastructure → (solo para registrar servicios)
Presentation ← (composition root)
```

**Domain (`SpartanGym.Domain`)**
- Excepciones de dominio: `NotFoundException`, `ValidationException`, `DomainException`, `UnauthorizedException`.
- Sin dependencias externas (ni EF, ni ASP.NET, ni MediatR, ni FluentValidation).

**Application (`SpartanGym.Application`)**
- MediatR 12.5.0: CommandQuery Separation Pattern.
- Pipeline de validación: `ValidationBehavior<TRequest, TResponse>` intercepta todo request y valida antes del Handler.
- FluentValidation para especificar reglas de cada Command y Query.
- `PagedResult<T>`: DTO para respuestas paginadas.
- Sin dependencia a Infrastructure.

**Infrastructure (`SpartanGym.Infrastructure`)**
- Servicios de persistencia, caché, APIs externas, etc.
- Registrados en `DependencyInjection.AddInfrastructure(...)`.
- Desde T-002 registra `SpartanGymDbContext` (Npgsql, nombres snake_case) e `IUnitOfWork` (scoped). `AddInfrastructure` falla al arrancar si falta `ConnectionStrings:Default`. Todavía sin `DbSet` ni repositorios: los agregan los módulos.

**Presentation (`SpartanGym.Presentation`)**
- ASP.NET Core Web API.
- Controllers y Minimal APIs.
- Middleware global: `DomainExceptionHandler`, `ProblemDetailsDefaults`.
- Convenciones JSON y serialización.
- OpenAPI setup.
- `Program.cs` es el composition root; registra todas las capas y configura el pipeline HTTP.

### Pipeline HTTP

En `Program.cs`, este orden (crítico):

1. **`UsePathBase("/api")`** — prefijo global; todas las rutas se sirven bajo `/api`.
2. **`UseExceptionHandler()`** — captura excepciones y las delega a `DomainExceptionHandler`.
3. **`UseStatusCodePages()`** — envuelve códigos HTTP 401, 403, 404, 500 en `ProblemDetails` customizados.
4. **`UseCors("Angular")`** — habilita CORS desde `http://localhost:4200`.
5. **`UseAuthentication()`** — (vacío hasta T-006, solo ordena el pipeline).
6. **`UseAuthorization()`** — (vacío hasta T-006, solo ordena el pipeline).
7. **`MapControllers()`** — enruta a Controllers.
8. **`MapOpenApi()`** — en Development: expone OpenAPI en `/api/openapi/v1.json`.

### Excepciones y errores

```
Validación de FluentValidation
  → ValidationBehavior (Application)
    → Handler procesa lógica
      → puede lanzar DomainException
Excepciones capturadas
  → DomainExceptionHandler (Presentation)
    → HTTP Status 400, 401, 403, 404, 409 o 500
    → ProblemDetails JSON en snake_case
```

**Mapeo:**
| Excepción | Status HTTP |
|---|---|
| `FluentValidation.ValidationException` | 400 con `errors` |
| `SpartanGym.Domain.ValidationException` | 400 sin `errors` |
| `SpartanGym.Domain.UnauthorizedException` | 401 |
| `SpartanGym.Domain.NotFoundException` | 404 |
| `SpartanGym.Domain.DomainException` | 409 |
| Otra excepción inesperada | 500 |

---

## Estructura de carpetas

```
spartan-backend/
├── .env.example                ← plantilla de .env (T-002); el .env real NO se versiona
├── .gitignore                   ← actualizado: +TestResults/, *.coverage (T-001); +.env (T-002)
├── CLAUDE.md                    ← desactualizado (describe monolito viejo)
├── Directory.Build.props        ← centralización de propiedades (TFM, nullable)
├── Directory.Packages.props     ← versiones de todos los NuGet
├── SpartanGym.sln              ← solución con 5 proyectos
├── docker-compose.yml          ← PostgreSQL 17; contraseña desde .env (T-002)
├── docs/
│   ├── setup.md                ← este archivo
│   └── contracts/
│       └── setup.md            ← contrato HTTP definitivo
├── src/
│   ├── SpartanGym.Domain/
│   │   ├── SpartanGym.Domain.csproj
│   │   ├── Exceptions/
│   │   │   ├── DomainException.cs
│   │   │   ├── NotFoundException.cs
│   │   │   ├── UnauthorizedException.cs
│   │   │   └── ValidationException.cs
│   │   └── Repositories/
│   │       └── IUnitOfWork.cs  ← T-002
│   ├── SpartanGym.Application/
│   │   ├── SpartanGym.Application.csproj
│   │   ├── DependencyInjection.cs
│   │   └── Common/
│   │       ├── Behaviors/
│   │       │   └── ValidationBehavior.cs
│   │       └── PagedResult.cs
│   ├── SpartanGym.Infrastructure/
│   │   ├── SpartanGym.Infrastructure.csproj
│   │   ├── DependencyInjection.cs
│   │   └── Persistence/        ← T-002
│   │       ├── SpartanGymDbContext.cs
│   │       ├── SpartanGymDbContextOptions.cs
│   │       └── UnitOfWork.cs
│   └── SpartanGym.Presentation/
│       ├── SpartanGym.Presentation.csproj
│       ├── Program.cs
│       ├── DependencyInjection.cs
│       ├── Properties/launchSettings.json
│       ├── appsettings.json
│       ├── Controllers/
│       │   └── HealthController.cs
│       ├── Middleware/
│       │   ├── DomainExceptionHandler.cs
│       │   └── ProblemDetailsDefaults.cs
│       └── Serialization/
│           └── JsonConventions.cs
└── tests/
    └── SpartanGym.Tests/
        ├── SpartanGym.Tests.csproj
        ├── Application/
        │   └── ValidationBehaviorTests.cs
        ├── Presentation/
        │   ├── DomainExceptionHandlerTests.cs
        │   └── PipelineTests.cs
        ├── Architecture/
        │   └── LayerDependencyTests.cs
        ├── Persistence/            ← T-002 (no requieren BD)
        │   ├── ConnectionStringTests.cs
        │   ├── PersistenceModelTests.cs
        │   └── UnitOfWorkTests.cs
        └── Support/
            ├── SpartanWebApplicationFactory.cs
            ├── ProbeController.cs
            ├── ProbeCommand.cs
            ├── PersistenceProbe.cs     ← T-002
            └── TestAuthHandler.cs
```

---

## Cómo compilar y ejecutar

### Prerequisites

- .NET 10 SDK instalado.
- PostgreSQL 17 via Docker (Docker Desktop o motor equivalente) o instalado localmente.
- Archivo `.env` en la raíz de `spartan-backend/` con `POSTGRES_PASSWORD` (ver [Base de datos](#base-de-datos-postgresql)).
- git.

### Compilar

```bash
cd spartan-backend
dotnet build SpartanGym.sln
```

Sin warnings ni errores.

### Tests

```bash
dotnet test SpartanGym.sln
```

Deberían pasar 42 tests (27 de T-001 + 15 de T-002, unitarios e integración). Ninguno requiere PostgreSQL levantado.

### Ejecutar la aplicación

```bash
# Opción 1: desde Visual Studio / VS Code
dotnet run --project src/SpartanGym.Presentation

# Opción 2: con el perfil de launch explícito
dotnet run --project src/SpartanGym.Presentation --launch-profile http
```

La API arranca en `http://localhost:5000` (puerto por defecto en launchSettings).

### Verificar que funciona

```bash
# Health check
curl -s http://localhost:5000/api/health | jq .
# Respuesta: { "status": "healthy" }

# OpenAPI (solo Development)
curl -s http://localhost:5000/api/openapi/v1.json | jq . | head -20
```

---

## Base de datos (PostgreSQL)

Desde T-002 la API se conecta a PostgreSQL 17. El repo no contiene contraseñas: la contraseña del contenedor sale de `.env` (lo lee `docker-compose.yml`) y la cadena de conexión de la API sale de user-secrets o de una variable de entorno.

### 1. Levantar PostgreSQL con Docker

1. Crear el `.env` a partir de la plantilla (el `.env` está en `.gitignore`, no se commitea):
   ```bash
   cp .env.example .env
   ```
   Editar `POSTGRES_PASSWORD` y poner una contraseña propia. No reutilizar `spartan123`.
2. Levantar el contenedor:
   ```bash
   docker compose up -d
   ```
   Contenedor `spartan-db`, imagen `postgres:17`, base `spartan_db`, usuario `postgres`, puerto `5432`.
3. Si falta `POSTGRES_PASSWORD`, `docker compose` se detiene con el mensaje "Definí POSTGRES_PASSWORD en .env". Es lo esperado.

### 2. Cadena de conexión de la API

`appsettings.json` define `ConnectionStrings:Default` **sin contraseña**. La contraseña se agrega en tiempo de ejecución, con una de estas opciones:

- **User-secrets (recomendado en local).** El proyecto `SpartanGym.Presentation` tiene `UserSecretsId` configurado.
  ```bash
  dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=spartan_db;Username=postgres;Password=<la misma de .env>" --project src/SpartanGym.Presentation
  ```
- **Variable de entorno** (en .NET, `__` reemplaza a `:`):
  ```bash
  # bash
  export ConnectionStrings__Default="Host=localhost;Port=5432;Database=spartan_db;Username=postgres;Password=<la misma de .env>"
  ```
  ```powershell
  # PowerShell
  $env:ConnectionStrings__Default = "Host=localhost;Port=5432;Database=spartan_db;Username=postgres;Password=<la misma de .env>"
  ```

Si la cadena no está configurada, la app no arranca y muestra: "Falta la cadena de conexión 'ConnectionStrings:Default'...". Es un error de configuración de arranque, no una respuesta HTTP.

No hay migraciones todavía: la app no crea ni modifica tablas al arrancar (no hay `Migrate()` ni `EnsureCreated()`). La base queda vacía hasta que llegue la primera entidad.

### 3. Advertencias sobre el volumen `spartan_data`

- **`POSTGRES_PASSWORD` solo se aplica al inicializar el volumen.** Si `spartan_data` ya existía desde T-001, el contenedor conserva la contraseña vieja (`spartan123`) aunque `.env` tenga otra. En ese caso, o se usa en `.env` la contraseña con la que se creó el volumen, o se recrea el volumen (ver siguiente punto).
- **`docker compose down -v` borra el volumen `spartan_data` y todos sus datos.** `docker compose down` (sin `-v`) conserva los datos. No usar `-v` salvo que la pérdida de datos sea intencional.
- **La contraseña `spartan123` sigue en el historial de git** (commit `58829d8`, donde estaba en `docker-compose.yml` y `appsettings.json`). Si se usó en algún entorno compartido, rotarla.

### 4. Verificar

```bash
dotnet run --project src/SpartanGym.Presentation
curl -s http://localhost:5000/api/health
```

Debe responder 200. Con la base caída la app arranca igual (EF abre la conexión de forma perezosa) y `/api/health` sigue respondiendo 200: el health check no consulta la BD.

> **Estado de verificación (T-002):** el arranque contra un PostgreSQL local real no se verificó todavía (Docker Desktop estaba apagado en la QA). Los tests de persistencia no requieren BD. Queda como verificación manual pendiente.

---

## Convenciones y pautas

### Nombres

- **Proyectos/namespaces:** `SpartanGym.*` (no `SpartanBackend`).
- **JSON (snake_case):** propiedades y enums. Ejemplo:
  ```csharp
  public record CreateUserRequest(string UserName, string Email);
  // JSON: { "user_name": "...", "email": "..." }
  
  public enum UserStatus { Active, Inactive }
  // JSON: "active", "inactive"
  ```

### Validators y Handlers

- **Ubicación:** `Application/Features/{ModuleName}/{CommandOrQueryName}Validator.cs` y `.Handler.cs`.
- **FluentValidation:** Cada Command y Query tiene su propio `Validator<TRequest>` en `Application`.
- **MediatR:** Cada operación tiene su `IRequestHandler<TRequest, TResponse>` que la implementa.
- **Ejemplo:**
  ```csharp
  namespace SpartanGym.Application.Features.Users;
  
  public record CreateUserCommand(string UserName, string Email) : IRequest<UserResponse>;
  
  public class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
  {
      public CreateUserCommandValidator()
      {
          RuleFor(x => x.UserName).NotEmpty();
          RuleFor(x => x.Email).EmailAddress();
      }
  }
  
  public class CreateUserCommandHandler : IRequestHandler<CreateUserCommand, UserResponse>
  {
      private readonly IUnitOfWork _unitOfWork;
      
      public CreateUserCommandHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;
      
      public async Task<UserResponse> Handle(CreateUserCommand request, CancellationToken ct)
      {
          // Lógica: crear usuario, guardar, retornar DTO sin Id
      }
  }
  ```

### DTOs de Response

- **Sin `Id`:** respuestas que retorna el backend **nunca incluyen el Id** (según el workspace). Excepto en listados paginados, donde va en `items`.
  ```csharp
  public record UserResponse(string UserName, string Email);
  // NOT: public record UserResponse(Guid Id, string UserName, ...);
  ```
- **Solicitudes (request body):** pueden tener identificadores si es necesario pasarlos en el body.

### Excepciones de dominio

- **Ubicación:** `Domain/Exceptions/`.
- **Uso:** lanzan en handlers, validadores de dominio o servicios.
- **Ejemplo:**
  ```csharp
  throw new DomainException("El usuario ya tiene una membresía activa.");
  // → 409
  
  throw new NotFoundException("Usuario no encontrado.");
  // → 404
  ```

### Enums de estado

- **Ubicación:** `Domain/Enums/`.
- **Serialización:** string snake_case en JSON.
- **Ubicación en response:** deben estar en el Domain (nunca hardcodeados en el Controller).

### Paginación

- **Request:** parámetros `page` (≥1) y `page_size` (1–100) en la URL.
- **Response:** `PagedResult<T>` con `items`, `page`, `page_size`, `total_count`.
- **Validators:** cada Query de listado valida estos parámetros:
  ```csharp
  RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
  RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
  ```

### Controllers

- **Plantilla mínima:**
  ```csharp
  [ApiController]
  [Route("resource")]
  public class ResourceController(IMediator _mediator) : ControllerBase
  {
      [HttpGet("{id:guid}")]
      public async Task<ActionResult<ResourceResponse>> Get(Guid id, CancellationToken ct)
      {
          var result = await _mediator.Send(new GetResourceQuery(id), ct);
          return Ok(result);
      }
  }
  ```
- **Sin lógica:** solo delegan a MediatR. Los Handlers en Application hacen todo.

---

## Dependencias y versiones

| Paquete | Versión | Licencia | Uso |
|---|---|---|---|
| `MediatR` | 12.5.0 | Apache-2.0 | CommandQuery Separation, Behaviors |
| `FluentValidation` | 12.1.0 | Apache-2.0 | Validación declarativa |
| `Microsoft.AspNetCore.OpenApi` | 10.0.0 | MIT | OpenAPI / Swagger |
| `Microsoft.NET.Test.Sdk` | 17.14.1 | MIT | Tests |
| `xunit` | 2.9.3 | Apache-2.0 | Test runner |
| `xunit.runner.visualstudio` | 3.1.4 | Apache-2.0 | Test explorer |
| `Microsoft.AspNetCore.Mvc.Testing` | 10.0.0 | MIT | Integration tests |
| `Microsoft.EntityFrameworkCore` | 10.0.1 | MIT | ORM (T-002) |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | 10.0.0 | PostgreSQL License | Proveedor PostgreSQL para EF Core (T-002) |
| `EFCore.NamingConventions` | 10.0.0 | MIT | Nombres snake_case en tablas y columnas (T-002) |
| `Microsoft.Extensions.DependencyInjection.Abstractions` | 10.0.1 | MIT | Registro de servicios (T-002) |
| `Microsoft.Extensions.Configuration.Abstractions` | 10.0.1 | MIT | Lectura de `ConnectionStrings` (T-002) |

Central Package Management (`Directory.Packages.props`) centraliza todas las versiones; no hay deduplificación de `packages.lock.json`.

**Desviación de versiones (T-002).** El plan preveía EF Core y las abstracciones `Microsoft.Extensions.*` en `10.0.0`. Con `10.0.0` el restore falla con NU1605: `Npgsql.EntityFrameworkCore.PostgreSQL` y `EFCore.NamingConventions` exigen EF Core `>= 10.0.1`. Por eso se subieron a `10.0.1` `Microsoft.EntityFrameworkCore`, `Microsoft.Extensions.DependencyInjection.Abstractions` y `Microsoft.Extensions.Configuration.Abstractions`. Son el mismo major (10); `Npgsql` y `NamingConventions` quedan en `10.0.0`. `dotnet list package --vulnerable --include-transitive` no reporta vulnerabilidades.

---

## Qué viene después

- **T-002 (implementado):** Persistencia base (`SpartanGymDbContext`, EF Core, Npgsql, `IUnitOfWork`). Repositorios genéricos y entidades quedan para los módulos.
- **T-006:** Keycloak (JWT Bearer, autenticación real, políticas de roles).
- **Módulos de negocio:** Identidad, Membresías, Horarios, Entrenamiento, Asistencia, Dashboards (cada uno con Commands/Queries, Validators, Handlers, Controllers).

---

## Notas sobre el código anterior

El CLAUDE.md del repositorio (`spartan-backend/CLAUDE.md`) describe el monolito anterior de un solo proyecto. Está **desactualizado** desde T-001:

| Sección | Antes (monolito) | Ahora (T-001) | Cambio |
|---|---|---|---|
| Proyectos | `SpartanBackend.csproj` (uno) | 4 capas + tests | Reescrito |
| Namespace | `SpartanBackend` | `SpartanGym.*` | Renombrado |
| Autenticación | JWT propio + BCrypt | (vacío hasta T-006) | Eliminado |
| ORM | EF + Npgsql + AppDbContext | (vacío hasta T-002) | Replanificado |
| Documentación | Scalar | OpenAPI (`/openapi/v1.json`) | Migrado |
| Manejo de errores | No hay centralizado | `DomainExceptionHandler` | Nuevo |

El CLAUDE.md original quedaría desfasado y debe ser reescrito por el equipo o la herramienta de documentación según las convenciones nuevas. **No se reescribió en T-001** porque lo aclaraba la spec: `documenter` lo evalúa al documentar.

**Sigue desactualizado tras T-002.** Sus secciones de base de datos (`AppDbContext`, `Infrastructure/Entities/`, migraciones con `dotnet ef`, `appsettings.json` con la contraseña y "Connection string ya configurada") ya no reflejan el repo. Pendiente de reescritura por el equipo.
