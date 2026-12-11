# Integración continua con GitHub Actions — SENSE

| Campo | Valor |
|---|---|
| **Issue** | SENSE-08 (#8) |
| **RFC relacionado** | RFC-007 |
| **Responsable** | Tomás |
| **Ramas** | `feature/github-actions` (PR #22) · `feature/SENSE-08-ci` |
| **Workflow** | `.github/workflows/ci.yml` |

## 1. Cuándo se ejecuta

| Evento | Ramas |
|---|---|
| `push` | `main`, `develop`, `feature/**`, `release/**` |
| `pull_request` | hacia `main`, `develop` y `release/**` (congelamiento de la versión final, RFC-017) |
| `workflow_dispatch` | manual, desde la pestaña **Actions** |
| `workflow_call` | lo invoca `release.yml` al subir una etiqueta `v*` (RFC-017) |

- **Permisos:** `contents: read` (solo lectura del repositorio).
- **Concurrencia:** si se hace un nuevo push a la misma rama, la ejecución anterior se cancela.
- **Release:** `release.yml` reutiliza este workflow para validar cada versión antes de
  construir las imágenes y crear el GitHub Release (ver `docs/historial-versiones.md`).

## 2. Jobs

```
repositorio ──> docker
frontend        (en paralelo)
dotnet (backend, ai-agent)
```

`repositorio`, `frontend` y `dotnet` corren en paralelo en `ubuntu-latest`. `docker`
espera a `repositorio`: si la configuración está rota, no se gastan minutos construyendo imágenes.

### `repositorio` — Repositorio · conflictos y configuración

Comprobaciones rápidas (menos de 1 minuto) que evitan errores que ya ocurrieron en SENSE.

| Paso | Qué comprueba | Error que evita |
|---|---|---|
| Buscar marcadores de conflicto | Ninguna línea versionada empieza por `<<<<<<<`, `=======` o `>>>>>>>` (también con fin de línea CRLF) | El `=======` que quedó en `.env.example` tras el merge de SENSE-06 y SENSE-07 |
| Verificar archivos de configuración | `docker-compose.yml` y `.env.example` existen y no están vacíos; `docker-compose.yml` define `services:`; `.github/workflows` es una carpeta | El `empty compose file` del CI y el archivo `.github/workflows` de 1 byte |

Cada marcador encontrado aparece como anotación en el archivo y la línea exactos.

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

Hoy `backend` compila `backend/Sense.slnx`; `ai-agent` solo tiene README y queda con aviso.

> Si un componente tiene varios proyectos (API + pruebas), deben estar en su `.slnx`
> para que se compilen y prueben todos (RFC-008).

### `docker` — Docker Compose · validar, construir y arrancar

1. Copia `.env.example` a `.env` (solo valores de ejemplo, nunca secretos reales).
2. `docker compose config --quiet` (servicios por defecto) y con `--profile "*"` (los 5 servicios).
3. Construye la imagen de cada servicio que ya tenga Dockerfile (`frontend`, `backend`; `ai-agent` cuando exista).
4. Prueba de humo: `docker compose up --wait frontend database`, comprueba
   `http://localhost:3000` y ejecuta `select 1` en PostgreSQL (con el esquema de
   `database/init` aplicado al crear la base).
5. Arranca el backend con `--wait` (espera a su healthcheck `/api/health`) y comprueba que
   `GET /api/health/database` responda 200. Si no existe `backend/Dockerfile`, deja un aviso.
6. Muestra los logs y ejecuta `docker compose down --volumes` siempre, aunque falle un paso.

Ollama no se arranca en CI porque su imagen y los modelos son muy pesados; se valida su configuración en el paso 2.

## 3. Cómo ver los resultados

1. En GitHub, pestaña **Actions** → workflow **CI**.
2. Abrir la ejecución de la rama o del PR y revisar cada job y paso.
3. En los PR, los resultados aparecen en la sección **Checks**.
4. El artefacto `frontend-dist` se descarga desde el resumen de la ejecución.
5. El estado de `develop` se ve en la insignia del `README.md`.

## 4. Cómo leer un fallo

| Job / paso que falla | Causa habitual | Qué hacer |
|---|---|---|
| `repositorio` · marcadores de conflicto | Un merge se resolvió dejando `<<<<<<<`, `=======` o `>>>>>>>` | Abrir el archivo y la línea de la anotación, dejar una sola versión y hacer commit |
| `repositorio` · archivos de configuración | `docker-compose.yml` o `.env.example` vacíos, o `.github/workflows` convertido en archivo | Restaurarlos desde `develop` (`git checkout origin/develop -- <archivo>`) |
| `frontend` · Lint | Error de ESLint | Ejecutar `npm run lint` en `frontend/` y corregir |
| `frontend` · Instalar dependencias | `package-lock.json` desactualizado | `npm install` en local y versionar el `package-lock.json` |
| `dotnet` · Compilar / Pruebas | Error de compilación o prueba fallida | `dotnet build` / `dotnet test` sobre el `.slnx` del componente |
| `docker` · Validar | Variable sin valor o YAML inválido | `docker compose config` en local con `cp .env.example .env` |
| `docker` · Construir imágenes | Dockerfile roto o dependencia que no se descarga | `docker compose build <servicio>` en local; revisar el grupo del servicio en el log |
| `docker` · Arrancar / prueba de humo | Un contenedor no llega a *healthy* | Revisar el paso **Logs de los contenedores** |
| `docker` · cancelado o *skipped* | `repositorio` falló antes | Corregir primero `repositorio` |

Los pasos **Logs de los contenedores** y **Detener y limpiar** se ejecutan siempre; si el
fallo real está antes, también pueden marcarse en rojo. El error que hay que corregir es
el **primer** paso fallido.

## 5. Protección de ramas

Se activa **después** de que el CI pase en verde en `develop`, para no bloquear al equipo
con un pipeline roto. En GitHub: **Settings → Branches → Add branch ruleset** (o *Add rule*),
una regla para `main` y otra para `develop`:

- [x] *Require a pull request before merging* — 1 aprobación.
- [x] *Require status checks to pass* — marcar como obligatorios:
  - `Repositorio · conflictos y configuración`
  - `Frontend · lint y build`
  - `backend · restore, build y test`
  - `Docker Compose · validar, construir y arrancar`
- [x] *Require branches to be up to date before merging*.
- [x] *Block force pushes* y no permitir borrar la rama.

`ai-agent · restore, build y test` se agrega como obligatorio cuando exista su proyecto (RFC-015).
Captura de la regla: `docs/evidencias/ci/`.

## 6. Validación local antes del PR

| Prueba | Resultado |
|---|---|
| Sintaxis YAML de `ci.yml` | Válida |
| Versiones de las actions (`checkout@v7`, `setup-node@v7`, `upload-artifact@v7`, `setup-dotnet@v6`) | Existen en GitHub |
| `npm ci`, `npm run lint`, `npm run build` en `frontend/` | OK |
| Detección .NET en `backend/` | Detecta `backend/Sense.slnx`; restore, build y test OK |
| Detección .NET en `ai-agent/` (solo README) | `found=false` y aviso (esperado) |
| Script del job `repositorio` sobre `develop` antes de RFC-006 | Falla y marca `.env.example:40` (esperado) |
| Script del job `repositorio` sobre `main` | Falla: `docker-compose.yml` y `.env.example` vacíos (esperado hasta integrar `develop` en `main`) |
| Script del job `repositorio` con RFC-006 aplicada | Pasa |
| Expresión de marcadores con CRLF, `<<<<<<< HEAD`, líneas con sangría y 8 `=` | Detecta solo los dos primeros casos |

La validación definitiva es la ejecución del workflow en GitHub (sección 7).

## 7. Evidencia de ejecución en GitHub Actions

Capturas y enlaces en `docs/evidencias/ci/` (ver su `README.md`).

| Fecha | Evento / rama | Run | Resultado | Observaciones |
|---|---|---|---|---|
| | push `feature/github-actions` | | Fallido | `empty compose file`: `develop` aún no tenía SENSE-07 |
| | pull_request #22 → `develop` | | | |
| | push `feature/SENSE-08-ci` | | | |
| | commit de prueba con marcador de conflicto | | Fallido (esperado) | Se revierte en el commit siguiente |
| | push `develop` tras el merge | | | |

## 8. Problemas conocidos

| Problema | Estado / acción |
|---|---|
| `develop` sin SENSE-07 tenía `docker-compose.yml` vacío y el job `docker` fallaba | Resuelto: PR #21 integrado antes que el #22 |
| `.github/workflows` era un archivo, no una carpeta | Resuelto en el PR #22; el job `repositorio` lo vigila |
| Marcador `=======` en `.env.example` tras el merge | Corregido en RFC-006; el job `repositorio` lo detecta si se repite |
| `main` tiene `docker-compose.yml` y `.env.example` vacíos | El CI de `main` fallará en `repositorio` hasta integrar `develop` en `main` (RFC-017) |
| `frontend/Dockerfile` usa `node:25-alpine` (no LTS) y el CI usa Node 24 LTS | Proponer `node:24-alpine` en RFC-005 |
| El backend todavía no tiene proyecto de pruebas | `dotnet test` termina sin pruebas hasta RFC-008 |
