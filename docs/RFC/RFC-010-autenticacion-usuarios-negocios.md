# RFC-010: Autenticación, usuarios y negocios (incluye la base de la aplicación web)

| Campo | Valor |
|---|---|
| **ID** | RFC-010 |
| **Estado** | Implementada e integrada |
| **Tipo** | Funcional |
| **Prioridad** | Alta (bloquea RFC-011 a RFC-015) |
| **Tamaño estimado** | L |
| **Requisito que cubre** | Entrega 2: #1 Versión final funcional (MVP 3.1) |
| **Solicitante** | Equipo SENSE |
| **Responsable** | Tomas |
| **Revisor** | Elian |
| **Fecha** | 2026-12-05 |
| **Fecha objetivo** | 2026-12-08 |
| **Issue de implementación** | SENSE-12 (#34) |
| **Rama** | `feature/autenticacion` → `develop` |
| **Depende de** | RFC-005, RFC-006, RFC-008 |
| **Línea base afectada** | BL-002 (v1.0.0) |

## Motivo
El MVP (`docs/alcance-mvp.md` §3.1) exige registro, inicio de sesión y que cada usuario
vea solo los datos de su negocio. Todas las demás funciones dependen de saber quién es
el usuario y a qué negocio pertenece. Hoy el frontend es la plantilla de Vite y el backend
solo tiene `/api/health`.

Esta RFC también toma dos decisiones transversales que usan las RFC 011 a 015.

## Decisiones técnicas transversales
1. **Acceso a datos:** Npgsql con **Dapper**. El esquema ya está definido en SQL
   (`database/init/001_esquema.sql`), así que no hacen falta migraciones de un ORM.
   RFC-004 dejó la elección del ORM para una RFC posterior: es esta. Si el revisor prefiere
   EF Core, se cambia aquí antes de empezar las RFC 011 a 015.
2. **Aislamiento por negocio:** el `negocio_id` sale siempre del token (claim), nunca del
   cuerpo ni de la URL. Toda consulta filtra por `negocio_id`.
3. **Frontend:** React Router para las rutas y un cliente `api.js` (`fetch` con el token)
   que llama a rutas relativas `/api/...`, a través del proxy de Nginx (RFC-005) y del proxy de Vite en desarrollo.

## Alcance
Incluido:
- Backend:
  - `POST /api/auth/registro`: crea el negocio y el usuario `propietario` en una sola transacción.
  - `POST /api/auth/login`: devuelve un JWT (expira en 8 h) con los claims `sub`, `negocio_id` y `rol`.
  - `GET /api/auth/yo`: devuelve los datos del usuario autenticado.
  - Contraseñas con hash (`PasswordHasher<T>` de ASP.NET Core Identity o BCrypt).
  - Autenticación JWT Bearer y `[Authorize]` por defecto en los controladores (salud queda pública).
  - Errores con `ProblemDetails`.
- Configuración: `Jwt__Secret`, `Jwt__Issuer` y `Jwt__ExpiraHoras` en `.env.example` y `docker-compose.yml`, sin valores reales.
- Frontend:
  - Quitar la plantilla de Vite.
  - Layout con menú lateral (Dashboard, Productos, Ventas, Importar, Asistente) y cerrar sesión.
  - Páginas de inicio de sesión y registro.
  - Rutas protegidas que redirigen a `/login` si no hay token.
  - `src/api.js` con manejo de 401.
  - Proxy `/api` en `vite.config.js` para `npm run dev`.
- Pruebas: registro, login correcto e incorrecto, 401 sin token y que un usuario no lee datos de otro negocio.

Fuera de alcance:
- Gestión de empleados (crear usuarios `empleado` desde la interfaz).
- Recuperación de contraseña y verificación de correo.

## Elementos de configuración afectados
| Elemento | Ruta | Acción |
|---|---|---|
| Controlador de autenticación | `backend/Sense.Api/Controllers/AuthController.cs` | Nuevo |
| Servicios y acceso a datos | `backend/Sense.Api/Auth/`, `backend/Sense.Api/Data/` | Nuevo |
| Arranque | `backend/Sense.Api/Program.cs` | Modificado |
| Dependencias | `backend/Sense.Api/Sense.Api.csproj` | Modificado (Dapper, JwtBearer) |
| Variables | `.env.example`, `docker-compose.yml` | Modificado |
| Frontend | `frontend/src/` (rutas, layout, páginas, `api.js`) | Nuevo / Modificado |
| Dependencias del frontend | `frontend/package.json` | Modificado (`react-router-dom`) |
| Pruebas | `backend/Sense.Api.Tests/AuthTests.cs`, `frontend/src/**/*.test.jsx` | Nuevo |
| Documentación | `backend/README.md` | Modificado |

## Impacto
Todos los endpoints posteriores requieren token. Las RFC 011 a 015 usan el layout, el
cliente `api.js` y el `negocio_id` del token.

## Riesgos
| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| Fuga de datos entre negocios | Media | Alta | `negocio_id` solo desde el token; prueba automatizada de aislamiento |
| Secreto JWT versionado por error | Baja | Alta | Solo en `.env`; `.env.example` con un valor de ejemplo marcado |
| Retraso que bloquea al resto | Media | Alta | Integrar primero el layout y `api.js` en un PR temprano, para que otros empiecen sus pantallas |

## Plan de implementación
1. Crear el Issue y la rama desde `develop`.
2. PR 1 (pequeño, temprano): layout, rutas y `api.js` en el frontend; `Dapper` y conexión en el backend.
3. PR 2: endpoints de autenticación, JWT, páginas de login y registro, y pruebas.
4. Ambos PR citan `RFC-010`.

## Reversión
Revertir los PR. El backend vuelve a no requerir autenticación.

## Notas de implementación
### PR de backend (autenticación)
| Punto del alcance | Resultado |
|---|---|
| `POST /api/auth/registro` | Crea negocio y usuario `propietario` en una transacción; 409 si el correo existe (sin distinguir mayúsculas) y no deja un negocio huérfano |
| `POST /api/auth/login` | JWT de 8 h con `sub`, `negocio_id`, `rol`, `name` y `email`. Mismo mensaje y mismo coste de cálculo para correo inexistente y contraseña incorrecta |
| `GET /api/auth/yo` | Filtra por usuario **y** negocio del token; un token con un negocio ajeno responde 401 |
| Contraseñas | `PasswordHasher<T>` (PBKDF2); se vuelve a calcular el hash si el formato queda obsoleto |
| `[Authorize]` por defecto | Política de reserva (*fallback*) que exige usuario autenticado; salud, registro y login son `[AllowAnonymous]` |
| Errores | `ProblemDetails`; sin base de datos o sin `Jwt__Secret` responde 503 en lugar de 500 |
| Configuración | `JWT_SECRET` (obligatoria), `JWT_ISSUER` y `JWT_EXPIRA_HORAS` en `.env.example`; Compose las pasa como `Jwt__*` |
| Pruebas | 19 pruebas nuevas en `Sense.Api.Tests` sobre PostgreSQL real (Testcontainers o `SENSE_TEST_POSTGRES`) |

Decisiones tomadas durante la implementación:
- **Dapper sin ORM**, como propone la sección "Decisiones técnicas transversales".
- **Las pruebas no modifican `ci.yml`**: levantan PostgreSQL con Testcontainers, que usa el
  Docker del runner. Así no se pisa el PR #32 (RFC-007), que también edita el workflow.
- **Sin `Jwt__Secret` la API arranca**: los endpoints de salud (y sus pruebas de RFC-008)
  siguen funcionando; la autenticación responde 503 y valida contra una clave aleatoria.

### PR de frontend (layout y acceso)
| Punto del alcance | Resultado |
|---|---|
| `src/api.js` | Rutas relativas `/api/...`, token `Bearer`, errores `ProblemDetails` convertidos en mensajes; un 401 con token borra la sesión |
| Sesión | `AuthProvider` guarda el token en `localStorage` y lo valida con `GET /api/auth/yo` al cargar la página |
| Rutas | React Router: `/login` y `/registro` públicas; el resto exige sesión y redirige a `/login` recordando la ruta pedida |
| Layout | Menú lateral con el negocio, las secciones del MVP y cerrar sesión; en móvil pasa a una barra superior |
| Páginas | Login, registro (validación en el navegador y errores de la API junto a cada campo), dashboard inicial y secciones "En construcción" que citan su RFC |
| Proxy de desarrollo | `vite.config.js` envía `/api` a `http://localhost:5243` (o a `SENSE_API_URL`), igual que Nginx en Docker |
| Pruebas | 15 pruebas de Vitest con `fetch` simulado; sustituyen a las de la plantilla |

Decisiones tomadas durante la implementación:
- **Estilo**: conserva el de la plantilla inicial (acento morado, marco central con bordes
  finos, marcas en los extremos de las líneas y modo oscuro automático). Se retiraron sus
  imágenes y el contador.
- **Token en `localStorage`**: la API usa JWT en la cabecera `Authorization`, no cookies.
  Caduca a las 8 h y el frontend lo descarta en cuanto la API responde 401.
- **Un solo PR por parte** en lugar del PR temprano de layout del plan: el backend se
  terminó primero y el frontend se apoya en sus endpoints reales.

Verificación manual (navegador, `npm run dev` contra la API y PostgreSQL local):
registro, recarga con sesión, cerrar sesión, contraseña incorrecta (mensaje de la API),
login correcto, modo claro y oscuro, y vista móvil.

## Pruebas y criterios de aceptación
- [x] Un usuario nuevo se registra, inicia sesión y ve el layout.
- [x] Con una contraseña incorrecta, el login responde 401 y la interfaz muestra un mensaje.
- [x] Sin token, cualquier endpoint protegido responde 401.
- [x] Prueba automatizada: un usuario del negocio A no obtiene datos del negocio B.
- [x] La contraseña se guarda con hash, nunca en texto plano.
- [x] El CI pasa.

## Evidencia requerida
Capturas del registro y del login, y resultado de las pruebas de autenticación, en `docs/evidencias/pruebas/`.

Registrada en [`docs/evidencias/pruebas/README.md`](../evidencias/pruebas/README.md#evidencias-de-autenticación-rfc-010).

## Trazabilidad
| Elemento | Referencia |
|---|---|
| Issue | SENSE-12 (#34) |
| Pull Request | #35 (backend) · #39 (frontend) |
| Commit de merge | `31d0aa079165199123e651852fc8a9540bc67c98` (#35) · `2fea9d79fa53aac21a6cce56fec2edef25016b1b` (#39) |
| Ejecución de CI | [run de #35 en `develop`](https://github.com/rachelitab2/SENSE/actions/runs/48371019354) y [run de #39 en `develop`](https://github.com/rachelitab2/SENSE/actions/runs/48379948483), en verde |
| Versión / etiqueta | `v0.2.0` (planificada en RFC-017) |

Desviaciones registradas:
- La rama se llamó `feature/autenticacion` en lugar de `feature/SENSE-XX-descripcion`.
- Los commits del backend llevan el prefijo `SENSE-11`, que corresponde a otro Issue (#13); el Issue de esta RFC es SENSE-12 (#34).
- El PR #35 se integró antes de subir los commits del frontend, que entraron en un segundo PR (#39).

## Aprobación
| Rol | Nombre | Decisión | Fecha |
|---|---|---|---|
| Solicitante | | | |
| Revisor | Elian | Aprobó los PR [#35](https://github.com/rachelitab2/SENSE/pull/35) y [#39](https://github.com/rachelitab2/SENSE/pull/39) | 2026-12-09 |
