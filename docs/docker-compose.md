# Docker Compose — SENSE

| Campo | Valor |
|---|---|
| **Issue** | SENSE-07 (#7) |
| **RFC relacionado** | RFC-006 |
| **Rama** | `feature/docker-compose` |
| **Archivos** | `docker-compose.yml`, `.env.example`, este documento |

## 1. Servicios

| Servicio | Imagen / build | Puerto interno | Puerto en el anfitrión | Estado |
|---|---|---|---|---|
| `frontend` | build `./frontend` → `sense/frontend` (Nginx) | 80 | `FRONTEND_PORT` (3000) | Disponible |
| `backend` | build `./backend` → `sense/backend` (ASP.NET Core) | 8080 | `BACKEND_PORT` (5000) | **Pendiente**: `backend/Dockerfile` llega con SENSE-11 |
| `ai-agent` | build `./ai-agent` → `sense/ai-agent` (ASP.NET Core) | 8080 | `127.0.0.1:AI_AGENT_PORT` (5001) | **Pendiente**: falta `ai-agent/Dockerfile` |
| `ollama` | `ollama/ollama:${OLLAMA_IMAGE_TAG}` | 11434 | `127.0.0.1:OLLAMA_PORT` (11434) | Disponible |
| `database` | `postgres:${POSTGRES_IMAGE_TAG}` | 5432 | `127.0.0.1:POSTGRES_PORT` (5432) | Disponible |

Los servicios pendientes están definidos con **perfiles** (`backend` y `ai-agent`),
así `docker compose up` no falla mientras no existan sus Dockerfiles. Cuando un
Dockerfile esté listo, se elimina la línea `profiles:` del servicio mediante su
propio PR.

### Dependencias

```
frontend ──(navegador)──> backend ──> database   (espera a que esté healthy)
                             └──────> ai-agent ──> ollama (espera a que esté healthy)
```

- `backend` depende de `database` (`service_healthy`) y, de forma opcional
  (`required: false`), de `ai-agent`.
- `ai-agent` depende de `ollama` (`service_healthy`).
- `frontend` no depende de otros contenedores: son archivos estáticos que el
  navegador usa para llamar al backend por `http://localhost:BACKEND_PORT`.

### Healthchecks

| Servicio | Comprobación |
|---|---|
| `frontend` | `wget --spider http://localhost/` |
| `ollama` | `ollama list` |
| `database` | `pg_isready -U $POSTGRES_USER -d $POSTGRES_DB` |
| `backend` | Pendiente: expone `/api/health` (SENSE-06), pero la imagen `aspnet` no trae `curl`/`wget`; se añadirá cuando SENSE-11 lo resuelva |
| `ai-agent` | Pendiente: añadir un endpoint de salud cuando exista el código |

## 2. Redes y persistencia

- **Red:** `sense-network` (bridge). Todos los servicios se comunican por su
  nombre de servicio (`database`, `ollama`, `ai-agent`, `backend`).
- **Volúmenes:**
  - `sense-postgres-data` → `/var/lib/postgresql/data` (datos de PostgreSQL).
  - `sense-ollama-data` → `/root/.ollama` (modelos descargados; evita volver a
    descargarlos al recrear el contenedor).
- **Inicialización de la base de datos:** `./database/init` se monta en
  `/docker-entrypoint-initdb.d` (solo lectura). PostgreSQL ejecuta esos scripts
  (`001_esquema.sql` de SENSE-04) **solo la primera vez**, cuando el volumen
  está vacío. Para volver a aplicarlos: `docker compose down -v` (borra los datos).
- **Puertos:** solo `frontend` y `backend` se publican en todas las interfaces.
  `database`, `ollama` y `ai-agent` se publican en `127.0.0.1`, de modo que solo
  son accesibles desde el propio equipo (útil para pgAdmin o pruebas), no desde la red.

## 3. Variables de entorno

Se definen en `.env` (copia local de `.env.example`, ignorada por Git).

| Variable | Valor de ejemplo | Uso |
|---|---|---|
| `SENSE_VERSION` | `dev` | Etiqueta de las imágenes `sense/*` |
| `ASPNETCORE_ENVIRONMENT` | `Development` | Entorno de backend y ai-agent |
| `FRONTEND_PORT` | `3000` | Puerto del frontend en el anfitrión |
| `BACKEND_PORT` | `5000` | Puerto del backend en el anfitrión |
| `AI_AGENT_PORT` | `5001` | Puerto local del ai-agent |
| `OLLAMA_PORT` | `11434` | Puerto local de Ollama |
| `POSTGRES_PORT` | `5432` | Puerto local de PostgreSQL |
| `POSTGRES_IMAGE_TAG` | `17-alpine` | Versión de la imagen de PostgreSQL |
| `POSTGRES_DB` | `sense` | Nombre de la base de datos |
| `POSTGRES_USER` | `sense` | Usuario de la base de datos |
| `POSTGRES_PASSWORD` | `cambiar_esta_clave` | **Obligatoria.** Contraseña de la base de datos |
| `OLLAMA_IMAGE_TAG` | `latest` | Versión de la imagen de Ollama |
| `OLLAMA_MODEL` | `deepseek-r1:1.5b` | Modelo que usa el ai-agent |
| `OLLAMA_KEEP_ALIVE` | `5m` | Tiempo que el modelo queda en memoria |
| `ConnectionStrings__Default` | `Host=localhost;…` | Solo para ejecutar el backend con `dotnet run` fuera de Docker |

Variables que Compose entrega a los servicios .NET (formato `Seccion__Clave`,
que ASP.NET Core lee como `Seccion:Clave` en `IConfiguration`):

| Servicio | Variable | Valor |
|---|---|---|
| `backend` | `ConnectionStrings__Default` | `Host=database;Port=5432;Database=…;Username=…;Password=…` (la lee `GetConnectionString("Default")` de SENSE-06) |
| `backend` | `AiAgent__BaseUrl` | `http://ai-agent:8080` |
| `backend` | `Cors__AllowedOrigins` | `http://localhost:${FRONTEND_PORT}` |
| `ai-agent` | `Ollama__BaseUrl` | `http://ollama:11434` |
| `ai-agent` | `Ollama__Model` | `${OLLAMA_MODEL}` |
| `ai-agent` | `Backend__BaseUrl` | `http://backend:8080` |
| ambos | `ASPNETCORE_HTTP_PORTS` | `8080` |

**Seguridad:** el repositorio solo contiene valores de ejemplo. Si
`POSTGRES_PASSWORD` no está definida, `docker compose` se detiene con un error
en lugar de usar una contraseña por defecto.

## 4. Uso

```bash
cp .env.example .env                 # y cambiar POSTGRES_PASSWORD
docker compose config -q             # validar
docker compose up -d --build         # frontend, database, ollama
docker compose ps                    # estado y healthchecks
docker compose exec ollama ollama pull deepseek-r1:1.5b   # descargar el modelo (una vez)

# Cuando existan los Dockerfiles de backend y ai-agent:
docker compose --profile backend --profile ai-agent up -d --build

docker compose logs -f <servicio>    # ver logs
docker compose down                  # detener (conserva volúmenes)
docker compose down -v               # detener y BORRAR datos de volúmenes
```

Acceso: frontend en <http://localhost:3000>, backend en <http://localhost:5000>.

## 5. Validación y evidencia

### Validación de configuración (ejecutar antes del PR)

| Prueba | Comando | Resultado esperado |
|---|---|---|
| Sin `.env` | `docker compose config -q` | Falla con `required variable POSTGRES_PASSWORD is missing a value` (esperado) |
| Servicios por defecto | `docker compose config -q` | OK — `frontend`, `database`, `ollama` |
| Todos los perfiles | `docker compose --profile "*" config -q` | OK — los 5 servicios |

El workflow de CI (SENSE-08) repite estas validaciones en cada push y PR, construye
el frontend y arranca `frontend` + `database` como prueba de humo.

### Pruebas de ejecución (a completar por el equipo)

Registrar aquí la salida o capturas de:

- [ ] `docker compose build frontend`
- [ ] `docker compose up -d` y `docker compose ps` con `frontend`, `database` y `ollama` en estado *healthy*
- [ ] Frontend accesible en `http://localhost:3000`
- [ ] Comunicación interna: `docker compose exec frontend wget -qO- http://ollama:11434` → `Ollama is running`
- [ ] Comunicación con la base de datos: `docker compose exec database psql -U sense -d sense -c "select 1"`

## 6. Pendientes conocidos

| Pendiente | Responsable | Acción |
|---|---|---|
| `backend/Dockerfile` y proyecto ASP.NET Core | Backend | Crear Dockerfile (SDK → `aspnet` runtime, puerto 8080) y quitar `profiles` |
| `ai-agent/Dockerfile` y proyecto | AI Agent | Igual que el backend |
| Endpoints `/health` | Backend / AI Agent | Añadir healthchecks en Compose cuando existan |
| Proxy `/api` y fallback SPA en Nginx | Frontend | Opcional: `nginx.conf` propio en `frontend/` |
