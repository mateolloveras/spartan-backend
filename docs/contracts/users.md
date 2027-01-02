# Contrato HTTP — Usuarios (T-012 y T-013)

**Base URL:** `http://localhost:5000/api` (desarrollo)

Todos los endpoints se escriben relativos a esta base. La ruta completa de cada endpoint es `/api/{path}`.

**Autenticación:** `Authorization: Bearer <access token>` de Keycloak (ver `contracts/auth.md`).

- `/users/me*` (T-012) acepta cualquier token válido: con rol `client`, `employee`, `admin` o sin ninguno de esos roles. No hay 403 en estas rutas.
- `GET /users`, `GET /users/{id}` y `GET /users/summary` (T-013) exigen rol `admin`. Ver la sección "Usuarios (administración)" al final.

**Identidad en `/users/me*`:** el usuario sale solo del claim `sub` del token. Esas rutas no llevan id de usuario. `GET /users/{id}` sí lo lleva, en la ruta.

**Regla para el front:** un 401 significa sesión inválida y el front reautentica. Ningún problema de datos del usuario responde 401. Si el token no trae `sub` y el body de `PUT` es inválido, responde 400 (ver "Orden de validación").

---

## Ficha del usuario

Es la respuesta de `POST /users/me/sync`, `GET /users/me` y `PUT /users/me`. La ficha de `GET /users/{id}` (admin) tiene campos propios: ver "Ver un usuario (admin)".

| campo | tipo | acepta null | notas |
|---|---|---|---|
| `member_number` | number (entero) | no | Número de socio, creciente desde 1. Sin prefijo: `ML-00482` lo arma el front. |
| `first_name` | string | no | Puede ser `""`. |
| `last_name` | string | no | Puede ser `""`. |
| `email` | string | no | En minúsculas. |
| `dni` | string | sí | 7 u 8 dígitos. La clave viene siempre, con `null` si no hay. |
| `phone` | string | sí | La clave viene siempre, con `null` si no hay. Se devuelve como se escribió (recortado). |
| `role` | string | no | Uno solo: `client`, `employee` o `admin`. |
| `status` | string | no | `active`, `inactive` o `pending_approval`. |

En `/users/me*` no se devuelven `id`, `keycloak_id`, `created_at` ni `updated_at`. `GET /users/{id}` sí devuelve `id`, pero tampoco trae `keycloak_id`, `created_at` ni `updated_at`.

```json
{
  "member_number": 482,
  "first_name": "Cliente",
  "last_name": "Prueba",
  "email": "client@spartan-gym.test",
  "dni": null,
  "phone": null,
  "role": "client",
  "status": "active"
}
```

**Enums:** `role`: `client | employee | admin`. `status`: `active | inactive | pending_approval`.

---

## Sincronizar mi usuario — Command

- **Método y ruta:** `POST /users/me/sync`
- **Request:** sin body.
- **Respuesta `200 OK`:** la ficha. Es la misma tanto si se crea como si se actualiza.

Es repetible: llamarla varias veces con los mismos datos no cambia nada. Puede llamarse en simultáneo; todas responden 200 con el mismo `member_number`.

### Qué hace con los datos del token

| Dato | Regla |
|---|---|
| Rol | Si el token trae varios de `client`, `employee`, `admin`, se guarda el de mayor prioridad: `admin`, luego `employee`, luego `client`. Los roles propios de Keycloak se ignoran. |
| Estado (alta) | Con rol: `active`. Sin rol: `pending_approval` y rol `client`. |
| Estado (usuario existente) | Asignar un rol en Keycloak a un `pending_approval` lo pasa a `active`. Un `inactive` **nunca** se reactiva por sincronizar. Sin rol en el token, se conservan rol y estado guardados. |
| Nombre, apellido y correo | Se actualizan desde el token. Si el claim falta o viene vacío, se conserva el valor guardado. En el alta, el nombre o apellido que falta queda `""`. |
| Correo | Se guarda en minúsculas y sin espacios. Un correo que ya es de otra cuenta da 409 y no se actualiza nada. |
| DNI y teléfono | No los toca. Solo se cambian con `PUT /users/me`. |

