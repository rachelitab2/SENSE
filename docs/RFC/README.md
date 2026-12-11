# Índice de RFC — SENSE

Registro de todas las solicitudes de cambio del proyecto. Cada cambio integrado en
`develop` o `main` debe estar asociado a una RFC de esta lista. Al cerrar una RFC, su
responsable actualiza la fila correspondiente (estado, PR y versión).

Formato y campos: [Plantilla-rfc.md](Plantilla-rfc.md) · Convenciones: `CONTRIBUTING.md` (RFC-009).

## Registro

| RFC | Título | Tipo | Tamaño | Estado | Issue | PR | Versión |
|---|---|---|---|---|---|---|---|
| [RFC-001](RFC-001-inicializacion-proyecto.md) | Inicialización del proyecto | Proceso | — | Integrada | #10 | #9, #11 | v0.1.0 |
| RFC-002 | Propuesta no formalizada en el repositorio; retirada del registro activo | — | — | Retirada | — | — | — |
| [RFC-003](RFC-003-modelo-datos.md) | Modelo inicial de datos | Funcional | — | Integrada | #16 / SENSE-04 | #19 | v0.2.0 |
| [RFC-004](RFC-004-backend-api.md) | Proyecto base de la API | Funcional | — | Integrada | #17 / SENSE-06 | #20 | v0.2.0 |
| [RFC-005](RFC-005-frontend-base-dockerfile.md) | Frontend base y Dockerfile (regularización) | Regularización | S | Integrada | #12 / SENSE-10 | #25 | Pendiente |
| [RFC-006](RFC-006-contenedorizacion.md) | Contenedorización completa | Infraestructura | M | Integrada | SENSE-07, SENSE-11 | #21 (SENSE-07); sin PR identificado (SENSE-11) | v0.2.0 |
| [RFC-007](RFC-007-integracion-continua.md) | Integración continua (GitHub Actions) | Infraestructura | M | Integrada | #8 / SENSE-08 | #22, #23, #32 | v0.2.0 |
| [RFC-008](RFC-008-pruebas-automatizadas.md) | Pruebas automatizadas | Infraestructura | M | Integrada | #29 | #30 | Pendiente |
| [RFC-009](RFC-009-proceso-cambios-trazabilidad.md) | Proceso de cambios y trazabilidad | Proceso | S | Integrada | #26 | #27 | Pendiente |
| [RFC-010](RFC-010-autenticacion-usuarios-negocios.md) | Autenticación, usuarios y negocios | Funcional | L | Integrada | #34 | #35, #39 | v0.2.0 |
| [RFC-011](RFC-011-productos-inventario.md) | Productos, categorías e inventario | Funcional | L | Integrada | #36 | #41 | v0.3.0 |
| [RFC-012](RFC-012-ventas.md) | Registro e historial de ventas | Funcional | M | Integrada | #42 | #44 | v0.3.0 |
| [RFC-013](RFC-013-dashboard-reportes-alertas.md) | Dashboard, reportes y alertas | Funcional | M | Integrada | #50 | #51 | v0.3.0 |
| [RFC-014](RFC-014-importacion-csv-excel.md) | Importación CSV y Excel | Funcional | M | Integrada | #45 | #46 | v0.3.0 |
| [RFC-015](RFC-015-asistente-ia.md) | AI Agent y asistente inteligente | Funcional | L | Integrada | Sin issue (PRs #38, #53) | #38, #53 | v0.3.0 |
| [RFC-016](RFC-016-documentacion-instalacion.md) | Documentación técnica e instalación | Documentación | M | Integrada | #37 | #47, #52, #54, #55 | v1.0.0 |
| [RFC-017](RFC-017-versionado-release-v1.md) | Versionado, historial y release v1.0.0 | Proceso | M | En implementación | #40 | #43, #58 (PR 1 integrado sin PR) | v1.0.0 |
| [RFC-018](RFC-018-evidencias-informe-scm.md) | Evidencias e informe final de SCM | Documentación | M | En implementación | #56 | #57 | v1.0.0 |
| [RFC-019](RFC-019-presentacion-demo.md) | Datos de demo, presentación y demo | Documentación | M | En implementación | #59 | #61 (#60 en `main` por error) | v1.0.0 |

Tamaños: S ≤ 4 h · M ≈ 1 día · L = 2–3 días.

## Matriz de trazabilidad: requisito → RFC

### Entrega 1 (cierre)
| # | Requisito | RFC |
|---|---|---|
| 1 | Dockerfile para contenerizar la aplicación | 005 (frontend), 006 (backend), 015 (ai-agent) |
| 2 | Configuración de Docker Compose | 006 |
| 3 | Archivo de dependencias | 005, 006, 008; cada RFC funcional actualiza el suyo |
| 4 | Variables de entorno y configuración externa | 006 (corrección), 010 (JWT), 015 (Ollama) |
| 5 | Workflow de GitHub Actions | 007 |
| 6 | Automatización de pruebas o validaciones | 007 (validaciones), 008 (pruebas) |
| 7 | Evidencia de ejecución del pipeline | 007, 018 |
| 8 | PR y RFC | 009 y todas |

### Entrega 2 (final)
| # | Requisito | RFC |
|---|---|---|
| 1 | Versión final funcional | 010, 011, 012, 013, 014, 015 |
| 2 | Release etiquetado v1.0.0 | 017 |
| 3 | Documentación técnica completa | 016 |
| 4 | Instrucciones de instalación y ejecución | 016 |
| 5 | Evidencias de pruebas | 008, 018 |
| 6 | Historial de versiones | 017 |
| 7 | Informe final de gestión de configuración | 018 |
| 8 | Presentación y demostración | 019 |
| 9 | PR y RFC | 009 y todas |

### Criterios de aceptación del MVP → RFC
| Criterio (`docs/alcance-mvp.md` §6) | RFC |
|---|---|
| El usuario puede acceder a la plataforma | 010 |
| Se pueden registrar y consultar productos | 011 |
| Se pueden registrar ventas | 012 |
| Se puede incorporar información mediante los mecanismos previstos | 011 (manual), 014 (archivos) |
| El dashboard muestra información registrada | 013 |
| El asistente responde con información del negocio | 015 |
| Los componentes se ejecutan con Docker Compose | 006, 015 |

## Dependencias y orden sugerido

```
RFC-009 ─┬─> RFC-005 ─┐
         └─> RFC-006 ─┼─> RFC-007 ─> RFC-008 ─> RFC-010 ─┬─> RFC-011 ─┬─> RFC-012 ─> RFC-013 ─┐
                      │                                   │            └─> RFC-014              │
                      └──────────────> RFC-015 (PR 1: AI Agent) ──────── (PR 2: tras 013) ──────┤
                                                                                               v
                       RFC-016, RFC-018, RFC-019 (en paralelo, cierran al final) ─> RFC-017 (v1.0.0)
```

| Días (sugerencia) | Trabajo |
|---|---|
| Sáb 5 – Dom 6 | RFC-009, RFC-005, RFC-006. Cerrar BL-001 y crear `v0.1.0` (RFC-017, paso 1) |
| Lun 7 | RFC-007, RFC-008 → etiqueta `v0.2.0`. Inicio de RFC-010 y de RFC-015 (PR 1) |
| Mar 8 – Mié 10 | RFC-010 → RFC-011 → RFC-012 / RFC-014 → RFC-013 → RFC-015 (PR 2). Se empiezan RFC-016, 018 y 019 |
| Mié 10 | **Congelamiento de funcionalidades**: `release/1.0.0`, `v1.0.0-rc.1` |
| Jue 11 | Cierre de RFC-016, RFC-018, RFC-019; correcciones; ensayo general |
| Vie 12 | PR `release/1.0.0` → `main`, etiqueta `v1.0.0`, BL-002 establecida |

## Reglas de trazabilidad (resumen de RFC-009)
- Ningún cambio entra sin RFC autorizada. Un cambio que entró sin ella se regulariza con una RFC retroactiva (como RFC-005).
- Rama: `feature/SENSE-XX-descripcion`. Commit: `SENSE-XX: descripción (RFC-0YY)`.
- PR: título `[RFC-0YY] ...`, cuerpo con `Closes #XX`, revisado por alguien distinto del autor y con el CI en verde.
- Al cerrar una RFC: completar su tabla de Trazabilidad, actualizar este índice y el `CHANGELOG.md`.
- Responsable y revisor de una misma RFC deben ser personas distintas.
