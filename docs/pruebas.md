# Pruebas automatizadas — SENSE

RFC: RFC-008 · Pruebas de autenticación: RFC-010

## Estrategia

| Componente | Herramienta | Ubicación |
|---|---|---|
| Backend | xUnit y `Microsoft.AspNetCore.Mvc.Testing` | `backend/Sense.Api.Tests/` |
| Frontend | Vitest, Testing Library y jsdom | junto al componente (`*.test.jsx`) |

Las pruebas de salud y de configuración no necesitan PostgreSQL. Las de autenticación
(RFC-010) sí: cada ejecución crea una base de datos vacía con los scripts de
`database/init` (el mismo esquema que usa Docker Compose) y la borra al terminar.

| Origen de PostgreSQL | Cuándo se usa |
|---|---|
| Variable `SENSE_TEST_POSTGRES` | Si está definida: cadena de conexión a un servidor con permiso para crear bases de datos |
| Contenedor `postgres:17-alpine` (Testcontainers) | Si la variable no existe. Requiere Docker; el runner del CI lo tiene |

## Qué se prueba

| Prueba | Resultado esperado |
|---|---|
| `GET /api/health` | 200, `status: ok` |
| `GET /api/health/database` sin cadena de conexión | 503, `status: not_configured` |
| `GET /api/health/database` con PostgreSQL inaccesible | 503, `status: unavailable` |
| Registro | 201 con token; crea el negocio y el usuario `propietario` |
| Registro con correo repetido (sin distinguir mayúsculas) | 409 y no crea otro negocio |
| Registro con datos inválidos (4 casos) | 400 con los errores de validación |
| Contraseña en la base de datos | Se guarda con hash y el hash verifica la contraseña |
| Login correcto | 200 con token y los datos del usuario |
| Login con contraseña incorrecta o correo inexistente | 401 con el mismo mensaje |
| `GET /api/auth/yo` con token | 200 con el usuario y su negocio |
| Endpoint protegido sin token | 401 |
| Token firmado con otra clave | 401 |
| Salud con autenticación activa | `/api/health` y `/api/health/database` siguen siendo públicos |
| Aislamiento: usuario del negocio A | Solo ve los datos del negocio A |
| Aislamiento: token válido con el negocio de otro usuario | 401 |
| Sin `Jwt__Secret` | Login 503 y ningún token es aceptado |
| Sin base de datos | Login 503 |
| Frontend: ruta protegida sin sesión | Redirige a la página de inicio de sesión |
| Frontend: token guardado y válido | Muestra el layout con el negocio del usuario y envía `Authorization: Bearer` |
| Frontend: token caducado (401 en `/api/auth/yo`) | Borra el token y vuelve al inicio de sesión |
| Frontend: cerrar sesión | Borra el token y vuelve al inicio de sesión |
| Frontend: login correcto | Guarda el token y abre la ruta que se había pedido |
| Frontend: login con contraseña incorrecta | Muestra el mensaje de la API y no guarda token |
| Frontend: login sin conexión con el servidor | Muestra un aviso |
| Frontend: registro con campos inválidos | Muestra los errores junto a cada campo sin llamar a la API |
| Frontend: registro correcto | Entra al dashboard |
| Frontend: registro con correo en uso (409) | Muestra el error junto al campo de correo |
| Frontend: cliente `api.js` (5 casos) | Token, cuerpo JSON, 401, errores de validación y 503 |

Las pruebas del frontend simulan `fetch` (`src/test/utilidades.jsx`), así que no
necesitan el backend. Sustituyen a las de la plantilla inicial (título y contador),
que dejó de existir con RFC-010.

## Ejecución en local

Backend, desde la raíz del repositorio:

```
dotnet test backend/Sense.slnx
```

Sin Docker, con un PostgreSQL propio (PowerShell):

```
$env:SENSE_TEST_POSTGRES = "Host=localhost;Port=5432;Username=<usuario>;Password=<contraseña>;Database=postgres"
dotnet test backend/Sense.slnx
```

Frontend:

```
cd frontend
npm ci
npm test
```

## En el CI

El workflow ejecuta ambas suites. Si una prueba falla, el job falla. Los
resultados quedan como artefactos del run:

| Artefacto | Contenido |
|---|---|
| `test-results-backend` | resultados (`.trx`) y cobertura (Cobertura XML) |
| `test-results-frontend` | resultados (JUnit XML) |

La cobertura es informativa: no hay un umbral obligatorio.

## Regla para los módulos nuevos

Cada RFC funcional (010 a 015) incluye las pruebas de su módulo en el mismo
Pull Request.