Un usuario `inactive` igual recibe 200 con `status: inactive`. El front decide qué mostrar; este endpoint no bloquea.

### Errores

| status | cuándo | `detail` |
|---|---|---|
| 401 | Sin token, vencido o inválido | "Se requiere autenticación válida." |
| 401 | Token sin `sub` | "El token no identifica a un usuario." |
| 409 | Alta sin correo en el token | "Tu cuenta no tiene un correo electrónico. Pedile al administrador que lo complete." |
| 409 | El correo es de otra cuenta (alta o cambio de correo). No se crea ni se actualiza nada. | "Ese correo ya está registrado en otra cuenta. Pedile ayuda al administrador." |
| 500 | Error inesperado | Genérico |

---

## Ver mi ficha — Query

- **Método y ruta:** `GET /users/me`
- **Request:** sin parámetros ni body.
- **Respuesta `200 OK`:** la ficha guardada. No modifica nada.

### Errores

| status | cuándo | `detail` |
|---|---|---|
| 401 | Igual que en sincronizar | Igual que en sincronizar |
| 404 | Todavía no se sincronizó esa cuenta | "Todavía no registramos tu perfil. Volvé a iniciar sesión." |
| 500 | Error inesperado | Genérico |

El 404 pasa cuando el front llama a `GET` o `PUT` antes de `POST /users/me/sync`. La solución es sincronizar.

---

## Editar mis datos — Command

- **Método y ruta:** `PUT /users/me`
- **Content-Type:** `application/json`
- **Respuesta `200 OK`:** la ficha actualizada.

### Body

| campo | tipo | obligatorio | acepta null | reglas |
|---|---|---|---|---|
| `dni` | string | no | sí | 7 u 8 dígitos ASCII, sin puntos ni espacios. |
| `phone` | string | no | sí | Solo dígitos, espacios, `+`, `-`, `(` y `)`. Entre 6 y 15 dígitos. Hasta 30 caracteres. |

- El `PUT` **reemplaza ambos campos**. Un campo `null`, ausente o solo con espacios **borra** el dato. Por eso `{}` borra DNI y teléfono.
- Se recortan los espacios de los extremos antes de validar. El teléfono se guarda como se escribió.
- Los demás campos del body se ignoran.
- Un usuario con alta pendiente (`pending_approval`) puede cargar DNI y teléfono.

Ejemplo: `{ "dni": "30123456", "phone": "+54 (11) 4555-1234" }`

### Mensajes de validación (400, en `errors`)

| Campo | Regla | Mensaje |
|---|---|---|
| `dni` | Si viene, 7 u 8 dígitos | "El DNI debe tener 7 u 8 dígitos." |
| `phone` | Si viene, solo caracteres permitidos | "El teléfono solo puede tener números, espacios, +, - y paréntesis." |
| `phone` | Entre 6 y 15 dígitos | "El teléfono debe tener entre 6 y 15 dígitos." |
| `phone` | Hasta 30 caracteres | "El teléfono no puede superar los 30 caracteres." |

### Orden de validación

1. **400** por formato de `dni` o `phone`. Se valida antes que cualquier consulta.
2. **401** si el token no tiene `sub`.
3. **404** si la cuenta no se sincronizó.
4. **409** si la cuenta está `inactive`.
5. **409** si el DNI es de otra cuenta.

Por eso, un `PUT` sin `sub` **y** con body inválido responde **400**, no 401. Con body válido y sin `sub`, responde 401. Un token real de Keycloak siempre trae `sub`.

### Errores

| status | cuándo | cuerpo |
|---|---|---|
| 400 | Formato de `dni` o `phone` inválido | `title` "Datos inválidos", `detail` "Uno o más campos no son válidos.", `errors` con `dni` y/o `phone` (tabla de arriba). |
| 400 | JSON mal formado, tipo equivocado (p. ej. `"dni": 12345678`) o sin body | 400 por defecto de ASP.NET, sin `errors` garantizados (ver `contracts/setup.md`). |
| 401 | Sin token, vencido o inválido | "Se requiere autenticación válida." |
| 401 | Token sin `sub` (con body válido) | "El token no identifica a un usuario." |
| 404 | La cuenta no se sincronizó | "Todavía no registramos tu perfil. Volvé a iniciar sesión." |
| 409 | La cuenta está `inactive` | "Tu cuenta está desactivada y no podés modificar tus datos." |
| 409 | El DNI es de otra cuenta, también si el choque es simultáneo | "Ese DNI ya está registrado en otra cuenta." |
| 415 | `Content-Type` que no es JSON | ProblemDetails (ver `contracts/setup.md`). |
| 500 | Error inesperado | Genérico |

