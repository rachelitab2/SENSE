# Integración continua con GitHub Actions — SENSE

| Campo | Valor |
|---|---|
| **Issue** | SENSE-08 (#8) |
| **RFC relacionado** | RFC-006 |
| **Responsable** | Tomás |
| **Rama** | `feature/github-actions` |
| **Workflow** | `.github/workflows/ci.yml` |

## 1. Cuándo se ejecuta

| Evento | Ramas |
|---|---|
| `push` | `main`, `develop`, `feature/**` |
| `pull_request` | hacia `main` y `develop` |
| `workflow_dispatch` | manual, desde la pestaña **Actions** |

- **Permisos:** `contents: read` (solo lectura del repositorio).
- **Concurrencia:** si se hace un nuevo push a la misma rama, la ejecución anterior se cancela.

## 2. Jobs

Los tres jobs corren en paralelo en `ubuntu-latest`.

### `frontend` — Frontend · lint y build

| Paso | Comando |
|---|---|
| Node.js 24 con caché de npm | `actions/setup-node@v7` |
| Instalar dependencias | `npm ci` |
| Lint | `npm run lint` |
| Pruebas (si existen) | `npm test --if-present` |
| Compilar | `npm run build` |
| Artefacto | `frontend/dist` como `frontend-dist` (7 días) |

### `dotnet` — backend y ai-agent · restore, build y test

Se ejecuta una vez por componente (matriz `backend`, `ai-agent`).

1. Busca un `.sln`/`.slnx` (hasta 2 niveles) o, si no hay, el primer `.csproj` del componente.
2. Si **no** hay proyecto, deja un aviso (*notice*) y omite el resto: el job termina en verde.
3. Si lo hay: instala .NET 10 y ejecuta `dotnet restore`, `dotnet build -c Release` y `dotnet test`.

> Si un componente tiene varios proyectos (API + pruebas), conviene crear un
> archivo `.sln` en la carpeta del componente para que se compilen y prueben todos.

### `docker` — Docker Compose · validar, construir y arrancar

1. Copia `.env.example` a `.env` (solo valores de ejemplo, nunca secretos reales).
2. `docker compose config --quiet` (servicios por defecto) y con `--profile "*"` (los 5 servicios).
3. Construye la imagen de cada servicio que ya tenga Dockerfile (`frontend`, y `backend`/`ai-agent` cuando existan).
4. Prueba de humo: `docker compose up --wait frontend database`, comprueba
   `http://localhost:3000` y ejecuta `select 1` en PostgreSQL (con el esquema de
   `database/init` aplicado al crear la base).
5. Si existe `backend/Dockerfile` (SENSE-11), arranca el backend y espera hasta 60 s
   a que `GET /api/health/database` responda 200. Si no existe, deja un aviso.
6. Muestra los logs y ejecuta `docker compose down --volumes` siempre, aunque falle un paso.

Ollama no se arranca en CI porque su imagen y los modelos son muy pesados; se valida su configuración en el paso 2.

## 3. Cómo ver los resultados

1. En GitHub, pestaña **Actions** → workflow **CI**.
2. Abrir la ejecución de la rama o del PR y revisar cada job y paso.
3. En los PR, los resultados aparecen en la sección **Checks**.
4. El artefacto `frontend-dist` se descarga desde el resumen de la ejecución.

Recomendación: en **Settings → Branches**, exigir que los checks de CI pasen
antes de integrar un PR en `develop` y `main`.

## 4. Validación local antes del PR

| Prueba | Resultado |
|---|---|
| Sintaxis YAML de `ci.yml` | Válida |
| `npm ci`, `npm run lint`, `npm run build` en `frontend/` (código de `develop`) | OK |
| Detección .NET en `backend/` de `feature/backend-api` | Detecta `backend/Sense.slnx` |
| Detección .NET en `ai-agent/` (solo README) | `found=false` y aviso (esperado) |
| Versiones de las actions (`checkout@v7`, `setup-node@v7`, `upload-artifact@v7`, `setup-dotnet@v6`) | Existen en GitHub |

La validación definitiva es la ejecución del workflow en GitHub (sección 5).

## 5. Evidencia de ejecución en GitHub Actions (a completar)

| Fecha | Evento / rama | Run | Resultado | Observaciones |
|---|---|---|---|---|
| | push `feature/github-actions` | | | |
| | pull_request → `develop` | | | |

## 6. Problemas conocidos

| Problema | Acción |
|---|---|
| En `develop` sin SENSE-07, `docker-compose.yml` está vacío y el job `docker` falla | Integrar primero el PR de SENSE-07 (`feature/docker-compose`) |
| `.github/workflows` era un archivo, no una carpeta | Se reemplazó por la carpeta con `ci.yml` |
| `frontend/Dockerfile` usa `node:25-alpine` (versión no LTS) y el CI usa Node 24 LTS | Proponer `node:24-alpine` en el Dockerfile para igualar versiones |
| Backend y ai-agent sin proyecto .NET | El job los omite con aviso hasta que existan; el backend se compila cuando se integre SENSE-06 (`backend/Sense.slnx`) |
| El backend todavía no tiene proyecto de pruebas | `dotnet test` termina sin ejecutar pruebas hasta que se añada uno a `Sense.slnx` |
