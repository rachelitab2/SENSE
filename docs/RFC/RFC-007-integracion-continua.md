# RFC-007: Integración continua con GitHub Actions

| Campo | Valor |
|---|---|
| **ID** | RFC-007 |
| **Estado** | Propuesta |
| **Tipo** | Infraestructura |
| **Prioridad** | Alta |
| **Tamaño estimado** | M |
| **Requisito que cubre** | Entrega 1: #5 Workflow, #6 Validaciones, #7 Evidencia del pipeline |
| **Solicitante** | Equipo SENSE |
| **Responsable** | Tomas |
| **Revisor** | Rachel |
| **Fecha** | 2026-12-05 |
| **Fecha objetivo** | 2026-12-07 |
| **Issue de implementación** | SENSE-08 (#8) |
| **Rama** | `feature/SENSE-08-ci` → `develop` |
| **Depende de** | RFC-006 (para que el job `docker` pase) |
| **Línea base afectada** | BL-002 (v1.0.0) |

## Motivo
El workflow `ci.yml` (SENSE-08) existe, pero en `develop` la ruta `.github/workflows` es
un archivo de 1 byte y no una carpeta. La última ejecución falló con `empty compose file`
y no hay evidencia guardada. Su cabecera cita RFC-006, que trata de Docker; el CI necesita
una RFC propia.

## Alcance
Incluido:
- Borrar el archivo `.github/workflows` y crear la carpeta con `ci.yml`.
- Cambiar la referencia de la cabecera de `ci.yml` a RFC-007.
- Comprobar en GitHub Marketplace que existen las versiones de las acciones usadas
  (`checkout`, `setup-node`, `setup-dotnet`, `upload-artifact`) y ajustarlas si hace falta.
- Agregar un job `repositorio` que falle si hay marcadores de conflicto en archivos versionados
  (`git grep -nE '^(<<<<<<<|=======|>>>>>>>)( |$)'`), para que el error de `.env.example` no se repita.
- Agregar a ese job una verificación de que `docker-compose.yml` no esté vacío.
- Configurar la protección de las ramas `main` y `develop`: el CI es obligatorio para integrar.
- Escribir `docs/ci-github-actions.md`, que la cabecera ya cita: qué hace cada job, cuándo se ejecuta y cómo leer un fallo.
- Agregar en el `README.md` la insignia (badge) de estado del CI.
- Guardar la evidencia de ejecución.

Fuera de alcance:
- Pruebas unitarias nuevas (RFC-008).
- Workflow de release y publicación de imágenes (RFC-017).

## Elementos de configuración afectados
| Elemento | Ruta | Acción |
|---|---|---|
| Archivo erróneo | `.github/workflows` (archivo) | Eliminado |
| Workflow de CI | `.github/workflows/ci.yml` | Nuevo / Modificado |
| Documentación del CI | `docs/ci-github-actions.md` | Nuevo |
| README | `README.md` | Modificado (badge) |
| Evidencias | `docs/evidencias/ci/` | Nuevo |
| Reglas de rama | Configuración de GitHub | Modificado |

## Impacto
Todo PR hacia `develop` o `main` se valida automáticamente. Las RFC siguientes dependen
de este pipeline para demostrar sus criterios de aceptación.

## Riesgos
| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| Una versión de acción no existe y el CI falla en el primer paso | Media | Alta | Verificarlas antes del PR |
| La protección de ramas bloquea al equipo si el CI está roto | Media | Media | Activarla después de que el CI pase en verde en `develop` |
| El job `docker` tarda mucho | Baja | Baja | Ya tiene `timeout-minutes: 20` y `concurrency` |

## Plan de implementación
1. Crear la rama desde `develop` (después de integrar RFC-006).
2. `git rm .github/workflows` y agregar `.github/workflows/ci.yml`.
3. Agregar el job `repositorio` y corregir la cabecera.
4. Escribir `docs/ci-github-actions.md`.
5. Abrir el PR y comprobar que todos los jobs pasan.
6. Después del merge, activar la protección de ramas y guardar la evidencia.

## Reversión
Revertir el PR y desactivar la protección de ramas.

## Notas de implementación
| Punto del alcance | Resultado |
|---|---|
| Carpeta `.github/workflows` con `ci.yml` | Ya integrado en `develop` con el PR #22 (SENSE-08); el job `repositorio` comprueba que siga siendo una carpeta |
| Cabecera de `ci.yml` | Ahora cita RFC-007 |
| Versiones de las acciones | Verificadas: `checkout@v7`, `setup-node@v7`, `upload-artifact@v7` y `setup-dotnet@v6` existen |
| Job `repositorio` | Marcadores de conflicto (también con CRLF, con anotación en archivo y línea), `docker-compose.yml` y `.env.example` no vacíos, `services:` definido |
| Orden de los jobs | `docker` espera a `repositorio` (`needs`), así un fallo de configuración no deja errores en cascada |
| Prueba de humo del backend | Usa `--wait` con el healthcheck que agrega RFC-006 y luego `/api/health/database` |
| `docs/ci-github-actions.md` | Reescrito: jobs, cómo leer un fallo y pasos de la protección de ramas |
| Badge en `README.md` | Estado del CI en `develop` |
| Evidencia | Estructura y lista en `docs/evidencias/ci/README.md` |
| Protección de ramas | Se configura en GitHub tras el merge (pasos en `docs/ci-github-actions.md` §5) |

Validación local: el script del job `repositorio` falla sobre `develop` actual
(`.env.example:40`) y sobre `main` (archivos vacíos), y pasa con RFC-006 aplicada.
**Por eso esta RFC se integra después de RFC-006.** El CI de `main` seguirá en rojo hasta
integrar `develop` en `main`.

## Pruebas y criterios de aceptación
- [ ] El workflow se ejecuta en push a `develop` y en PR hacia `develop` y `main`.
- [ ] Los jobs `repositorio`, `frontend`, `dotnet (backend)` y `docker` pasan en verde.
- [ ] Un commit de prueba con un marcador de conflicto hace fallar el job `repositorio` (se documenta y se revierte).
- [ ] `main` y `develop` no aceptan merge si el CI falla.
- [x] `docs/ci-github-actions.md` existe y explica cada job.

## Evidencia requerida
En `docs/evidencias/ci/`:
- Captura y enlace de una ejecución verde en `develop`.
- Captura y enlace de una ejecución en un PR.
- Captura de la ejecución fallida provocada a propósito y de su corrección.
- Captura de la regla de protección de rama.

## Trazabilidad
| Elemento | Referencia |
|---|---|
| Issue | SENSE-08 (#8) |
| Pull Request | #22 (workflow inicial) · _pendiente_ (esta RFC) |
| Commit de merge | |
| Ejecución de CI | |
| Versión / etiqueta | |

## Aprobación
| Rol | Nombre | Decisión | Fecha |
|---|---|---|---|
| Solicitante | | | |
| Revisor | | | |