Un DNI propio sin cambios no es conflicto: se puede volver a guardar.

### Ejemplo

```bash
curl -s -X PUT http://localhost:5000/api/users/me \
  -H "Authorization: Bearer $ACCESS_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{ "dni": "30123456", "phone": null }'
```

---

## Formato de errores

Los errores usan el formato de `contracts/setup.md`: `ProblemDetails` con `title`, `status`, `detail` y, en la validación, `errors`. Las claves de `errors` son snake_case.

---

## Usuarios (administración) — T-013

Base `/api`. `Authorization: Bearer <access token>`. Las tres operaciones son de solo lectura: no modifican datos ni llaman a Keycloak. Exigen rol `admin`; con varios roles basta que incluya `admin`. La autorización usa el rol del token: un admin sin ficha en la base puede usarlas.

Solo figuran los usuarios que ya sincronizaron su sesión (`POST /users/me/sync`). Un usuario que existe en Keycloak pero no sincronizó no aparece, no se cuenta y no tiene `id`. Nombre, correo, rol y estado son los de la última sincronización.

**Enums:** `role`: `client | employee | admin`. `status`: `active | inactive | pending_approval`.

### Errores comunes

| status | cuándo | `detail` |
|---|---|---|
| 401 | sin token o vencido | "Se requiere autenticación válida." |
| 403 | token sin rol `admin` | "No tiene permisos para realizar esta operación." |
| 500 | error inesperado | Genérico |

El 401 y el 403 se resuelven antes de validar parámetros o buscar: un no admin recibe 403 aunque mande `page=0` o un id inexistente. No hay 409.

---

### Listar usuarios — Query

- **Método y ruta:** `GET /users`
- **Roles:** `admin`.
- **Request (query string):**

| parámetro | obligatorio | por defecto | valores válidos |
|---|---|---|---|
| `page` | no | 1 | entero >= 1 |
| `page_size` | no | 20 | entero de 1 a 100 |
| `search` | no | sin filtro | hasta 100 caracteres, ya recortado |
| `role` | no | todos | `client`, `employee`, `admin` |
| `status` | no | todos | `active`, `inactive`, `pending_approval` |

- Un parámetro vacío o solo con espacios (`role=`, `search=%20`, `page=`) equivale a omitirlo. Para "todos", el parámetro se omite.
- `role` y `status` se aceptan solo escritos como en la tabla: `Client`, `1`, `all` y `pending` dan 400.
- Los parámetros desconocidos se ignoran, incluidos `sort_by` y `sort_dir`. El orden es fijo.
- Cada parámetro admite un solo valor. Repetirlo no es parte del contrato y nunca da 500.
- Los filtros `search`, `role` y `status` se combinan con Y.

