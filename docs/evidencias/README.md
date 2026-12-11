# Evidencias — SENSE

RFC: RFC-018 · Informe que las usa: [`docs/informe-final-scm.md`](../informe-final-scm.md)

Cada RFC guarda aquí la evidencia que pide su sección "Evidencia requerida". Las capturas
nuevas se nombran `RFC-NNN_<descripcion>_<AAAA-MM-DD>.<ext>`; las anteriores a esta regla
conservan su nombre original.

## Estructura

| Carpeta o archivo | Contenido | RFC |
|---|---|---|
| [`reporte-pruebas.md`](reporte-pruebas.md) | Pruebas automatizadas y pruebas manuales de los criterios del MVP | RFC-018 |
| [`ci/`](ci/README.md) | Ejecuciones de GitHub Actions y protección de ramas | RFC-007 |
| [`pruebas/`](pruebas/README.md) | Resultados de las pruebas y capturas de cada funcionalidad | RFC-008, RFC-010 a RFC-015 |
| [`docker/`](docker/README.md) | Construcción de imágenes y arranque con Compose | RFC-006 |
| [`instalacion.md`](instalacion.md) | Prueba de instalación en limpio | RFC-016 |
| [`release/`](release/README.md) | Etiquetas, runs de `release.yml` y GitHub Releases | RFC-017 |
| [`scm/`](scm/) | Auditoría de trazabilidad y evidencias del proceso de SCM | RFC-009, RFC-018 |

## Evidencia por RFC

| RFC | Evidencia | Estado |
|---|---|---|
| RFC-005 / RFC-006 | [`docker/`](docker/README.md): build, `compose config`, `compose ps`, salud de la base de datos | ✅ |
| RFC-007 | [`ci/`](ci/README.md): run verde, run en un PR, fallo provocado y protección de ramas | ⏳ Pendiente: las cinco capturas |
| RFC-008 | [`pruebas/`](pruebas/README.md): CI correcto, fallo provocado y resumen de pruebas | ✅ |
| RFC-010 | [`pruebas/`](pruebas/README.md#evidencias-de-autenticación-rfc-010): registro, dashboard, contraseña incorrecta y vista móvil | ✅ |
| RFC-011 | [`pruebas/productos.png`](pruebas/productos.png) | ✅ |
| RFC-012 | [`pruebas/RFC-012_*`](pruebas/README.md): inventario antes y después, venta e historial | ✅ |
| RFC-013 | [`pruebas/RFC-013-validacion.md`](pruebas/RFC-013-validacion.md), [`RFC-013-dashboard.png`](pruebas/RFC-013-dashboard.png) (sin datos) y [dashboard con datos](pruebas/RFC-018_dashboard-con-datos-1_2026-12-10.jpg) | ✅ |
| RFC-014 | [`pruebas/importacion-correcta.jpg`](pruebas/importacion-correcta.jpg), [`importacion-errores.jpg`](pruebas/importacion-errores.jpg) | ✅ |
| RFC-015 | [`pruebas/RFC-015-validacion.md`](pruebas/RFC-015-validacion.md): 7 consultas al modelo real | 🟡 Faltan las capturas desde `/asistente` (con RFC-019) |
| RFC-016 | [`instalacion.md`](instalacion.md) | 🟡 Realizada con asistencia; falta una validación independiente |
| RFC-017 | [`release/`](release/README.md): `v0.2.0`, `v0.3.0` y `v1.0.0-rc.1` con sus runs | 🟡 Falta `v1.0.0` |
| RFC-018 | [`reporte-pruebas.md`](reporte-pruebas.md), auditorías de trazabilidad del [2026-12-10](scm/auditoria-trazabilidad_2026-12-10.txt) y del [2026-12-11](scm/auditoria-trazabilidad_2026-12-11_v1.0.0-rc.1.txt), [elementos de `v1.0.0-rc.1`](scm/elementos-v1.0.0-rc.1.txt) | ✅ |
| RFC-019 | [`demo.md`](demo.md) y [dashboard con los datos de demo](pruebas/RFC-019_dashboard-datos-demo-1_2026-12-11.jpg) | 🟡 Falta el ensayo general |
