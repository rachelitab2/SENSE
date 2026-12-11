# RFC-006: Contenedorización completa con Docker Compose

| Campo | Valor |
|---|---|
| **ID** | RFC-006 |
| **Estado** | Implementada e integrada |
| **Tipo** | Infraestructura · Corrección |
| **Prioridad** | Alta |
| **Tamaño estimado** | M |
| **Requisito que cubre** | Entrega 1: #1 Dockerfile, #2 Docker Compose, #4 Variables de entorno · Entrega 2: #1 Versión funcional |
| **Solicitante** | Equipo SENSE |
| **Responsable** | Tomas |
| **Revisor** | Rachel |
| **Fecha** | 2026-12-05 |
| **Fecha objetivo** | 2026-12-06 |
| **Issues de implementación** | SENSE-07 (#7) integrado en el PR #21 · SENSE-11 (#13) Dockerfile del backend |
| **Rama** | `feature/SENSE-11-backend-dockerfile` → `develop` |
| **Depende de** | RFC-004 (backend base), RFC-009 (convenciones) |
| **Línea base afectada** | BL-002 (v1.0.0) |

## Motivo
`docker-compose.yml` (SENSE-07) y `docs/docker-compose.md` citan esta RFC, pero el
documento no existía. Además:
- Falta `backend/Dockerfile`, así que el servicio `backend` está desactivado con `profiles`.
- `.env.example` tiene restos de un conflicto de merge (línea `=======` y la variable
  `ConnectionStrings__Default` duplicada).
- El job `docker` del CI falló con `empty compose file`: en al menos una rama,
  `docker-compose.yml` quedó vacío.

## Alcance
Incluido:
- Registrar de forma retroactiva lo que ya hizo SENSE-07 (`docker-compose.yml` y `docs/docker-compose.md`).
- Crear `backend/Dockerfile` multi-etapa: `mcr.microsoft.com/dotnet/sdk:10.0` para compilar
  y `mcr.microsoft.com/dotnet/aspnet:10.0` para ejecutar, en el puerto 8080.
- Crear `backend/.dockerignore` (`bin/`, `obj/`, `.vs/`, `*.user`).
- Instalar `curl` en la imagen final del backend y agregar en Compose un `healthcheck`
  contra `/api/health`.
- Quitar `profiles: ["backend"]` del servicio `backend`.
- Limpiar `.env.example`: quitar el marcador de conflicto y dejar una sola `ConnectionStrings__Default`.
- Comprobar que `docker-compose.yml` tenga contenido en `main`, `develop` y las ramas abiertas.
- Actualizar `docs/docker-compose.md`: el backend ya no está pendiente.

Fuera de alcance:
- `ai-agent/Dockerfile` (RFC-015).
- Variables nuevas de autenticación (las agrega RFC-010).
- Publicar las imágenes en un registro (RFC-017).

## Elementos de configuración afectados
| Elemento | Ruta | Acción |
|---|---|---|
| Dockerfile del backend | `backend/Dockerfile` | Nuevo |
| Exclusiones de Docker | `backend/.dockerignore` | Nuevo |
| Orquestación | `docker-compose.yml` | Modificado |
| Variables de ejemplo | `.env.example` | Corregido |
| Documentación | `docs/docker-compose.md` | Modificado |

## Impacto
Con este cambio, `docker compose up -d --build` levanta frontend, backend, base de datos
y Ollama desde un clon limpio. Es la base para la demostración y para la prueba de humo
del backend en el CI, que hoy se omite.

## Riesgos
| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| Otra RFC edita `.env.example` o `docker-compose.yml` a la vez | Alta | Media | Integrar esta RFC primero; las demás hacen rebase sobre `develop` |
| El backend arranca antes de que PostgreSQL esté listo | Baja | Media | `depends_on` con `service_healthy` (ya configurado) |
| La imagen final queda grande | Media | Baja | Multi-etapa; solo se copia la salida de `dotnet publish` |

## Plan de implementación
1. Crear el Issue y la rama desde `develop`.
2. Corregir `.env.example` en un commit separado: `SENSE-XX: corregir conflicto en .env.example (RFC-006)`.
3. Crear `backend/Dockerfile` y `backend/.dockerignore`.
4. Editar `docker-compose.yml` (quitar el perfil y agregar el `healthcheck`).
5. Probar desde un clon limpio: `cp .env.example .env`, `docker compose up -d --build`.
6. Si `main` tiene el compose vacío, se corrige al integrar `develop` en `main`, no con un commit directo.
7. Abrir el PR con `Closes #13` y `RFC-006`.

## Reversión
Revertir el PR. El servicio `backend` vuelve a quedar detrás de su perfil.

## Notas de implementación
- **Estado de `docker-compose.yml` por rama (2026-12-07):** tiene contenido en `develop`
  y `feature/docker-compose`. En `main` y en las ramas ya integradas sigue el archivo
  inicial vacío; `main` se corrige al integrar `develop` en `main` (paso 6), sin commit directo.
- **Dependencia con `ai-agent`:** se quitó `depends_on: ai-agent` del backend. Con el
  servicio `ai-agent` detrás de su perfil, esa dependencia hacía depender el arranque
  del backend de un servicio desactivado. El backend llama al agente por HTTP solo
  cuando se usa el asistente; si RFC-015 necesita la dependencia, la agrega.
- **Seguridad de la imagen:** se ejecuta con el usuario sin privilegios `app` de la
  imagen base y la cadena de conexión llega solo por variable de entorno.
- **Validación local sin Docker:** se ejecutaron los mismos `dotnet restore` y
  `dotnet publish` del Dockerfile sobre el contexto filtrado por `.dockerignore`, y la
  API publicada respondió `200` en `/api/health` usando `ASPNETCORE_HTTP_PORTS`.
  La construcción de la imagen la valida el job `docker` del CI.

## Pruebas y criterios de aceptación
- [x] `.env.example` no contiene marcadores de conflicto (`<<<<<<<`, `=======`, `>>>>>>>`).
- [x] `docker compose config -q` pasa sin errores.
- [x] `docker compose up -d --build` deja los servicios `frontend`, `backend`, `database` y `ollama` en estado `healthy`.
- [x] `curl.exe http://localhost:5000/api/health/database` responde HTTP 200.
- [x] El job `docker` del CI ejecuta la prueba de humo del backend y pasa (ejecución #8, commit `ef363ba`).

## Evidencia requerida
Salida de `docker compose ps` y de la prueba de `/api/health/database`, más el enlace a la
ejecución del CI, en `docs/evidencias/docker/`.

## Trazabilidad
| Elemento | Referencia |
|---|---|
| Issue | SENSE-07 (#7), SENSE-11 (#13) |
| Pull Request | #21 (SENSE-07) · Sin PR de integración identificado para SENSE-11 (commits directos a `develop`). |
| Commit de merge | `e185cd6` (PR #21, SENSE-07) |
| Ejecución de CI | #8 · `ef363ba` · Correcta |
| Versión / etiqueta | |

## Aprobación
| Rol | Nombre | Decisión | Fecha |
|---|---|---|---|
| Solicitante | | | |
| Revisor | | | |
