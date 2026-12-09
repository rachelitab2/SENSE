# Backend

API REST de SENSE con C# y ASP.NET Core (.NET 10). Es responsable de la lógica de negocio,
de la autenticación y del acceso a PostgreSQL.

## Estructura

| Ruta | Contenido |
|---|---|
| `Sense.slnx` | Solución (API y pruebas) |
| `Sense.Api/Program.cs` | Arranque, autenticación JWT y registro de servicios |
| `Sense.Api/Controllers/` | Endpoints |
| `Sense.Api/Auth/` | Opciones y emisión del JWT, claims y modelos de autenticación |
| `Sense.Api/Data/` | Acceso a datos con Dapper |
| `Sense.Api/DatabaseConnection.cs` | Origen de datos de PostgreSQL |
| `Sense.Api/SenseExceptionHandler.cs` | Errores de dependencias (base de datos, JWT) como `503` |
| `Sense.Api.Tests/` | Pruebas (ver [docs/pruebas.md](../docs/pruebas.md)) |

## Decisiones técnicas (RFC-010)

- **Acceso a datos:** Npgsql con **Dapper**. El esquema se define en SQL
  ([`database/init/001_esquema.sql`](../database/init/001_esquema.sql)), así que no hay migraciones de un ORM.
- **Autenticación:** JWT Bearer firmado con HMAC-SHA256. Todos los endpoints exigen token
  salvo los marcados con `[AllowAnonymous]` (salud, registro y login).
- **Aislamiento por negocio:** el `negocio_id` sale **siempre** del token (claim `negocio_id`),
  nunca del cuerpo ni de la URL. Toda consulta de un usuario autenticado filtra por `negocio_id`.
  En los controladores se obtiene con `User.ObtenerNegocioId()`.
- **Contraseñas:** `PasswordHasher<T>` de ASP.NET Core Identity (PBKDF2). Nunca se guardan en texto plano.
- **Errores:** formato `ProblemDetails` (`application/problem+json`).

## Endpoints

| Método y ruta | Autenticación | Respuesta |
|---|---|---|
| `GET /api/health` | Pública | `200` si la API responde |
| `GET /api/health/database` | Pública | `200` si PostgreSQL responde; `503` si no está configurado o disponible |
| `POST /api/auth/registro` | Pública | `201` con token: crea el negocio y su usuario `propietario`. `400` datos inválidos, `409` correo en uso |
| `POST /api/auth/login` | Pública | `200` con token. `401` si el correo o la contraseña no son correctos (mismo mensaje en ambos casos) |
| `GET /api/auth/yo` | Token | `200` con el usuario y su negocio. `401` sin token o con un token no válido |

Cuerpos de ejemplo (ver también `Sense.Api/Sense.Api.http`):

```json
// POST /api/auth/registro
{ "nombreNegocio": "Colmado Ana", "nombre": "Ana Pérez", "email": "ana@ejemplo.com", "password": "Clave-Segura-123" }

// POST /api/auth/login
{ "email": "ana@ejemplo.com", "password": "Clave-Segura-123" }

// Respuesta de registro y login
{
  "token": "eyJhbGciOiJIUzI1NiIs...",
  "expiraEn": "2026-12-09T20:00:00+00:00",
  "usuario": { "id": 1, "nombre": "Ana Pérez", "email": "ana@ejemplo.com", "rol": "propietario",
               "negocio": { "id": 1, "nombre": "Colmado Ana" } }
}
```

El token se envía en la cabecera `Authorization: Bearer <token>` y contiene los claims
`sub` (usuario), `negocio_id`, `rol`, `name` y `email`. Expira a las `Jwt__ExpiraHoras` horas (8 por defecto).

## Configuración

Nada sensible se guarda en el repositorio. En Docker Compose los valores llegan desde `.env`
(ver [docs/docker-compose.md](../docs/docker-compose.md)). Fuera de Docker:

| Clave | Variable de entorno | Valor |
|---|---|---|
| `ConnectionStrings:Default` | `ConnectionStrings__Default` | Cadena de conexión a PostgreSQL |
| `Jwt:Secret` | `Jwt__Secret` | **Obligatoria para autenticar.** Mínimo 32 caracteres |
| `Jwt:Issuer` | `Jwt__Issuer` | Opcional, por defecto `sense-api` |
| `Jwt:Audience` | `Jwt__Audience` | Opcional, por defecto `sense-web` |
| `Jwt:ExpiraHoras` | `Jwt__ExpiraHoras` | Opcional, por defecto `8` |

Sin `Jwt__Secret` o sin cadena de conexión la API arranca igual (los endpoints de salud
funcionan), pero registro y login responden `503` y no se acepta ningún token.

## Ejecutar

Requiere el SDK de .NET 10 y una base de datos creada con `database/init/001_esquema.sql`.
Desde `backend/`, guarda la configuración con *user-secrets* (queda fuera del repositorio):

```powershell
dotnet user-secrets --project Sense.Api init
dotnet user-secrets --project Sense.Api set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=sense;Username=<usuario>;Password=<contraseña>"
dotnet user-secrets --project Sense.Api set "Jwt:Secret" "<secreto de al menos 32 caracteres>"
dotnet run --project Sense.Api --launch-profile http
```

La API queda en `http://localhost:5243`.

## Pruebas

```powershell
dotnet test Sense.slnx
```

Las pruebas de autenticación usan un PostgreSQL real: Docker (Testcontainers) o un servidor
indicado en `SENSE_TEST_POSTGRES`. Detalles en [docs/pruebas.md](../docs/pruebas.md).
