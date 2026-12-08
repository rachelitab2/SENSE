# RFC-018: Evidencias de pruebas e informe final de gestión de configuración

| Campo | Valor |
|---|---|
| **ID** | RFC-018 |
| **Estado** | Propuesta |
| **Tipo** | Documentación · Proceso |
| **Prioridad** | Alta |
| **Tamaño estimado** | M |
| **Requisito que cubre** | Entrega 1: #7 Evidencia del pipeline · Entrega 2: #5 Evidencias de pruebas, #7 Informe final de SCM |
| **Solicitante** | Equipo SENSE |
| **Responsable** | Tomas |
| **Revisor** | Elian|
| **Fecha** | 2026-12-05 |
| **Fecha objetivo** | 2026-12-11 |
| **Issue de implementación** | _Por crear_ |
| **Rama** | `docs/SENSE-XX-informe-scm` → `develop` |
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
| Issue | |
| Pull Request | |
| Commit de merge | |
| Ejecución de CI | |
| Versión / etiqueta | |

## Aprobación
| Rol | Nombre | Decisión | Fecha |
|---|---|---|---|
| Solicitante | | | |
| Revisor | | | |
