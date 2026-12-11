# Evidencias del CI — RFC-007

Evidencia requerida por [RFC-007](../../RFC/RFC-007-integracion-continua.md). El detalle del
workflow está en [docs/ci-github-actions.md](../../ci-github-actions.md).

Nombre de cada captura: `RFC-007_<descripcion>_<AAAA-MM-DD>.png`.

| Evidencia | Archivo | Enlace al run | Estado |
|---|---|---|---|
| Ejecución verde en `develop` | `RFC-007_ci-verde-develop_<fecha>.png` | | Pendiente |
| Ejecución en un PR (sección *Checks*) | `RFC-007_ci-pr_<fecha>.png` | | Pendiente |
| Fallo provocado con un marcador de conflicto | `RFC-007_ci-fallo-conflicto_<fecha>.png` | | Pendiente |
| Ejecución corregida tras revertir el marcador | `RFC-007_ci-correccion_<fecha>.png` | | Pendiente |
| Regla de protección de `main` y `develop` | `RFC-007_proteccion-ramas_<fecha>.png` | — | Pendiente |

## Prueba del job `repositorio` (fallo provocado)

1. En la rama de la RFC, agregar al final de `.env.example` una línea que sea solo `=======`.
2. Commit `SENSE-08: prueba de detección de conflictos, se revierte (RFC-007)` y push.
3. Comprobar que `Repositorio · conflictos y configuración` falla con la anotación en
   `.env.example` y que el job `docker` no se ejecuta. Captura.
4. `git revert HEAD` y push. Comprobar que el CI vuelve a verde. Captura.
