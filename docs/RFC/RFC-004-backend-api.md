# RFC-004: Proyecto base de la API ASP.NET Core

| Campo | Valor |
|---|---|
| **ID** | RFC-004 (Issue #17) |
| **Estado** | Implementada e integrada |
| **Solicitante / responsable** | Elian |
| **Fecha** | 2026-12-04 |
| **Issue de implementación** | SENSE-06 (#6) |
| **Rama** | `feature/backend-api` → `develop` |

## Motivo
El MVP necesita una API base sobre la que construir la lógica de negocio.

## Alcance
Incluido: proyecto ASP.NET Core (.NET 10), endpoint de prueba, conexión a PostgreSQL por
configuración externa, `.env.example` y documentación.
Fuera de alcance: autenticación, entidades, migraciones y Docker (SENSE-11).

## Impacto
Agrega código en `backend/` y una variable en `.env.example`.

## Riesgos
Se usa Npgsql sin ORM; elegir un ORM queda para una RFC posterior.

## Reversión
Revertir el Pull Request.

## Criterios de aceptación
- El proyecto compila y se ejecuta localmente.
- `GET /api/health` responde.
- La estructura está documentada.

## Trazabilidad
| Elemento | Referencia |
|---|---|
| Issue | RFC-004 (#17) · implementación SENSE-06 (#6) |
| Pull Request | #20 |
| Commit de merge | `88ab02179be6ad20f5d41a1fe5faa5d56f00b7c0` (integrado por Rachel el 2026-12-04) |
| Ejecución de CI | Sin ejecución de CI: el workflow se integró después (PR #22) |
| Versión / etiqueta | `v0.2.0` (`f82950d`) |

Desviación registrada: el PR #20 se integró sin una revisión formal registrada en GitHub; la autorización de Tomás consta en el Issue #17.

## Aprobación
| Rol | Nombre | Decisión | Fecha |
|---|---|---|---|
| Solicitante | Elian | [Solicitó la revisión](https://github.com/rachelitab2/SENSE/issues/17#issuecomment-7416360338) | 2026-12-04 |
| Revisor | Tomás | [Autorizada](https://github.com/rachelitab2/SENSE/issues/17#issuecomment-7416581699) | 2026-12-04 |
