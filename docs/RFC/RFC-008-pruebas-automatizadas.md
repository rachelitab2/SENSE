# RFC-008: Pruebas automatizadas del backend y del frontend

| Campo | Valor |
|---|---|
| **ID** | RFC-008 |
| **Estado** | Implementada e integrada |
| **Tipo** | Infraestructura |
| **Prioridad** | Alta |
| **Tamaño estimado** | M |
| **Requisito que cubre** | Entrega 1: #6 Automatización de pruebas · Entrega 2: #5 Evidencias de pruebas |
| **Solicitante** | Equipo SENSE |
| **Responsable** | Elian |
| **Revisor** | Tomas |
| **Fecha** | 2026-12-05 |
| **Fecha objetivo** | 2026-12-07 |
| **Issue de implementación** | #29 |
| **Rama** | `feature/SENSE-29-pruebas` → `develop` |
| **Depende de** | RFC-007 (CI) |
| **Línea base afectada** | BL-002 (v1.0.0) |

## Motivo
El CI ya ejecuta `dotnet test` y `npm test --if-present`, pero no hay pruebas. El backend
no tiene proyecto de pruebas y el frontend no tiene script `test`. Por eso el pipeline
pasa sin verificar nada. Esta RFC crea la infraestructura de pruebas. Las RFC funcionales
(010 a 015) agregan las pruebas de su propio módulo.

## Alcance
Incluido:
- Backend: proyecto `backend/Sense.Api.Tests` con xUnit y `Microsoft.AspNetCore.Mvc.Testing`
  (`WebApplicationFactory`), incluido en `Sense.slnx`.
- Agregar `public partial class Program {}` en `Program.cs` para poder probar la API.
- Primeras pruebas: `GET /api/health` responde 200 y `GET /api/health/database` responde 503
  si no hay cadena de conexión.
- Frontend: Vitest, `@testing-library/react` y `jsdom`; script `"test": "vitest run"` en
  `package.json`; una primera prueba que renderice `App`.
- CI: generar resultados (`dotnet test --logger trx` y el reporte de Vitest) y subirlos como artefacto.
- Cobertura con `coverlet.collector`, publicada como artefacto (informativa, sin umbral obligatorio).
- `docs/pruebas.md`: estrategia, cómo ejecutar las pruebas en local y la regla de que cada RFC funcional trae sus pruebas.

Fuera de alcance:
- Pruebas de cada módulo funcional (las trae cada RFC).
- Pruebas de extremo a extremo con navegador (Playwright). Se pueden proponer en otra RFC si sobra tiempo.

## Elementos de configuración afectados
| Elemento | Ruta | Acción |
|---|---|---|
| Proyecto de pruebas | `backend/Sense.Api.Tests/` | Nuevo |
| Solución | `backend/Sense.slnx` | Modificado |
| Arranque de la API | `backend/Sense.Api/Program.cs` | Modificado |
| Dependencias del frontend | `frontend/package.json`, `package-lock.json` | Modificado |
| Configuración de Vitest | `frontend/vite.config.js` | Modificado |
| Prueba inicial | `frontend/src/App.test.jsx` | Nuevo |
| Workflow | `.github/workflows/ci.yml` | Modificado (artefactos de pruebas) |
| Estrategia de pruebas | `docs/pruebas.md` | Nuevo |

## Impacto
El paso "Pruebas automatizadas" del CI empieza a verificar algo real. Las RFC 010 a 015
añaden sus pruebas sobre esta base.

## Riesgos
| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| Las pruebas que necesitan PostgreSQL fallan en el CI | Media | Media | Las unitarias no usan base de datos; la integración la cubre el job `docker` |
| Choque con RFC-007 al editar `ci.yml` | Media | Baja | Integrar RFC-007 primero |

## Plan de implementación
1. Crear la rama desde `develop` (después de RFC-007).
2. `dotnet new xunit -o backend/Sense.Api.Tests` y `dotnet sln backend/Sense.slnx add ...`.
3. Escribir las pruebas de salud.
4. `npm i -D vitest @testing-library/react @testing-library/jest-dom jsdom` y escribir la prueba de `App`.
5. Agregar la subida de artefactos en `ci.yml`.
6. Abrir el PR con `Closes #XX` y `RFC-008`.

## Reversión
Revertir el PR. El CI vuelve a omitir las pruebas.

## Pruebas y criterios de aceptación
- [x] `dotnet test backend/Sense.slnx` ejecuta al menos 2 pruebas y pasan.
- [x] `npm test` en `frontend/` ejecuta al menos 1 prueba y pasa.
- [x] El log del CI muestra las pruebas ejecutadas, no omitidas.
- [x] Una prueba rota a propósito hace fallar el CI (se documenta y se revierte).
- [x] Los resultados y la cobertura quedan como artefactos del run.

## Evidencia requerida
En `docs/evidencias/pruebas/`: captura del resumen de pruebas en el CI, enlace al
artefacto de resultados y captura del fallo provocado.

## Trazabilidad
| Elemento | Referencia |
|---|---|
| Issue | #29 |
| Pull Request | #30 |
| Commit de merge | `077cc58d443b457aa32dc84ac9832a3e92af84b1` |
| Ejecución de CI | 8/8 comprobaciones aprobadas en PR #30; [run en `develop`](https://github.com/rachelitab2/SENSE/actions/runs/48223122793) en verde |
| Versión / etiqueta | Pendiente; no existe etiqueta Git |

## Aprobación
| Rol | Nombre | Decisión | Fecha |
|---|---|---|---|
| Solicitante | | | |
| Revisor | Tomás | [Autorizada](https://github.com/rachelitab2/SENSE/issues/29#issuecomment-7539203521) | 2026-12-08 |
