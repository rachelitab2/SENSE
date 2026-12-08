# RFC-010: Autenticación, usuarios y negocios (incluye la base de la aplicación web)

| Campo | Valor |
|---|---|
| **ID** | RFC-010 |
| **Estado** | Propuesta |
| **Tipo** | Funcional |
| **Prioridad** | Alta (bloquea RFC-011 a RFC-015) |
| **Tamaño estimado** | L |
| **Requisito que cubre** | Entrega 2: #1 Versión final funcional (MVP 3.1) |
| **Solicitante** | Equipo SENSE |
| **Responsable** | Tomas |
| **Revisor** | Elian |
| **Fecha** | 2026-12-05 |
| **Fecha objetivo** | 2026-12-08 |
| **Issue de implementación** | _Por crear_ |
| **Rama** | `feature/SENSE-XX-autenticacion` → `develop` |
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

## Pruebas y criterios de aceptación
- [ ] Un usuario nuevo se registra, inicia sesión y ve el layout.
- [ ] Con una contraseña incorrecta, el login responde 401 y la interfaz muestra un mensaje.
- [ ] Sin token, cualquier endpoint protegido responde 401.
- [ ] Prueba automatizada: un usuario del negocio A no obtiene datos del negocio B.
- [ ] La contraseña se guarda con hash, nunca en texto plano.
- [ ] El CI pasa.

## Evidencia requerida
Capturas del registro y del login, y resultado de las pruebas de autenticación, en `docs/evidencias/pruebas/`.

## Trazabilidad
| Elemento | Referencia |
|---|---|
| Issue | |
| Pull Request | |
| Commit de merge | |
| Ejecución de CI | |
| Versión / etiqueta | |

## Aprobación
| Rol | Nombre | Decisión | Fecha |
|---|---|---|---|
| Solicitante | | | |
| Revisor | | | |
