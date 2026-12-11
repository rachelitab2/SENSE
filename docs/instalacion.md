# Instalación y ejecución de SENSE

Guía paso a paso para levantar SENSE en un equipo nuevo. Está escrita para que cualquier
persona pueda seguirla sin ayuda del equipo (RFC-016).

## 1. Requisitos

| Herramienta | Para qué | ¿Obligatoria? |
|---|---|---|
| [Git](https://git-scm.com/) | Clonar el repositorio | Sí |
| [Docker Desktop](https://www.docker.com/products/docker-desktop/) | Levantar todos los servicios con un comando | Sí (instalación con Docker) |
| [.NET 10 SDK](https://dotnet.microsoft.com/download) | Ejecutar o probar el backend sin Docker | Solo para ejecución sin Docker |
| [Node.js 24](https://nodejs.org/) y npm | Ejecutar o probar el frontend sin Docker | Solo para ejecución sin Docker |

Recursos recomendados: 8 GB de RAM libres si se usa el modelo de IA y unos 5 GB de disco
(imágenes de Docker y modelo de Ollama).

## 2. Instalación con Docker Compose (recomendada)

### Paso 1: clonar el repositorio

```bash
git clone https://github.com/rachelitab2/SENSE.git
cd SENSE
```

### Paso 2: crear el archivo `.env`

El archivo `.env` guarda las contraseñas y los puertos. No se sube a Git.

```bash
cp .env.example .env          # en PowerShell: Copy-Item .env.example .env
```

Abre `.env` y cambia, como mínimo, los valores de ejemplo de `POSTGRES_PASSWORD` (contraseña
de la base de datos) y `JWT_SECRET` (secreto que firma los tokens de inicio de sesión, de al
menos 32 caracteres; puedes generar uno con `openssl rand -base64 48`). El detalle de cada
variable está en [`configuracion.md`](configuracion.md).

### Paso 3: validar la configuración

```bash
docker compose config -q
```

Si no imprime nada, la configuración es correcta. Si imprime un error, consulta la sección
[Solución de problemas](#5-solución-de-problemas).

### Paso 4: construir y arrancar

```bash
docker compose up -d --build
```

Levanta el frontend, el backend, la base de datos, el `ai-agent` y Ollama. La primera vez tarda
varios minutos porque descarga imágenes (la de Ollama es grande) y compila el frontend y los
servicios .NET. Cuando termine, comprueba que los servicios estén sanos (`healthy`):

```bash
docker compose ps
```

### Paso 5: descargar el modelo de IA (una sola vez)

El asistente usa Ollama con el modelo `qwen2.5:3b` (el que define `OLLAMA_MODEL`). El modelo no
viene incluido en la imagen:

```bash
docker compose exec ollama ollama pull qwen2.5:3b
```

El modelo queda guardado en el volumen `sense-ollama-data`, así que no hay que repetir este
paso al reiniciar los contenedores.

### Paso 6: abrir la aplicación

| Qué | Dirección |
|---|---|
| Aplicación web | http://localhost:3000 |
| API del backend | http://localhost:5000 |
| Salud de la API | http://localhost:5000/api/health |
| Salud de la base de datos | http://localhost:5000/api/health/database |
| Salud del `ai-agent` | http://localhost:5001/health |

Si cambiaste `FRONTEND_PORT`, `BACKEND_PORT` o `AI_AGENT_PORT` en `.env`, usa esos puertos. Por ejemplo, con
`FRONTEND_PORT=3100` la aplicación está en http://localhost:3100.

En la aplicación, pulsa **Registra tu negocio** y crea tu cuenta: eso crea el negocio y su
usuario propietario. Desde ahí puedes iniciar sesión cuando quieras.

### Si ya tienes otra copia de SENSE o los puertos están ocupados

Dos copias de SENSE en el mismo equipo **no pueden compartir** los puertos ni los datos. Para tener una segunda
copia en otra carpeta:

1. En su `.env`, descomenta `COMPOSE_PROJECT_NAME` y dale un nombre distinto, por ejemplo `COMPOSE_PROJECT_NAME=sense2`.
   Así la red y los volúmenes (base de datos y modelo de IA) se llaman `sense2-...` y no se mezclan con los de la otra copia.
2. En el mismo `.env`, cambia los puertos para que no choquen con la otra copia, por ejemplo:

   ```text
   FRONTEND_PORT=3100
   BACKEND_PORT=5100
   AI_AGENT_PORT=5101
   OLLAMA_PORT=11435
   POSTGRES_PORT=5433
   ```
3. Levanta con `docker compose up -d --build` y entra por el puerto que elegiste (`http://localhost:3100`).

Cada copia descarga su propio modelo de IA, porque el volumen es distinto. Para borrar solo una copia, usa
`docker compose down -v` dentro de **su** carpeta.

### Comandos útiles

```bash
docker compose logs -f backend     # ver los registros de un servicio
docker compose stop                # detener sin borrar nada
docker compose down                # quitar los contenedores (los datos se conservan)
docker compose down -v             # quitar contenedores Y datos (base de datos vacía)
```

## 3. Ejecución sin Docker (desarrollo)

Útil para programar con recarga en caliente. La base de datos sigue corriendo en Docker.

### Base de datos

```bash
docker compose up -d database
```

### Backend (puerto 5243)

En PowerShell, desde la carpeta `backend/`:

```powershell
$env:ConnectionStrings__Default = "Host=localhost;Port=5432;Database=sense;Username=sense;Password=<tu POSTGRES_PASSWORD>"
$env:Jwt__Secret = "<un secreto de al menos 32 caracteres>"
dotnet run --project Sense.Api --launch-profile http
```

Prueba: http://localhost:5243/api/health responde `200`. Sin `Jwt__Secret` la API arranca, pero
el registro y el inicio de sesión responden `503`.

### Frontend (puerto 5173)

Desde la carpeta `frontend/`:

```bash
npm ci
npm run dev
```

`npm run dev` envía las llamadas `/api` al backend en `http://localhost:5243` (puedes cambiarlo
con la variable `SENSE_API_URL`).

### Pruebas automatizadas

```bash
dotnet test backend/Sense.slnx      # requiere Docker encendido (PostgreSQL de pruebas)
cd frontend && npm test             # pruebas del frontend
```

Más detalle en [`pruebas.md`](pruebas.md).

## 4. Datos de demostración

La base de datos arranca vacía. Para probar SENSE con datos realistas, carga el negocio de
demostración (RFC-019): "Colmado La Esquina", con 30 productos, 60 días de ventas que terminan
hoy y 4 productos por debajo de su stock mínimo.

```bash
docker compose exec -T database psql -U sense -d sense -v ON_ERROR_STOP=1 < database/seed/datos_demo.sql
```

Después inicia sesión con:

| Correo | Contraseña |
|---|---|
| `demo@sense.test` | `SenseDemo2026!` |

Esta cuenta solo existe en los datos de demostración; no la uses en una instalación real.
El script se puede ejecutar otra vez para volver a dejar los datos como al principio: borra
solo el negocio de demostración, no los negocios que hayas registrado.

Para probar la importación están `docs/plantillas/productos-demo.csv` (correcto) y
`docs/plantillas/productos-demo-con-errores.csv` (con tres errores que SENSE debe rechazar).

## 5. Solución de problemas

| Síntoma | Causa probable | Solución |
|---|---|---|
| `empty compose file` o `docker-compose.yml` vacío | El archivo quedó vacío por un merge o una descarga incompleta | Restaurarlo con `git checkout -- docker-compose.yml` o volver a clonar el repositorio |
| `Definir POSTGRES_PASSWORD en .env` o `Definir JWT_SECRET en .env` | Falta el archivo `.env` o esa variable | Ejecutar `cp .env.example .env` y definir `POSTGRES_PASSWORD` y `JWT_SECRET` |
| `port is already allocated` o `address already in use` | Otro programa o otra copia de SENSE usa ese puerto | Cambiar `FRONTEND_PORT`, `BACKEND_PORT`, `AI_AGENT_PORT`, `OLLAMA_PORT` o `POSTGRES_PORT` en `.env` y repetir `docker compose up -d` (ver «Si ya tienes otra copia de SENSE») |
| Veo datos de otra copia de SENSE o `down -v` borró los datos de la otra copia | Las dos copias comparten la red y los volúmenes | Dar a cada copia su propio `COMPOSE_PROJECT_NAME` en `.env` (ver «Si ya tienes otra copia de SENSE») |
| La base de datos no tiene las tablas | El volumen ya existía y los scripts de `database/init` solo corren la primera vez | `docker compose down -v` y luego `docker compose up -d --build` (borra los datos) |
| `/api/health/database` responde `503` | Falta la cadena de conexión o PostgreSQL no está disponible | Revisar `POSTGRES_PASSWORD`, esperar a que `database` esté `healthy` y mirar `docker compose logs backend` |
| El registro o el inicio de sesión responden `503` | Falta `JWT_SECRET` o tiene menos de 32 caracteres | Definir un secreto válido en `.env` y ejecutar `docker compose up -d` |
| Al iniciar sesión aparece «Cargando tu sesión…» o te devuelve al inicio | El token caducó (duran 8 horas) o cambiaste `JWT_SECRET` | Volver a iniciar sesión |
| El asistente no responde o dice que el modelo no existe | El modelo de Ollama no está descargado | `docker compose exec ollama ollama pull qwen2.5:3b` |
| El backend no arranca tras cambiar la contraseña de PostgreSQL | La base de datos conserva la contraseña anterior en su volumen | `docker compose down -v` y volver a levantar (borra los datos) |
| `docker: command not found` o el demonio no responde | Docker Desktop no está abierto | Abrir Docker Desktop y esperar a que indique que está en ejecución |

## 6. Verificar que todo funciona

1. `docker compose ps` muestra `database`, `backend`, `frontend`, `ai-agent` y `ollama` en estado `healthy`.
2. http://localhost:5000/api/health/database responde `{"status":"ok"}`.
3. http://localhost:3000 carga la aplicación y permite registrar un negocio.
