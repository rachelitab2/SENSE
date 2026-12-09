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

Abre `.env` y cambia, como mínimo, los valores de ejemplo de las contraseñas
(`POSTGRES_PASSWORD`). El detalle de cada variable está en
[`configuracion.md`](configuracion.md).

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

La primera vez tarda varios minutos porque descarga imágenes y compila el frontend y el
backend. Cuando termine, comprueba que los servicios estén sanos (`healthy`):

```bash
docker compose ps
```

### Paso 5: descargar el modelo de IA (una sola vez)

El asistente usa Ollama con el modelo DeepSeek. El modelo no viene incluido en la imagen:

```bash
docker compose exec ollama ollama pull deepseek-r1:1.5b
```

El modelo queda guardado en el volumen `sense-ollama-data`, así que no hay que repetir este
paso al reiniciar los contenedores.

> El servicio `ai-agent` se activa con su propio perfil cuando esté disponible (RFC-015):
> `docker compose --profile ai-agent up -d --build`.

### Paso 6: abrir la aplicación

| Qué | Dirección |
|---|---|
| Aplicación web | http://localhost:3000 |
| API del backend | http://localhost:5000 |
| Salud de la API | http://localhost:5000/api/health |
| Salud de la base de datos | http://localhost:5000/api/health/database |

Si cambiaste `FRONTEND_PORT` o `BACKEND_PORT` en `.env`, usa esos puertos.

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
dotnet run --project Sense.Api --launch-profile http
```

Prueba: http://localhost:5243/api/health responde `200`.

### Frontend (puerto 5173)

Desde la carpeta `frontend/`:

```bash
npm ci
npm run dev
```

### Pruebas automatizadas

```bash
dotnet test backend/Sense.slnx      # requiere Docker encendido (PostgreSQL de pruebas)
cd frontend && npm test             # pruebas del frontend
```

Más detalle en [`pruebas.md`](pruebas.md).

## 4. Datos de demostración

Los datos de demostración (negocio, productos y ventas de ejemplo) se prepararán en el
RFC-019. Hasta entonces, la base de datos arranca vacía y se llena registrando un negocio
desde la aplicación.

## 5. Solución de problemas

| Síntoma | Causa probable | Solución |
|---|---|---|
| `empty compose file` o `docker-compose.yml` vacío | El archivo quedó vacío por un merge o una descarga incompleta | Restaurarlo con `git checkout -- docker-compose.yml` o volver a clonar el repositorio |
| `Definir POSTGRES_PASSWORD en .env` | Falta el archivo `.env` o la variable | Ejecutar `cp .env.example .env` y definir `POSTGRES_PASSWORD` |
| `port is already allocated` o `address already in use` | Otro programa usa ese puerto | Cambiar `FRONTEND_PORT`, `BACKEND_PORT` o `POSTGRES_PORT` en `.env` y repetir `docker compose up -d` |
| La base de datos no tiene las tablas | El volumen ya existía y los scripts de `database/init` solo corren la primera vez | `docker compose down -v` y luego `docker compose up -d --build` (borra los datos) |
| `/api/health/database` responde `503` | Falta la cadena de conexión o PostgreSQL no está disponible | Revisar `POSTGRES_PASSWORD`, esperar a que `database` esté `healthy` y mirar `docker compose logs backend` |
| El asistente no responde o dice que el modelo no existe | El modelo de Ollama no está descargado | `docker compose exec ollama ollama pull deepseek-r1:1.5b` |
| El backend no arranca tras cambiar la contraseña de PostgreSQL | La base de datos conserva la contraseña anterior en su volumen | `docker compose down -v` y volver a levantar (borra los datos) |
| `docker: command not found` o el demonio no responde | Docker Desktop no está abierto | Abrir Docker Desktop y esperar a que indique que está en ejecución |

## 6. Verificar que todo funciona

1. `docker compose ps` muestra `database`, `backend`, `frontend` y `ollama` en estado `healthy`.
2. http://localhost:5000/api/health/database responde `{"status":"ok"}`.
3. http://localhost:3000 carga la aplicación.
