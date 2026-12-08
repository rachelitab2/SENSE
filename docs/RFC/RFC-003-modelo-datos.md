# RFC-003: Modelo inicial de datos

| Campo | Valor |
|---|---|
| **ID** | RFC-003 (Issue #16) |
| **Estado** | Autorizada |
| **Solicitante / responsable** | Elian |
| **Fecha** | 2026-12-04 |
| **Issue de implementación** | SENSE-04 (#4) |
| **Rama** | `feature/database-model` → `develop` |

## Motivo
El backend necesita un modelo de datos acordado antes de implementar operaciones.

## Alcance
Incluido: diagrama entidad-relación, documento del modelo y script SQL inicial.
Fuera de alcance: migraciones, datos de prueba, documentos del negocio y movimientos de inventario.

## Impacto
Define la estructura en `database/` que usarán el backend y Docker Compose.

## Riesgos
El modelo puede quedar corto al implementar el MVP; los cambios se harán con nuevas RFC.

## Reversión
Revertir el Pull Request. No hay datos en producción.

## Criterios de aceptación
- Entidades, relaciones, claves primarias y foráneas documentadas.
- El script se ejecuta sin errores en una base PostgreSQL vacía.

## Aprobación
| Rol | Nombre | Decisión | Fecha |
|---|---|---|---|
| Solicitante | Elian | Pendiente de confirmación | — |
| Revisor | Tomás | [Autorizada](https://github.com/rachelitab2/SENSE/issues/16#issuecomment-7416595959) | 2026-12-04 |
