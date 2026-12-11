# RFC-009: Proceso de cambios, Pull Requests y trazabilidad

| Campo | Valor |
|---|---|
| **ID** | RFC-009 |
| **Estado** | Implementada e integrada |
| **Tipo** | Proceso |
| **Prioridad** | Alta (se integra primero) |
| **Tamaño estimado** | S |
| **Requisito que cubre** | Entrega 1: #8 PR y RFC · Entrega 2: #8 PR y RFC, #7 Informe de SCM |
| **Solicitante** | Equipo SENSE |
| **Responsable** | Rachel |
| **Revisor** | Elian |
| **Fecha** | 2026-12-05 |
| **Fecha objetivo** | 2026-12-06 |
| **Issue de implementación** | #26 |
| **Rama** | `feature/SENSE-26-proceso-cambios` → `develop` |
| **Depende de** | — |
| **Línea base afectada** | BL-002 (v1.0.0) |

## Motivo
El proyecto exige que cada cambio tenga su RFC, pero el proceso no está escrito:
- `docs/RFC/Plantilla-rfc.md` está vacía.
- No hay plantilla de Pull Request ni de Issue.
- No hay convención escrita de ramas ni de commits.
- No hay un índice que relacione RFC, Issue, PR y versión.
- Hay huecos: no existen RFC-002 ni RFC-006, aunque se citan, y frontend y CI entraron sin RFC.
- La RFC-001 y BL-001 citan `docs/lineas-base.md`, pero el archivo se llama `lineas-base-001.md`.

## Alcance
Incluido:
- Completar `docs/RFC/Plantilla-rfc.md` con campos de trazabilidad.
- Crear `docs/RFC/README.md`: índice de RFC con estado, Issue, PR y versión, y la matriz requisito → RFC.
- Crear `.github/pull_request_template.md`: RFC asociada, `Closes #`, tipo de cambio, cómo se probó y checklist.
- Crear `.github/ISSUE_TEMPLATE/rfc.yml` y `.github/ISSUE_TEMPLATE/tarea.yml`.
- Crear `CONTRIBUTING.md` con las convenciones:
  - Ramas: `feature/SENSE-XX-descripcion`, `fix/SENSE-XX-descripcion`, `release/X.Y.Z`.
  - Commits: `SENSE-XX: descripción en imperativo (RFC-0YY)`.
  - Título del PR: `[RFC-0YY] Descripción`; el cuerpo incluye `Closes #XX`.
  - Integración: PR obligatorio hacia `develop` durante el desarrollo, 1 aprobación de alguien distinto del autor, CI en verde. Al finalizar el proyecto, integración de `develop` hacia `main` mediante merge commit (como pide BL-001).
  - Flujo de una RFC: Issue de RFC → autorización (comentario en el Issue, como en RFC-003 y RFC-004) → Issue de implementación → rama → PR → merge → completar la tabla de trazabilidad.
- Crear etiquetas en GitHub (`rfc`, `frontend`, `backend`, `ai-agent`, `database`, `infra`, `docs`) y un tablero de GitHub Projects.
- Resolver los huecos: registrar RFC-002 en el índice con su estado real (o como "Retirada" si nunca existió). Corregir el nombre `lineas-base.md` en RFC-001 y BL-001, o renombrar el archivo.
- Registrar la aprobación pendiente de RFC-001 y la firma del solicitante en RFC-003 y RFC-004.

Fuera de alcance:
- Cerrar la línea base BL-001 y crear tags (RFC-017).

## Elementos de configuración afectados
| Elemento | Ruta | Acción |
|---|---|---|
| Plantilla de RFC | `docs/RFC/Plantilla-rfc.md` | Modificado |
| Índice de RFC | `docs/RFC/README.md` | Nuevo |
| Plantilla de PR | `.github/pull_request_template.md` | Nuevo |
| Plantillas de Issue | `.github/ISSUE_TEMPLATE/` | Nuevo |
| Guía de contribución | `CONTRIBUTING.md` | Nuevo |
| RFC existentes | `docs/RFC/RFC-001…004` | Modificado (aprobaciones) |
| Línea base | `docs/lineas-base-001.md` | Modificado (nombre) |

## Impacto
Todas las RFC siguientes usan estas convenciones. Es la base del informe final de SCM
(RFC-018), que debe demostrar que cada cambio integrado tiene su RFC.

## Riesgos
| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| El equipo no sigue la convención de commits | Media | Media | La plantilla de PR la recuerda; el revisor la exige |
| El índice queda desactualizado | Alta | Media | Cada PR que cierra una RFC actualiza su fila en el índice |

## Plan de implementación
1. Crear la rama desde `develop`.
2. Agregar las plantillas, `CONTRIBUTING.md` y el índice.
3. Crear etiquetas y tablero en GitHub.
4. Abrir el PR con `Closes #XX` y `RFC-009`.

## Reversión
Revertir el PR. Las etiquetas y el tablero pueden quedarse.

## Pruebas y criterios de aceptación
- [ ] Al abrir un PR, GitHub muestra la plantilla automáticamente.
- [ ] Al crear un Issue, se puede elegir entre "RFC" y "Tarea".
- [ ] `docs/RFC/README.md` lista todas las RFC (001 a 019) con su estado.
- [ ] No hay referencias a archivos inexistentes en `docs/`.
- [ ] RFC-001 tiene la decisión registrada en su tabla de aprobación.

## Evidencia requerida
Captura de un PR creado con la plantilla y del tablero del proyecto, en `docs/evidencias/scm/`.

## Trazabilidad
| Elemento | Referencia |
|---|---|
| Issue | #26 |
| Pull Request | #27 |
| Commit de merge | `dfd933dbba111d00153d25b4b68d564a32e01e75` |
| Ejecución de CI | 8/8 comprobaciones aprobadas en PR #27 |
| Versión / etiqueta | Pendiente; no existe etiqueta Git |

## Aprobación
| Rol | Nombre | Decisión | Fecha |
|---|---|---|---|
| Solicitante | | | |
| Revisor | | | |
