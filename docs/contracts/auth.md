# Contrato HTTP — Auth (T-006)

**Base URL:** `http://localhost:5000/api` (desarrollo)

Todos los endpoints se escriben relativos a esta base. La ruta completa de cada endpoint es `/api/{path}`.

**Autenticación:** access token JWT emitido por Keycloak (realm `spartan-gym`), enviado en el header `Authorization: Bearer <token>`. El ID token no sirve.

---

## WhoAmI — Roles del usuario autenticado

Devuelve los roles de la aplicación (`client`, `employee`, `admin`) que trae el access token. Lo usa el front para decidir a qué área de la app redirige.

- **Método:** `GET`
- **Ruta:** `/auth/whoami` (completa: `GET /api/auth/whoami`)
- **Autenticación:** Requerida. Cualquier token válido sirve, aunque no traiga ninguno de los roles de la app.
- **Request:** sin parámetros ni body.

### Respuesta 200 OK

```json
{
  "roles": ["admin"]
}
```

| campo | tipo | acepta null | notas |
|---|---|---|---|
| `roles` | string[] | no | Puede ser `[]` (token válido sin roles de la app). Sin duplicados, en orden fijo `client`, `employee`, `admin`. Solo incluye roles de la app: los roles propios de Keycloak se descartan. |

No se devuelven `id`, `sub` ni datos personales.

**Enums:** `roles[]`: `client | employee | admin`

### Errores

| status | cuándo | cuerpo |
|---|---|---|
| 401 | Sin token, token mal formado, firma inválida, otro emisor, otra audiencia, vencido (tolerancia de 30 s), o Keycloak no disponible sin metadatos cacheados | ProblemDetails: `title` "No autorizado", `detail` "Se requiere autenticación válida." |
| 500 | Error inesperado | ProblemDetails (ver `contracts/setup.md`) |

Este endpoint no devuelve 400, 403, 404 ni 409.

En el resto de la API, un token válido con rol insuficiente da **403**: `title` "Acceso denegado", `detail` "No tiene permisos para realizar esta operación."

El front no debe depender del header `WWW-Authenticate`.

### Ejemplo

```bash
curl -s http://localhost:5000/api/auth/whoami \
  -H "Authorization: Bearer $ACCESS_TOKEN"
```

---

## Claims del access token

Lo que el backend lee del access token. Lo necesita T-007 (login, interceptor y guards) y el módulo de usuarios (T-012).

| claim | tipo | contenido |
|---|---|---|
| `sub` | string | Identificador de la cuenta en Keycloak. Es la clave con la que el backend reconoce al usuario. Sin `sub`, la API responde 401. |
| `email` | string | Correo de la cuenta. La sincronización lo guarda en minúsculas. Sin correo no se crea el usuario (409 en el alta). |
| `given_name` | string | Nombre. Puede faltar: se guarda `""` en el alta y se conserva el valor anterior después. |
| `family_name` | string | Apellido. Mismas reglas que `given_name`. |
| `realm_access.roles` | string[] | Roles de realm del usuario. Incluye roles propios de Keycloak (`offline_access`, `uma_authorization`, `default-roles-spartan-gym`): el backend se queda solo con `client`, `employee` y `admin`. Puede faltar; en ese caso `whoami` responde `[]`. |
| `aud` | string o string[] | Debe incluir `spartan-gym-api`. Keycloak también agrega `account`. Lo agrega el mapper de audiencia del client `spartan-gym-web` (solo en el access token). |
| `iss` | string | `http://localhost:8080/realms/spartan-gym` en desarrollo. Debe coincidir exactamente con la autoridad configurada (`localhost` y `127.0.0.1` no son equivalentes). |
| `azp` | string | `spartan-gym-web` (client del front). |

No existe un claim `role` en la raíz del payload. El backend no lee el claim `role`. Los claims `given_name` y `family_name` y el `email` salen del scope `profile` y `email` de Keycloak; están confirmados con un token real.

Rol de la aplicación: el backend toma `client`, `employee` y `admin` de `realm_access.roles`. Si hay más de uno, para `users` se guarda el de mayor prioridad (`admin`, luego `employee`, luego `client`). Ver `contracts/users.md`.

Un usuario puede tener más de un rol y no hay jerarquía entre ellos: `whoami` devuelve todos los que tenga. Qué pantalla se le muestra en ese caso lo define T-007.

### Políticas de autorización (para referencia)

Las políticas `Client`, `Employee` y `Admin` exigen que el token traiga el rol correspondiente en `realm_access.roles`. Sin jerarquía.

La política `Staff` exige `employee` o `admin`. Un token de cliente o sin roles recibe 403. Ningún endpoint la usa todavía.

Los endpoints de negocio que usen estas políticas responderán 403 con un rol insuficiente. Los endpoints de `users` no piden rol: cualquier token válido sirve.

`GET /auth/whoami` no cambia. El front lo usa hasta T-015, que pasa a `POST /users/me/sync`.