**Búsqueda (`search`):**
1. Se recortan los extremos y se separa por espacios en palabras.
2. Cada palabra tiene que coincidir con al menos una de estas: nombre, apellido, correo o número de socio. `juan perez` y `perez juan` encuentran a Juan Pérez.
3. En nombre, apellido y correo la coincidencia es por fragmento, sin distinguir mayúsculas ni acentos, en los dos sentidos (`jose` encuentra `José`; `José` encuentra `Jose`). La `ñ` se iguala a `n`.
4. `%`, `_`, `\`, comillas y demás símbolos son texto literal.
5. Número de socio: si la palabra son solo dígitos, o dígitos precedidos por `ML-` o `ML` (sin distinguir mayúsculas), coincide además con el socio de exactamente ese número, sin importar los ceros a la izquierda. La palabra también se prueba contra nombre, apellido y correo.
6. Un número demasiado largo para ser de socio no es error: simplemente no coincide por número.
7. No se busca por DNI, teléfono, rol ni estado.

Ejemplos para el socio 482 (y no para el 4820, salvo que el texto esté en su correo): `482`, `00482`, `ML-482`, `ML-00482` y `ml00482` coinciden. `ML-48` no. `ML - 482` (con espacios) no, porque el prefijo va pegado al número.

**Orden:** apellido, nombre y `member_number`, todo ascendente. Apellido y nombre se comparan sin distinguir mayúsculas ni acentos. Un apellido `""` queda al principio.

**Paginación:** `total_count` cuenta todo lo que cumple los filtros, no solo la página. Una página posterior a la última responde 200 con `items: []` y el `total_count` real. `page` muy grande (por ejemplo 2147483647) también responde 200.

- **Respuesta `200`:**

```json
{
  "items": [
    {
      "id": "3f2c9a6e-1b7d-4e8a-9c21-5d0f4b7a8e10",
      "member_number": 482,
      "first_name": "Juan",
      "last_name": "Pérez",
      "email": "juan.perez@example.com",
      "role": "client",
      "status": "active"
    }
  ],
  "page": 1,
  "page_size": 20,
  "total_count": 1
}
```

| campo del ítem | tipo | acepta null | notas |
|---|---|---|---|
| `id` | string (UUID) | no | |
| `member_number` | number (entero) | no | sin prefijo: `ML-00482` lo arma el front |
| `first_name` | string | no | puede ser `""` |
| `last_name` | string | no | puede ser `""` |
| `email` | string | no | en minúsculas |
| `role` | string | no | enum |
| `status` | string | no | enum |

El ítem no lleva `dni`, `phone`, fechas ni `keycloak_id`.

- **Errores:**

| status | cuándo | cuerpo |
|---|---|---|
| 400 | parámetro inválido, o valor no numérico o fuera de `int` en `page` y `page_size` | `title` "Datos inválidos", `detail` "Uno o más campos no son válidos.", `errors` por parámetro |

Claves y mensajes de `errors`:

| clave | mensaje |
|---|---|
| `page` | "La página debe ser un número entero mayor o igual a 1." |
| `page_size` | "El tamaño de página debe estar entre 1 y 100." |
| `search` | "La búsqueda no puede superar los 100 caracteres." |
| `role` | "El rol debe ser client, employee o admin." |
| `status` | "El estado debe ser active, inactive o pending_approval." |

Un valor inválido no se recorta ni se corrige en silencio.

---

### Ver un usuario — Query

- **Método y ruta:** `GET /users/{id}`
- **Roles:** `admin`.
- **Request:** `id` (UUID) en la ruta.
- **Respuesta `200`:** la ficha de administración.

| campo | tipo | acepta null | notas |
|---|---|---|---|
| `id` | string (UUID) | no | |
| `member_number` | number (entero) | no | sin prefijo |
| `first_name` | string | no | puede ser `""` |
| `last_name` | string | no | puede ser `""` |
| `email` | string | no | en minúsculas |
| `dni` | string | sí | la clave viene siempre, con `null` si no hay |
| `phone` | string | sí | la clave viene siempre, con `null` si no hay |
| `role` | string | no | enum |
| `status` | string | no | enum |

Son los campos de la ficha de `/users/me*` más `id`. No trae `keycloak_id`, `created_at` ni `updated_at`.

- **Errores:**

| status | cuándo | `detail` |
|---|---|---|
| 404 | no existe ese `id` | "El usuario solicitado no existe." |
| 404 | `{id}` no es un UUID | Solo se garantiza el status, no el `detail`. |

Un `{id}` que no es UUID responde 404, nunca 500.

---

### Resumen de usuarios — Query

- **Método y ruta:** `GET /users/summary`
- **Roles:** `admin`.
- **Request:** sin parámetros.
- **Respuesta `200`:**

```json
{ "pending_approval_count": 5 }
```

| campo | tipo | acepta null | notas |
|---|---|---|---|
| `pending_approval_count` | number (entero) | no | `0` si no hay pendientes |

Cuenta las filas con `status = pending_approval`. No depende de filtros, búsqueda ni paginación, y no cuenta inactivos: un alta rechazada queda `inactive`. Coincide con el `total_count` de `GET /users?status=pending_approval`.

- **Errores:** solo los comunes.
