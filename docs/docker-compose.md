# Docker Compose — SENSE

| Campo | Valor |
|---|---|
| **Issues** | SENSE-07 (#7) · SENSE-11 (#13) |
| **RFC relacionado** | RFC-006 |
| **Ramas** | `feature/docker-compose` · `feature/SENSE-11-backend-dockerfile` |
| **Archivos** | `docker-compose.yml`, `.env.example`, `backend/Dockerfile`, `backend/.dockerignore`, este documento |

## 1. Servicios

| Servicio | Imagen / build | Puerto interno | Puerto en el anfitrión | Estado |
|---|---|---|---|---|
| `frontend` | build `./frontend` → `sense/frontend` (Nginx) | 80 | `FRONTEND_PORT` (3000) | Disponible |
| `backend` | build `./backend` → `sense/backend` (ASP.NET Core) | 8080 | `BACKEND_PORT` (5000) Disponible (`backend/Dockerfile`, SENSE-11) |
| `ai-agent` | build `./ai-agent` → `sense/ai-agent` (ASP.NET Core) | 8080 | `127.0.0.1:AI_AGENT_PORT` (5001) |
| `ollama` | `ollama/ollama:${OLLAMA_IMAGE_TAG}` | 11434 | `127.0.0.1:OLLAMA_PORT` (11434) | Disponible |
| `database` | `postgres:${POSTGRES_IMAGE_TAG}` | 5432 | `127.0.0.1:POSTGRES_PORT` (5432) | Disponible |

El servicio pendiente (`ai-agent`) está definido con el **perfil** `ai-agent`,
así `docker compose up` no falla mientras no exista su Dockerfile. Cuando esté
listo, se elimina la línea `profiles:` del servicio mediante su propio PR (RFC-015).
El backend ya no usa perfil desde SENSE-11.

### Dependencias

```
frontend ──(navegador)──> backend ──> database   (espera a que esté healthy)
                             ┆
                             ┆ (HTTP, solo al usar el asistente)
                             └┄┄┄┄┄> ai-agent ──> ollama (espera a que esté healthy)
```

- `backend` depende de `database` (`service_healthy`). No espera al `ai-agent`:
  lo llama por HTTP solo cuando se usa el asistente. Si hace falta esa
  dependencia, la agrega RFC-015.
- `ai-agent` depende de `ollama` (`service_healthy`).
- `frontend` no depende de otros contenedores: son archivos estáticos que el
  navegador usa para llamar al backend por `http://localhost:BACKEND_PORT`.

### Healthchecks

| Servicio | Comprobación |
|---|---|
| `frontend` | `wget --spider http://localhost/` |
| `ollama` | `ollama list` |
| `database` | `pg_isready -U $POSTGRES_USER -d $POSTGRES_DB` |
| `backend` | `curl --fail http://localhost:8080/api/health` (la imagen instala `curl` solo para esto) |
| `ai-agent` | `curl --fail --silent --show-error http://localhost:8080/health` |

## 2. Redes y persistencia

- **Red:** `sense-network` (bridge; el prefijo `sense` cambia con `COMPOSE_PROJECT_NAME`). Todos los servicios se comunican por su
  nombre de servicio (`database`, `ollama`, `ai-agent`, `backend`).
- **Volúmenes:**
  - `sense-postgres-data` (con otro `COMPOSE_PROJECT_NAME`, `<nombre>-postgres-data`) → `/var/lib/postgresql/data` (datos de PostgreSQL).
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
| `OLLAMA_MODEL` | `qwen2.5:3b` | Modelo que usa el ai-agent |
| `OLLAMA_TIMEOUT_SEGUNDOS` | `120` | Tiempo límite de consulta a Ollama (segundos) |
| `OLLAMA_KEEP_ALIVE` | `5m` | Tiempo que el modelo queda en memoria |
| `JWT_SECRET` | `cambiar_este_secreto_…` | **Obligatoria.** Secreto para firmar los tokens (mínimo 32 caracteres, RFC-010) |
| `JWT_ISSUER` | `sense-api` | Emisor de los tokens |
| `JWT_EXPIRA_HORAS` | `8` | Horas de validez del token |
| `ConnectionStrings__Default`, `Jwt__Secret` | `Host=localhost;…` | Solo para ejecutar el backend con `dotnet run` fuera de Docker |

Variables que Compose entrega a los servicios .NET (formato `Seccion__Clave`,
que ASP.NET Core lee como `Seccion:Clave` en `IConfiguration`):

| Servicio | Variable | Valor |
|---|---|---|
| `backend` | `ConnectionStrings__Default` | `Host=database;Port=5432;Database=…;Username=…;Password=…` (la lee `GetConnectionString("Default")` de SENSE-06) |
| `backend` | `Jwt__Secret`, `Jwt__Issuer`, `Jwt__ExpiraHoras` | `${JWT_SECRET}`, `${JWT_ISSUER}`, `${JWT_EXPIRA_HORAS}` (RFC-010) |
| `backend` | `AiAgent__BaseUrl` | `http://ai-agent:8080` |
| `backend` | `Cors__AllowedOrigins` | `http://localhost:${FRONTEND_PORT}` |
| `ai-agent` | `Ollama__BaseUrl` | `http://ollama:11434` |
| `ai-agent` | `Ollama__Model` | `${OLLAMA_MODEL}` |
| `ai-agent` | `Ollama__TimeoutSegundos` | `${OLLAMA_TIMEOUT_SEGUNDOS}` |
| ambos | `ASPNETCORE_HTTP_PORTS` | `8080` |

**Seguridad:** el repositorio solo contiene valores de ejemplo. Si
`POSTGRES_PASSWORD` o `JWT_SECRET` no están definidas, `docker compose` se detiene con
un error en lugar de usar un valor por defecto. Cambia ambos valores en tu `.env`.

## 4. Uso

```bash
cp .env.example .env                 # y cambiar POSTGRES_PASSWORD
docker compose config -q             # validar
docker compose up -d --build         # frontend, backend, database, ollama
docker compose ps                    # estado y healthchecks
docker compose exec ollama ollama pull qwen2.5:3b       # descargar el modelo (una vez)

curl http://localhost:5000/api/health/database          # backend conectado a PostgreSQL

# Todos los servicios (frontend, backend, ai-agent, database y ollama)
docker compose up -d --build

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
| Servicios por defecto | `docker compose config -q` | OK — `frontend`, `backend`, `database`, `ollama` |
| Todos los perfiles | `docker compose --profile "*" config -q` | OK — los 5 servicios |

El workflow de CI (SENSE-08) repite estas validaciones en cada push y PR, construye
las imágenes de frontend y backend, arranca `frontend` + `database` y comprueba que
`/api/health/database` del backend responda 200.

### Pruebas de ejecución (a completar por el equipo)

Guardar la salida o las capturas en `docs/evidencias/docker/` (RFC-006):

- [ ] `docker compose build frontend backend`
- [ ] `docker compose up -d` y `docker compose ps` con `frontend`, `backend`, `database` y `ollama` en estado *healthy*
- [ ] `curl http://localhost:5000/api/health/database` → `{"status":"ok"}` (200)
- [ ] Frontend accesible en `http://localhost:3000`
- [ ] Comunicación interna: `docker compose exec frontend wget -qO- http://ollama:11434` → `Ollama is running`
- [ ] Comunicación con la base de datos: `docker compose exec database psql -U sense -d sense -c "select 1"`

## 6. Pendientes conocidos

| Pendiente | Responsable | Acción |
|---|---|---|
| `ai-agent/Dockerfile` y proyecto | AI Agent (RFC-015) | Igual que el backend: SDK → `aspnet`, puerto 8080, quitar `profiles` |
| Healthcheck del `ai-agent` | AI Agent (RFC-015) | Añadirlo en Compose cuando exista su endpoint de salud |
| Proxy `/api` y fallback SPA en Nginx | Frontend | Opcional: `nginx.conf` propio en `frontend/` |
