# RFC-018: Evidencias de pruebas e informe final de gestión de configuración

| Campo | Valor |
|---|---|
| **ID** | RFC-018 |
| **Estado** | En implementación |
| **Tipo** | Documentación · Proceso |
| **Prioridad** | Alta |
| **Tamaño estimado** | M |
| **Requisito que cubre** | Entrega 1: #7 Evidencia del pipeline · Entrega 2: #5 Evidencias de pruebas, #7 Informe final de SCM |
| **Solicitante** | Equipo SENSE |
| **Responsable** | Tomas |
| **Revisor** | Elian|
| **Fecha** | 2026-12-05 |
| **Fecha objetivo** | 2026-12-11 |
| **Issue de implementación** | SENSE-56 (#56) |
| **Rama** | `docs/SENSE-56-informe-scm` → `develop` |
| **Depende de** | Todas las RFC (recoge su evidencia); RFC-009 para el índice |
| **Línea base afectada** | BL-002 (v1.0.0) |

## Motivo
Cada RFC deja evidencia en `docs/evidencias/`, pero falta organizarla y presentar un
informe que demuestre que el proyecto aplicó gestión de configuración: identificación,
control de cambios, registro del estado y auditoría.

## Alcance
Incluido:
- **Estructura de evidencias** con un índice en `docs/evidencias/README.md`:
  `ci/`, `pruebas/`, `docker/`, `release/`, `scm/`. Cada captura se nombra con la RFC y la
  fecha (por ejemplo, `RFC-012_venta-registrada_2026-12-09.png`).
- **Reporte de pruebas** (`docs/evidencias/reporte-pruebas.md`):
  - Resumen de las pruebas automatizadas de la versión final: cantidad, resultado, cobertura y enlace al run.
  - Pruebas manuales: una tabla con cada criterio de aceptación del MVP (`docs/alcance-mvp.md` §6),
    los pasos, el resultado esperado, el resultado obtenido y la captura.
- **Script de auditoría de trazabilidad** (`scripts/auditoria-trazabilidad.sh`): usa `gh` para
  listar los PR integrados en `develop` y `main` y marcar los que no citan una RFC ni cierran un Issue.
- **Informe final** (`docs/informe-final-scm.md`):
  1. Introducción y alcance del proyecto.
  2. Identificación de la configuración: elementos de configuración, convención de nombres y estructura del repositorio.
  3. Control de cambios: proceso RFC → Issue → rama → PR → CI → merge, y tabla de todas las RFC con su estado.
  4. Registro del estado: líneas base, versiones y CHANGELOG.
  5. Auditoría: funcional (v1.0.0 contra los criterios del MVP), física (contenido de la etiqueta
     contra BL-002) y de trazabilidad (resultado del script).
  6. Herramientas: Git, GitHub, Issues, Projects, Actions, Docker y Compose.
  7. Métricas: número de RFC, PR, commits, ejecuciones del CI (verdes y rojas) y tiempo medio de revisión.
  8. Problemas encontrados y cómo se resolvieron (por ejemplo, el conflicto en `.env.example`
     y el `empty compose file` del CI).
  9. Lecciones aprendidas y conclusiones.
- Exportar el informe a PDF si la entrega lo exige.

Fuera de alcance:
- La presentación (RFC-019).

## Elementos de configuración afectados
| Elemento | Ruta | Acción |
|---|---|---|
| Índice de evidencias | `docs/evidencias/README.md` | Nuevo |
| Reporte de pruebas | `docs/evidencias/reporte-pruebas.md` | Nuevo |
| Script de auditoría | `scripts/auditoria-trazabilidad.sh` | Nuevo |
| Informe final | `docs/informe-final-scm.md` | Nuevo |

## Impacto
Es el documento que evalúa la asignatura. Depende de que cada RFC haya guardado su evidencia y completado su tabla de trazabilidad.

## Riesgos
| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| Evidencia perdida porque no se capturó a tiempo | Alta | Alta | Regla: un PR no se aprueba si su RFC pide evidencia y no la incluye |
| La auditoría encuentra PR sin RFC | Media | Media | Ejecutar el script a mitad de semana y regularizar con RFC retroactivas (como RFC-005) |

## Plan de implementación
1. Crear la estructura de `docs/evidencias/` al inicio de la semana para que todos guarden ahí.
2. Escribir el script de auditoría y ejecutarlo a mitad de semana.
3. Redactar el informe en paralelo; cerrar métricas y auditoría sobre `v1.0.0-rc.1`.
4. Abrir el PR con `Closes #XX` y `RFC-018` antes del congelamiento final.

## Reversión
Revertir el PR.

## Notas de implementación
### PR 1: estructura, reporte, auditoría y borrador del informe (2026-12-10)
| Punto del alcance | Resultado |
|---|---|
| Índice de evidencias | `docs/evidencias/README.md`: estructura, convención de nombres y estado de la evidencia de cada RFC |
| Reporte de pruebas | `docs/evidencias/reporte-pruebas.md`: 180 pruebas automatizadas superadas sobre `e057196` (cobertura del backend 74 %), fallos del CI y los 7 criterios del MVP con pasos, resultado y captura |
| Script de auditoría | `scripts/auditoria-trazabilidad.sh`: con `gh` o con un TSV; salida en `docs/evidencias/scm/auditoria-trazabilidad_2026-12-10.txt` |
| Informe final | `docs/informe-final-scm.md`: las 9 secciones en borrador, con datos al 2026-12-10 |

Decisiones tomadas durante la implementación:
- **El script acepta un TSV** además de `gh`, para poder auditar sin sesión de GitHub CLI.
  Se agregó `.gitattributes` para que los `.sh` conserven los finales de línea LF en Windows.
- **Un PR enlaza un Issue** si usa `Closes/Fixes/Resolves/Refs #N` o la forma `Issue: SENSE-XX (#N)`
  que usaron varios PR.
- **Nueva evidencia del dashboard con datos:** la de RFC-013 se tomó con un negocio vacío, así que
  no demostraba el criterio "el dashboard muestra información registrada". Se repitió con datos de
  prueba (ver la nota 1 del reporte de pruebas).
- **`CONTRIBUTING.md` §3:** las ramas se crean con `--no-track`, lección de RFC-017.

Hallazgos que deben resolver otras RFC (detalle en el informe, anexo):
- RFC-003, 004, 007 y 016 no tienen actualizado su estado o su trazabilidad. RFC-013 y RFC-015
  se completaron en `develop` (`a9a32b9`).
- RFC-015 se validó con el modelo real (`pruebas/RFC-015-validacion.md`), pero faltan las capturas
  de la interfaz. RFC-007 no tiene sus capturas.
- Seis commits de RFC-013 y RFC-015 entraron directamente en `develop`, sin PR (registrado en el informe, sección 5.3).
- PR #24 sin RFC (justificado en el informe).

### PR 2: auditoría final sobre v1.0.0-rc.1 (2026-12-11)
| Punto del alcance | Resultado |
|---|---|
| Auditoría física | `v1.0.0-rc.1` (`af48efc`): 221 archivos, sin artefactos ni secretos, igual a `release/1.0.0`; lista en `docs/evidencias/scm/elementos-v1.0.0-rc.1.txt` |
| Auditoría de trazabilidad | 36 PR: 35 citan una RFC (excepción justificada: #24), 21 enlazan un Issue y 18 siguen la convención de ramas; salida en `docs/evidencias/scm/` |
| Auditoría funcional | 180 pruebas superadas sobre la candidata; 7 de 7 criterios del MVP con evidencia |
| Métricas | Calculadas sobre la candidata con git y la API de GitHub (informe, sección 7) |
| Informe final | `docs/informe-final-scm.md` cerrado y exportado a `docs/informe-final-scm.pdf` |
| Índice de RFC | Estado y PR de RFC-001, 003, 004, 007, 016, 018 y 019 corregidos según la auditoría |

Decisiones tomadas durante la implementación:
- **El script revisa también `release/*`**, porque las correcciones del congelamiento forman parte de la versión.
- **La auditoría se hace sobre la candidata y no sobre `v1.0.0`:** entre las dos solo entra este
  informe y el registro de la versión, que es documentación (se comprueba al publicar con
  `git diff --stat v1.0.0-rc.1 v1.0.0`).
- **El informe se exporta a PDF con Microsoft Edge** a partir del Markdown, para entregarlo sin depender de GitHub.

## Pruebas y criterios de aceptación
- [ ] Cada criterio de aceptación del MVP tiene una prueba manual con resultado y captura.
- [ ] El script de auditoría no encuentra PR integrados sin RFC (o el informe justifica cada excepción).
- [ ] El informe cubre las cuatro actividades de SCM y enlaza las evidencias.
- [ ] Todas las RFC del índice tienen su tabla de trazabilidad completa.

## Evidencia requerida
El propio informe y la salida del script de auditoría.

## Trazabilidad
| Elemento | Referencia |
|---|---|
| Issue | SENSE-56 (#56) |
| Pull Request | |
| Commit de merge | |
| Ejecución de CI | |
| Versión / etiqueta | |

## Aprobación
| Rol | Nombre | Decisión | Fecha |
|---|---|---|---|
| Solicitante | | | |
| Revisor | | | |
