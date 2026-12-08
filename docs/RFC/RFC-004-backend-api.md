# RFC-004: Proyecto base de la API ASP.NET Core

| Campo | Valor |
|---|---|
| **ID** | RFC-004 (Issue #17) |
| **Estado** | Autorizada |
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

## Aprobación
| Rol | Nombre | Decisión | Fecha |
|---|---|---|---|
| Solicitante | Elian | Pendiente de confirmación | — |
| Revisor | Tomás | [Autorizada](https://github.com/rachelitab2/SENSE/issues/17#issuecomment-7416581699) | 2026-12-04 |
