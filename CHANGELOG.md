# Changelog — SpartanGym Backend

## [2027-01-02] — T-013 Listado de usuarios

### Agregado
- El admin ve el listado de usuarios, de 20 por página (hasta 100), con búsqueda por nombre, apellido, correo o número de socio, sin distinguir mayúsculas ni acentos.
- El listado se puede filtrar por rol y por estado, y los filtros se combinan con la búsqueda.
- El admin puede abrir la ficha de un usuario, con su DNI y teléfono.
- El admin ve cuántas altas quedan pendientes de aprobación.
- Los usuarios aparecen en el listado desde su primera sincronización (`POST /api/users/me/sync`).

### Cambiado
- Un parámetro inválido en el listado responde 400 con el detalle por campo. No se corrige en silencio.
- El listado ordena por apellido, nombre y número de socio.
- La base tiene un índice por rol y estado, y la extensión `unaccent`. Hay que aplicar la migración `AddUserListing` a mano (`docs/setup.md`).

## [2027-01-02] — T-012 Entidad User y sincronización de la sesión

### Agregado
- Cada persona que entra con Keycloak queda registrada en la base, con un número de socio que no cambia.
- `POST /api/users/me/sync`: crea o actualiza la ficha con los datos del token. Responde la ficha.
- `GET /api/users/me`: devuelve la ficha guardada (404 si todavía no se sincronizó).
- `PUT /api/users/me`: permite cargar, corregir o borrar el DNI y el teléfono.
- Los usuarios sin rol quedan como clientes pendientes de aprobación. Asignarles un rol en Keycloak los activa al sincronizar.
- Política `Staff` para los módulos: admite empleados y administradores.

### Cambiado
- Keycloak manda sobre rol, nombre, apellido y correo: se copian desde el token al sincronizar.
- Un correo que ya pertenece a otra cuenta da 409. Las cuentas no se unen por correo.
- Un usuario inactivo no se reactiva al sincronizar y no puede modificar sus datos.
- La base tiene su primera tabla (`users`). Hay que aplicar la migración `InitialCreate` a mano (`docs/setup.md`).

## [2027-01-02] — T-009 Tema de Keycloak con el diseño del login

### Agregado
- La pantalla de ingreso de Keycloak usa el diseño de Molon Labe, en español y sin recursos externos (tema `molon-labe` en `keycloak/themes/`).
- Casilla "Permanecer en la guardia": mantiene la sesión hasta 30 días, o 7 sin uso.
- Avisos en español dentro de la tarjeta: campos vacíos, credenciales incorrectas, cuenta desactivada y sesión vencida.

### Cambiado
- El realm se muestra como "Molon Labe" y su único idioma es español.
- Un contenedor de Keycloak ya creado necesita recrearse, o aplicar los valores a mano, para ver el tema. Recrearlo borra sus usuarios (`docs/setup.md`, "Tema de login").

## [2027-01-02] — T-008 Documentación al día

### Cambiado
- `CLAUDE.md` y `docs/setup.md` describen la solución actual: cuatro capas, CQRS, PostgreSQL y Keycloak.

## [2026-12-28] — T-006 Keycloak en el backend: JWT, roles y CORS

### Agregado
- La API valida los tokens de Keycloak: solo entran las peticiones con un access token válido (firma, emisor, audiencia y vigencia).
- Todos los endpoints exigen autenticación por defecto, salvo `GET /api/health` y la documentación OpenAPI en desarrollo.
- Nuevo endpoint `GET /api/auth/whoami`: devuelve los roles de la aplicación (`client`, `employee`, `admin`) del usuario autenticado. Un token válido sin esos roles responde una lista vacía.
- Autorización por rol disponible para los módulos: `Client`, `Employee` y `Admin`. Sin jerarquía entre roles.
- El documento OpenAPI declara el esquema de seguridad Bearer.
- Keycloak 26.8.4 en `docker-compose.yml`, con el realm `spartan-gym` importado desde `keycloak/spartan-gym-realm.json` (roles, client `spartan-gym-web` con PKCE y audiencia `spartan-gym-api`).
- Script `keycloak/seed-users.sh` que crea un usuario de prueba por rol.
- Contrato HTTP de auth (`docs/contracts/auth.md`) con los claims del access token que usa el front.

### Cambiado
- Los orígenes de CORS salen de `Cors:AllowedOrigins` en lugar de estar fijos en el código. Por defecto sigue `http://localhost:4200`.
- Keycloak y la validación del token se configuran con `Keycloak:Authority` y `Keycloak:Audience` (variables `Keycloak__Authority` y `Keycloak__Audience`). Si faltan, o si la autoridad no es `https` fuera de desarrollo, la API no arranca y el mensaje indica la clave.
- Sin token, un verbo o un `Content-Type` incorrecto en una ruta protegida responde 401 en vez de 405 o 415. Con token válido, la respuesta no cambia.
- `docker compose` exige `KEYCLOAK_ADMIN_PASSWORD` en `.env` además de `POSTGRES_PASSWORD`, incluso para levantar solo la base de datos.
- Paquetes: ASP.NET Core 10.0.16 (JwtBearer, OpenAPI, Mvc.Testing y abstracciones de `Microsoft.Extensions`); `Microsoft.IdentityModel.Protocols.OpenIdConnect` 8.26.0 fijado para corregir la vulnerabilidad GHSA-jhxf-6qff-p2jg (NU1903).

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
