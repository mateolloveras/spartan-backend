# Contrato HTTP — Usuarios (T-012)

**Base URL:** `http://localhost:5000/api` (desarrollo)

Todos los endpoints se escriben relativos a esta base. La ruta completa de cada endpoint es `/api/{path}`.

**Autenticación:** `Authorization: Bearer <access token>` de Keycloak (ver `contracts/auth.md`). Las tres operaciones aceptan cualquier token válido: con rol `client`, `employee`, `admin` o sin ninguno de esos roles. No hay 403.

**Identidad:** el usuario sale solo del claim `sub` del token. Ningún request lleva id de usuario.

**Regla para el front:** un 401 significa sesión inválida y el front reautentica. Ningún problema de datos del usuario responde 401. Si el token no trae `sub` y el body de `PUT` es inválido, responde 400 (ver "Orden de validación").

---

## Ficha del usuario

Es la respuesta de las tres operaciones.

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

No se devuelven `id`, `keycloak_id`, `created_at` ni `updated_at`.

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
