# Configuración de SENSE

Todas las variables de entorno del proyecto. Se definen en el archivo `.env` de la raíz
(copia local de [`.env.example`](../.env.example), que Git ignora). **Nunca se suben
credenciales reales al repositorio.**

Convención de .NET: la variable `Seccion__Clave` (doble guion bajo) equivale a la clave
`Seccion:Clave` de `IConfiguration`.

## 1. Variables de `.env`

| Variable | Servicio | Valor por defecto | ¿Obligatoria? | Descripción |
|---|---|---|---|---|
| `SENSE_VERSION` | Todos | `dev` | No | Etiqueta de las imágenes construidas (`sense/<servicio>:<versión>`) |
| `ASPNETCORE_ENVIRONMENT` | backend, ai-agent | `Development` | No | Entorno de ASP.NET Core: `Development`, `Staging` o `Production` |
| `FRONTEND_PORT` | frontend | `3000` | No | Puerto del frontend en el equipo. También define el origen permitido por CORS |
| `BACKEND_PORT` | backend | `5000` | No | Puerto de la API en el equipo |
| `AI_AGENT_PORT` | ai-agent | `5001` | No | Puerto local (solo `127.0.0.1`) del ai-agent |
| `OLLAMA_PORT` | ollama | `11434` | No | Puerto local (solo `127.0.0.1`) de Ollama |
| `POSTGRES_PORT` | database | `5432` | No | Puerto local (solo `127.0.0.1`) de PostgreSQL |
| `POSTGRES_IMAGE_TAG` | database | `17-alpine` | No | Versión de la imagen de PostgreSQL |
| `POSTGRES_DB` | database, backend | `sense` | No | Nombre de la base de datos |
| `POSTGRES_USER` | database, backend | `sense` | No | Usuario de la base de datos |
| `POSTGRES_PASSWORD` | database, backend | — | **Sí** | Contraseña de la base de datos. Sin ella, `docker compose` se detiene con un error |
| `OLLAMA_IMAGE_TAG` | ollama | `latest` | No | Versión de la imagen de Ollama |
| `OLLAMA_MODEL` | ai-agent | `qwen2.5:3b` | No | Modelo de lenguaje que usa el asistente (hay que descargarlo con `ollama pull`) |
| `OLLAMA_TIMEOUT_SEGUNDOS` | ai-agent | `120` | No | Tiempo máximo de espera de una consulta al modelo |
| `OLLAMA_KEEP_ALIVE` | ollama | `5m` | No | Tiempo que el modelo permanece cargado en memoria tras una consulta |
| `JWT_SECRET` | backend | — | **Sí** | Secreto que firma los tokens de inicio de sesión: mínimo 32 caracteres. Sin él, `docker compose` se detiene con un error |
| `JWT_ISSUER` | backend | `sense-api` | No | Emisor que lleva el token |
| `JWT_EXPIRA_HORAS` | backend | `8` | No | Horas de validez del token de inicio de sesión |
| `ConnectionStrings__Default` | backend | — | Solo sin Docker | Cadena de conexión a PostgreSQL para `dotnet run`. Dentro de Compose se construye sola |
| `Jwt__Secret` | backend | — | Solo sin Docker | Secreto JWT para `dotnet run` (equivale a `JWT_SECRET`). Sin él, el registro y el inicio de sesión responden 503 |

## 2. Variables que Compose entrega a los servicios

No se escriben en `.env`: las arma `docker-compose.yml` a partir de las anteriores.

| Servicio | Variable | Valor |
|---|---|---|
| backend | `ConnectionStrings__Default` | `Host=database;Port=5432;Database=<POSTGRES_DB>;Username=<POSTGRES_USER>;Password=<POSTGRES_PASSWORD>` |
| backend | `Jwt__Secret` | Valor de `JWT_SECRET` |
| backend | `Jwt__Issuer` | Valor de `JWT_ISSUER` |
| backend | `Jwt__ExpiraHoras` | Valor de `JWT_EXPIRA_HORAS` |
| backend | `AiAgent__BaseUrl` | `http://ai-agent:8080` |
| backend | `Cors__AllowedOrigins` | `http://localhost:<FRONTEND_PORT>` |
| ai-agent | `Ollama__BaseUrl` | `http://ollama:11434` |
| ai-agent | `Ollama__Model` | Valor de `OLLAMA_MODEL` |
| ai-agent | `Ollama__TimeoutSegundos` | Valor de `OLLAMA_TIMEOUT_SEGUNDOS` |
| backend, ai-agent | `ASPNETCORE_HTTP_PORTS` | `8080` |

### Varias copias en el mismo equipo

| Variable | Valor por defecto | Para qué sirve |
|---|---|---|
| `COMPOSE_PROJECT_NAME` | `sense` (si no se define) | Nombre del proyecto de Compose. Da nombre a la red (`<nombre>-network`) y a los volúmenes (`<nombre>-postgres-data`, `<nombre>-ollama-data`). Ponle uno distinto a cada copia para que no compartan datos. Está comentada en `.env.example` |

## 3. Puertos del equipo

| Servicio | Puerto interno | Se publica en | Accesible desde |
|---|---|---|---|
| frontend | 80 | `FRONTEND_PORT` | Toda la red |
| backend | 8080 | `BACKEND_PORT` | Toda la red |
| ai-agent | 8080 | `127.0.0.1:AI_AGENT_PORT` | Solo el propio equipo |
| ollama | 11434 | `127.0.0.1:OLLAMA_PORT` | Solo el propio equipo |
| database | 5432 | `127.0.0.1:POSTGRES_PORT` | Solo el propio equipo |

## 4. Seguridad

- `.env` está en `.gitignore`. Si lo subes por error, cambia las contraseñas.
- Los valores de `.env.example` son solo de ejemplo: cámbialos en tu `.env`.
- Para más contexto sobre Compose, consulta [`docker-compose.md`](docker-compose.md).
