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
- Controllers.
- Middleware global: `DomainExceptionHandler`, `ProblemDetailsDefaults`.
- Convenciones JSON y serialización.
- OpenAPI setup.
- `Program.cs` es el composition root; registra todas las capas y configura el pipeline HTTP.

### Pipeline HTTP

En `Program.cs`, este orden (crítico):

1. **`UsePathBase("/api")`** — prefijo global; todas las rutas se sirven bajo `/api`.
2. **`UseExceptionHandler()`** — captura excepciones y las delega a `DomainExceptionHandler`.
3. **`UseStatusCodePages()`** — envuelve códigos HTTP 401, 403, 404, 500 en `ProblemDetails` customizados.
4. **`UseCors("Angular")`** — habilita CORS para los orígenes de `Cors:AllowedOrigins` (en desarrollo, `http://localhost:4200`).
5. **`UseAuthentication()`** — valida el access token JWT de Keycloak (firma, emisor, audiencia y vigencia) y carga los claims. Ver [Autenticación y autorización](#autenticación-y-autorización-keycloak).
6. **`UseAuthorization()`** — aplica la fallback policy y las políticas `Client`, `Employee` y `Admin`.
7. **`MapControllers()`** — enruta a Controllers.
8. **`MapOpenApi()`** — en Development: expone OpenAPI en `/api/openapi/v1.json`, con `AllowAnonymous()`.

**Consecuencia de la fallback policy:** sin token, un verbo o un `Content-Type` incorrecto en una ruta existente responde 401 y no 405/415. Con token válido, responde 405/415 como antes. Una ruta que no existe sigue dando 404.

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
├── CLAUDE.md                    ← contexto para Claude
├── Directory.Build.props        ← centralización de propiedades (TFM, nullable)
├── Directory.Packages.props     ← versiones de todos los NuGet
├── SpartanGym.sln              ← solución con 5 proyectos
├── docker-compose.yml          ← PostgreSQL 17 y Keycloak 26.8.4; contraseñas desde .env (T-002, T-006)
├── keycloak/                   ← T-006
│   ├── spartan-gym-realm.json  ← realm versionado (se importa al arrancar)
│   ├── seed-users.sh           ← crea un usuario de prueba por rol
│   ├── themes/molon-labe/      ← tema de login (T-009)
│   └── .gitattributes          ← fuerza LF en el script y el tema; marca binarios
├── docs/
│   ├── setup.md                ← este archivo
│   └── contracts/
│       ├── auth.md             ← contrato HTTP de GET /auth/whoami (T-006)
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
│   │   ├── Common/
│   │   │   ├── Behaviors/
│   │   │   │   └── ValidationBehavior.cs
│   │   │   ├── Security/       ← T-006
│   │   │   │   └── AppRoles.cs
│   │   │   └── PagedResult.cs
│   │   └── Features/
│   │       └── Auth/
│   │           └── Queries/
│   │               └── WhoAmI/ ← T-006
│   │                   └── WhoAmIQuery.cs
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
│       ├── Authentication/      ← T-006
│       │   ├── AuthorizationPolicies.cs
│       │   ├── KeycloakAuthenticationExtensions.cs
│       │   └── KeycloakRoleClaimsMapper.cs
│       ├── Documentation/       ← T-006
│       │   └── BearerSecuritySchemeTransformer.cs
│       ├── Controllers/
│       │   ├── AuthController.cs    ← T-006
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
- Keycloak 26.8.4 via Docker (mismo `docker compose`; ver [Keycloak](#keycloak-desarrollo-local)).
- Archivo `.env` en la raíz de `spartan-backend/` con `POSTGRES_PASSWORD` y `KEYCLOAK_ADMIN_PASSWORD` (ver [Base de datos](#base-de-datos-postgresql) y [Keycloak](#keycloak-desarrollo-local)).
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

Sin PostgreSQL deberían pasar 315 tests y quedar 25 omitidos (los de PostgreSQL). Ninguno requiere Keycloak levantado: los tests de JWT firman tokens localmente.

Con PostgreSQL y `SPARTAN_TEST_DB_REQUIRED=1` (ver abajo), deberían pasar 340 tests y no quedar ninguno omitido.

### Tests con PostgreSQL

Los tests de `Postgres/` (persistencia, concurrencia y listado de `users`, con búsqueda sin acentos y orden) corren contra un PostgreSQL real. Se habilitan con variables de entorno:

- `SPARTAN_TEST_DB`: cadena de conexión al **servidor**, sin `Database`. El test crea una base `spartan_test_<guid>`, aplica las migraciones y la borra al terminar con `DROP DATABASE … WITH (FORCE)`. Nunca usa ni borra `spartan_db`. El usuario necesita permiso para crear bases.
- `SPARTAN_TEST_DB_REQUIRED=1`: los tests no se omiten. Si falta `SPARTAN_TEST_DB`, fallan.

Sin `SPARTAN_TEST_DB`, esos tests aparecen como omitidos y `dotnet test` no exige Docker.

```powershell
# PowerShell, desde spartan-backend (la contraseña sale de .env y no se imprime)
$pw = (Get-Content .env | Where-Object { $_ -match '^POSTGRES_PASSWORD=' }) -replace '^POSTGRES_PASSWORD=', ''
$env:SPARTAN_TEST_DB = "Host=localhost;Port=5432;Username=postgres;Password=$pw"
$env:SPARTAN_TEST_DB_REQUIRED = "1"
dotnet test SpartanGym.sln
```

Debe terminar con 0 omitidos y 0 fallidos. Después, no deben quedar bases `spartan_test_*`: `docker exec spartan-db psql -U postgres -tAc "SELECT datname FROM pg_database WHERE datname LIKE 'spartan_test_%'"` no devuelve filas.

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

### Nivel de log de requests (T-013)

`appsettings.json` fija `Microsoft.AspNetCore.Hosting.Diagnostics` en `Warning`. Esa categoría es el log de requests de ASP.NET. En `Information` escribe la URL completa, con la query string. En `/users` la query trae `search`, que puede ser un correo u otro dato personal, y no debe quedar en los logs. Con `Warning`, las peticiones normales no se registran. Los errores del framework siguen saliendo. No bajar el nivel sin revisar esto.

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

La app no crea ni modifica tablas al arrancar (no hay `Migrate()` ni `EnsureCreated()`). Las tablas se crean con la migración, aplicada a mano (ver [Migraciones](#5-migración-inicial-initialcreate)).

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

> **Desde T-006:** `docker compose` exige también `KEYCLOAK_ADMIN_PASSWORD` en `.env`, incluso para levantar solo `db`. Ver [Keycloak](#keycloak-desarrollo-local).

### 5. Migración inicial (`InitialCreate`)

Desde T-012 hay una migración, `20270102154436_InitialCreate`, en `src/SpartanGym.Infrastructure/Persistence/Migrations/`. Crea la tabla `users` con sus cuatro índices únicos (`ux_users_keycloak_id`, `ux_users_member_number`, `ux_users_email` y `ux_users_dni`). `member_number` es una columna identity.

La app **no** aplica la migración al arrancar. Hay que aplicarla a mano, una vez por base. Con la cadena de conexión ya configurada en user-secrets o en `ConnectionStrings__Default`:

```bash
dotnet tool restore
dotnet ef database update --project src/SpartanGym.Infrastructure --startup-project src/SpartanGym.Presentation
```

Desde T-013 hay una segunda migración, `20270102160302_AddUserListing`, en la misma carpeta. Hace dos cosas:

- Habilita la extensión `unaccent` de PostgreSQL (`CREATE EXTENSION IF NOT EXISTS unaccent`). Sirve para buscar y ordenar sin acentos. **El usuario de la base necesita permiso `CREATE` sobre esa base** para instalarla. Si no lo tiene, la migración falla.
- Crea el índice `ix_users_status_role` sobre `(status, role)`. No cambia columnas.

El mismo comando aplica ambas migraciones si la base todavía no tiene `InitialCreate`:

```bash
dotnet ef database update --project src/SpartanGym.Infrastructure --startup-project src/SpartanGym.Presentation
```

Para revisar el SQL antes, sin tocar la base:

```bash
dotnet ef migrations script --project src/SpartanGym.Infrastructure --startup-project src/SpartanGym.Presentation
```

Para verificar que el modelo y la migración coinciden, sin cambios pendientes:

```bash
dotnet ef migrations has-pending-model-changes --project src/SpartanGym.Infrastructure --startup-project src/SpartanGym.Presentation
```

`dotnet tool restore` instala `dotnet-ef` 10.0.9 desde `.config/dotnet-tools.json` (herramienta local, sin instalarla global).

### 6. Usuarios sincronizados y Keycloak recreado

Los usuarios de `users` se identifican por `sub` de Keycloak, y el correo es único. Si se recrea el contenedor de Keycloak, el seed crea usuarios con `sub` nuevos y **los mismos correos**. Entonces `POST /api/users/me/sync` responde **409** ("Ese correo ya está registrado en otra cuenta. Pedile ayuda al administrador.") para cada usuario que ya estaba guardado. Es el comportamiento esperado: la API no une cuentas por correo.

Para seguir en desarrollo, hay que vaciar la tabla. **Borra todos los usuarios de la base de desarrollo, con su número de socio y sus datos de contacto.** Lo decide una persona; no lo hace ningún script:

```bash
docker exec spartan-db psql -U postgres -d spartan_db -c "TRUNCATE users RESTART IDENTITY;"
```

Después, cada usuario vuelve a iniciar sesión y se sincroniza de nuevo. `RESTART IDENTITY` hace que los números de socio vuelvan a empezar en 1.

---

## Autenticación y autorización (Keycloak)

Desde T-006 la API valida access tokens JWT emitidos por Keycloak. No hay login en el backend: el front obtiene el token de Keycloak y lo envía en `Authorization: Bearer`. El backend no llama a Keycloak por request: valida la firma con las claves de los metadatos de la autoridad (cacheadas).

### Pipeline y políticas

- **Validación** (`AddKeycloakAuthentication`, esquema `Bearer`): valida firma, emisor (igual a `Keycloak:Authority`), audiencia (`Keycloak:Audience`) y vigencia. Tolerancia de reloj de 30 s. `MapInboundClaims` desactivado.
- **Roles:** el mapper (`KeycloakRoleClaimsMapper`) toma `realm_access.roles` del access token y lo convierte en `ClaimTypes.Role`. No filtra: eso lo hace `whoami`. Sin jerarquía de roles.
- **Políticas** (`AddAppAuthorization`): `Client`, `Employee` y `Admin`, cada una exige el rol correspondiente (`client`, `employee`, `admin`; sensibles a mayúsculas).
- **Fallback policy:** todo endpoint exige un usuario autenticado. Excepciones: `GET /api/health` (`[AllowAnonymous]`) y OpenAPI en Development. Una ruta inexistente sigue dando 404, no 401.
- **Respuestas:** 401 y 403 salen en `application/problem+json` con los mensajes en español de `ProblemDetailsDefaults`. En 401 no se expone el motivo del rechazo fuera de Development.
- **Verbos y Content-Type:** sin token, un verbo o `Content-Type` incorrecto en una ruta existente responde 401 (no 405/415). Con token válido, responde 405/415.

### Configuración

| Clave | Valor de desarrollo | Variable de entorno (producción) | Notas |
|---|---|---|---|
| `Keycloak:Authority` | `http://localhost:8080/realms/spartan-gym` | `Keycloak__Authority` | Obligatoria. URI absoluta. Fuera de Development debe ser `https` o la app no arranca. Debe coincidir exactamente con el `iss` del token. |
| `Keycloak:Audience` | `spartan-gym-api` | `Keycloak__Audience` | Obligatoria. El token debe incluirla en `aud`. |
| `Cors:AllowedOrigins` | `["http://localhost:4200"]` | `Cors__AllowedOrigins__0` (y `__1`, ...) | Lista de orígenes. Se descartan vacíos y la `/` final. |

Si falta `Keycloak:Authority` o `Keycloak:Audience`, o la autoridad no es una URI absoluta o no es `https` fuera de Development, la app no arranca y el mensaje nombra la clave y la variable de entorno.

`appsettings.json` trae los valores de desarrollo. Fuera de Development, la autoridad `http://localhost...` no pasa la validación de HTTPS y la app no arranca: hay que definir `Keycloak__Authority` (https) en el entorno. `localhost:4200` queda permitido por CORS hasta que se sobrescriba `Cors__AllowedOrigins__0`.

### Paquetes de autenticación

| Paquete | Versión | Motivo |
|---|---|---|
| `Microsoft.AspNetCore.Authentication.JwtBearer` | 10.0.16 | Validación del Bearer. Sube de 10.0.12 por los parches de ASP.NET (NU1903). |
| `Microsoft.IdentityModel.Protocols.OpenIdConnect` | 8.26.0 | Referencia directa para fijar `Microsoft.IdentityModel.*` a 8.26.0 (y con él `Microsoft.Bcl.Cryptography` 10.0.16). Corrige GHSA-jhxf-6qff-p2jg (NU1903). JwtBearer 10.0.16 todavía pide 8.19.2. Se puede quitar cuando JwtBearer traiga una versión corregida. |

---

## Keycloak (desarrollo local)

Keycloak 26.8.4 corre en `docker-compose.yml` junto a PostgreSQL. El realm se importa al arrancar desde `keycloak/spartan-gym-realm.json`; los usuarios de prueba se crean con `keycloak/seed-users.sh`.

### Qué contiene el realm

- Realm `spartan-gym`.
- Roles de realm `client`, `employee` y `admin`.
- Client `spartan-gym-web` (público, sin secret): OpenID Connect, Standard flow, PKCE `S256`, redirect y web origins `http://localhost:4200`. Direct access grants desactivado.
- Mapper de audiencia en el access token: agrega `spartan-gym-api` a `aud`.
- Nombre visible "Molon Labe" y tema de login `molon-labe` (ver [Tema de login](#tema-de-login)).
- Internacionalización activa con `es` como único idioma y por defecto.
- "Permanecer en la guardia" (`rememberMe`): con la casilla marcada, la sesión dura como máximo 30 días (`ssoSessionMaxLifespanRememberMe` 2592000) y 7 sin uso (`ssoSessionIdleTimeoutRememberMe` 604800). Sin la casilla valen los valores por defecto de Keycloak.
- Sin usuarios ni secretos en el JSON.

### Variables de `.env`

Plantilla en `.env.example`. Copiar a `.env` y reemplazar los valores:

| Variable | Uso |
|---|---|
| `POSTGRES_PASSWORD` | Contraseña de PostgreSQL (`db`). |
| `KEYCLOAK_ADMIN_PASSWORD` | Contraseña del admin de Keycloak (`KC_BOOTSTRAP_ADMIN_*`). Obligatoria para compose. |
| `KEYCLOAK_SEED_CLIENT_PASSWORD` | Contraseña de `client@spartan-gym.test`. Solo la usa el seed. |
| `KEYCLOAK_SEED_EMPLOYEE_PASSWORD` | Contraseña de `employee@spartan-gym.test`. Solo la usa el seed. |
| `KEYCLOAK_SEED_ADMIN_PASSWORD` | Contraseña de `admin@spartan-gym.test`. Solo la usa el seed. |

### Levantar y cargar usuarios

```bash
cd spartan-backend
docker compose up -d                       # levanta db y keycloak
docker compose exec keycloak bash /opt/keycloak/seed/seed-users.sh
```

En Git Bash (Windows), anteponer `MSYS_NO_PATHCONV=1` al comando de `exec`, o Git convierte la ruta `/opt/...`:

```bash
MSYS_NO_PATHCONV=1 docker compose exec keycloak bash /opt/keycloak/seed/seed-users.sh
```

El seed crea `client@spartan-gym.test`, `employee@spartan-gym.test` y `admin@spartan-gym.test`, con su rol de realm. Es repetible.

Consola de administración: `http://localhost:8080` (usuario `admin`, contraseña `KEYCLOAK_ADMIN_PASSWORD`). Keycloak escucha solo en `127.0.0.1`.

### Avisos

- `docker compose` exige `KEYCLOAK_ADMIN_PASSWORD` y `POSTGRES_PASSWORD` aunque se levante un solo servicio. `docker compose up -d` levanta los dos servicios.
- **Sin volumen:** los datos de Keycloak viven en el contenedor. Al recrearlo (`docker compose down` seguido de `up`, borrar el contenedor, o `up -d` después de un cambio en `docker-compose.yml`) se pierden los usuarios: volver a correr el seed.
- **Cambios en el realm:** el import no pisa un realm existente. Un cambio en `keycloak/spartan-gym-realm.json` exige recrear el contenedor de Keycloak (y volver a correr el seed). Para conservar el realm, ver [Tema de login](#tema-de-login).
- El `iss` del token depende del host con el que se pidió: usar siempre `localhost:8080`, o la validación falla con 401.

### Tema de login

El ingreso usa el tema propio `molon-labe` (T-009), escrito a mano, sin build.

```
keycloak/themes/molon-labe/login/
├── theme.properties        ← parent=base, estilos y clases de las pantallas heredadas
├── template.ftl            ← plantilla común
├── login.ftl               ← pantalla de ingreso
├── messages/               ← textos en español
└── resources/              ← css, js, fuentes (con sus licencias) e imágenes
```

- **Montaje:** `docker-compose.yml` monta la carpeta en `/opt/keycloak/themes/molon-labe`, solo lectura.
- **Ver cambios:** `start-dev` no cachea temas. Si un cambio no se ve, `docker compose restart keycloak` (no borra datos ni reimporta).
- **Colores y recursos:** los colores están solo en `resources/css/tokens.css`. Colores, fuentes, imágenes y favicon se copian de `spartan-frontend` y se sincronizan a mano.
- **Versión de Keycloak:** al subirla, comparar `template.ftl` y `login.ftl` con los del tema `base`.
- **Enlaces:** "¿Ritos olvidados?" y "Alistarse en el ejército" aparecen solo si el realm permite recuperar la contraseña o registrarse. Hoy ambas opciones están apagadas.

#### Aplicarlo a un realm existente

El import no modifica un realm ya creado. Hay dos caminos.

**Recrear el contenedor (recomendado en local):**

> **Atención:** se pierden todos los usuarios y los cambios hechos a mano en el realm.

```bash
docker compose up -d --force-recreate keycloak
docker compose exec keycloak bash /opt/keycloak/seed/seed-users.sh   # en Git Bash, con MSYS_NO_PATHCONV=1
```

**Conservar el realm:** el tema igual tiene que estar en el servidor (montado o copiado). En un contenedor local creado antes de T-009:

```bash
docker cp ./keycloak/themes/molon-labe spartan-keycloak:/opt/keycloak/themes/
docker restart spartan-keycloak
```

> Con el `docker-compose.yml` actual, el próximo `docker compose up -d` recrea un contenedor creado antes de T-009 y borra sus datos. Para conservarlo, levantarlo con `docker compose up -d --no-recreate`.

Después, aplicar los valores a mano. Por consola, en **Realm settings**:

| Pestaña | Valor |
|---|---|
| General | Display name: `Molon Labe` |
| Themes | Login theme: `molon-labe` |
| Localization | Internationalization activa, solo `es`, por defecto `es` |
| Login | Remember me activo |
| Sessions | SSO Session Idle Remember Me: 7 días. SSO Session Max Remember Me: 30 días |

O por `kcadm`, dentro del contenedor (`docker compose exec keycloak bash`; así no hay problemas de comillas en PowerShell ni de rutas en Git Bash):

```bash
/opt/keycloak/bin/kcadm.sh config credentials --server http://localhost:8080 --realm master \
  --user "$KC_BOOTSTRAP_ADMIN_USERNAME" --password "$KC_BOOTSTRAP_ADMIN_PASSWORD" --config /tmp/kcadm.config
/opt/keycloak/bin/kcadm.sh update realms/spartan-gym --config /tmp/kcadm.config \
  -s loginTheme=molon-labe -s 'displayName=Molon Labe' -s internationalizationEnabled=true \
  -s 'supportedLocales=["es"]' -s defaultLocale=es -s rememberMe=true \
  -s ssoSessionIdleTimeoutRememberMe=604800 -s ssoSessionMaxLifespanRememberMe=2592000
rm -f /tmp/kcadm.config
```

### Probar `whoami` con un token real

1. Levantar Keycloak y correr el seed (ver arriba).
2. Activar **temporalmente** Direct access grants en el client `spartan-gym-web` (consola de Keycloak: Clients > `spartan-gym-web` > Direct access grants). Es solo para esta prueba: dejarlo desactivado después.
3. Pedir un token de un usuario de prueba:

   ```bash
   curl -s http://localhost:8080/realms/spartan-gym/protocol/openid-connect/token \
     --form-string grant_type=password \
     --form-string client_id=spartan-gym-web \
     --form-string username=admin@spartan-gym.test \
     --form-string password="$KEYCLOAK_SEED_ADMIN_PASSWORD" \
     --form-string scope=openid
   ```

   Usar `access_token` de la respuesta (no `id_token`: el ID token no tiene la audiencia de la API).
4. Llamar a la API (con `dotnet run --project src/SpartanGym.Presentation`):

   ```bash
   curl -s http://localhost:5000/api/auth/whoami -H "Authorization: Bearer $ACCESS_TOKEN"
   # { "roles": ["admin"] }
   ```

5. Desactivar Direct access grants de nuevo.

Sin token, o con el ID token, responde 401. Con el token de `client@` responde `{ "roles": ["client"] }`.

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

- **Ubicación:** `Application/Features/<Modulo>/Commands|Queries/<Nombre>/`. El Command o Query, su response y su Handler van en `<Nombre>Command.cs` o `<Nombre>Query.cs`; el Validator, en un archivo aparte de la misma carpeta (`<Nombre>CommandValidator.cs`).
- **FluentValidation:** Cada Command o Query que recibe datos tiene su propio validator en `Application`.
- **MediatR:** Cada operación tiene su `IRequestHandler<TRequest, TResponse>` que la implementa.
- **Ejemplo:**
  ```csharp
  namespace SpartanGym.Application.Features.Users.Commands.CreateUser;
  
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

- **Sin `Id`:** las respuestas del backend no incluyen el `id`, salvo donde se pida. Vale también para los `items` de los listados paginados.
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
| `Microsoft.AspNetCore.OpenApi` | 10.0.16 | MIT | OpenAPI (T-001; subido en T-006 por NU1903) |
| `Microsoft.NET.Test.Sdk` | 17.14.1 | MIT | Tests |
| `xunit` | 2.9.3 | Apache-2.0 | Test runner |
| `xunit.runner.visualstudio` | 3.1.4 | Apache-2.0 | Test explorer |
| `coverlet.collector` | 6.0.4 | MIT | Cobertura de tests |
| `Microsoft.AspNetCore.Mvc.Testing` | 10.0.16 | MIT | Integration tests (subido en T-006) |
| `Microsoft.EntityFrameworkCore` | 10.0.9 | MIT | ORM (T-002; subido en T-012) |
| `Microsoft.EntityFrameworkCore.Relational` | 10.0.9 | MIT | Referencia directa en Infrastructure (T-012). Evita que Infrastructure y tests resuelvan 10.0.1 (MSB3277) |
| `Microsoft.EntityFrameworkCore.Design` | 10.0.9 | MIT | Solo Presentation, `PrivateAssets=all`. Lo exige `dotnet ef` (T-012) |
| `dotnet-ef` (herramienta local) | 10.0.9 | MIT | Migraciones, en `.config/dotnet-tools.json` (T-012) |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | 10.0.0 | PostgreSQL License | Proveedor PostgreSQL para EF Core (T-002) |
| `EFCore.NamingConventions` | 10.0.0 | MIT | Nombres snake_case en tablas y columnas (T-002) |
| `Microsoft.Extensions.DependencyInjection.Abstractions` | 10.0.16 | MIT | Registro de servicios (T-002; subido en T-006 por NU1903) |
| `Microsoft.Extensions.Configuration.Abstractions` | 10.0.16 | MIT | Lectura de configuración (T-002; subido en T-006 por NU1903) |
| `Microsoft.AspNetCore.Authentication.JwtBearer` | 10.0.16 | MIT | Validación de access tokens de Keycloak (T-006) |
| `Microsoft.IdentityModel.Protocols.OpenIdConnect` | 8.26.0 | MIT | Fija IdentityModel 8.26.0 por GHSA-jhxf-6qff-p2jg (T-006). Ver [Paquetes de autenticación](#paquetes-de-autenticación) |

Transitivos relevantes: `Microsoft.IdentityModel.Tokens` 8.26.0 y `Microsoft.Bcl.Cryptography` 10.0.16 (el 10.0.2 de versiones anteriores tenía la vulnerabilidad). `dotnet list SpartanGym.sln package --vulnerable --include-transitive` no reporta hallazgos.

Central Package Management (`Directory.Packages.props`) centraliza todas las versiones; no hay deduplificación de `packages.lock.json`.

**Desviación de versiones (T-002).** El plan preveía EF Core y las abstracciones `Microsoft.Extensions.*` en `10.0.0`. Con `10.0.0` el restore falla con NU1605: `Npgsql.EntityFrameworkCore.PostgreSQL` y `EFCore.NamingConventions` exigen EF Core `>= 10.0.1`. Por eso se subió a `10.0.1` `Microsoft.EntityFrameworkCore`. Son el mismo major (10); `Npgsql` y `NamingConventions` quedan en `10.0.0`.

---

## Qué viene después

- **T-002 (implementado):** Persistencia base (`SpartanGymDbContext`, EF Core, Npgsql, `IUnitOfWork`). Repositorios genéricos y entidades quedan para los módulos.
- **T-006 (implementado):** Keycloak en el backend (JWT Bearer, roles `Client`/`Employee`/`Admin`, `GET /auth/whoami`, CORS por configuración).
- **T-007 (front):** login contra Keycloak y guards en el front, consumen `GET /auth/whoami` y el contrato de `contracts/auth.md`.
- **T-012 (implementado):** Entidad `User`, sincronización de la sesión (`POST /api/users/me/sync`, `GET` y `PUT /api/users/me`), política `Staff`, migración `InitialCreate`. Contrato en `contracts/users.md`.
- **Módulos de negocio:** Identidad, Membresías, Horarios, Entrenamiento, Asistencia, Dashboards (cada uno con Commands/Queries, Validators, Handlers, Controllers).
