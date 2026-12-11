# Historial de versiones — SENSE

RFC: RFC-017 · Política de versiones: `CONTRIBUTING.md`, sección 9 · Detalle de los
cambios: [`CHANGELOG.md`](../CHANGELOG.md)

Registro de las versiones etiquetadas del proyecto. Cada fila se completa al crear la
etiqueta y una vez generado su GitHub Release.

## Versiones publicadas

| Versión | Fecha | Commit | Rama | Línea base | RFC incluidas | Release |
|---|---|---|---|---|---|---|
| `v0.1.0` | 2026-11-28 | `0e5a483` (merge del PR #11) | `develop` | BL-001 | RFC-001 | [v0.1.0](https://github.com/rachelitab2/SENSE/releases/tag/v0.1.0) |
| `v0.2.0` | 2026-12-09 | `f82950d` | `develop` | — | RFC-002 a RFC-010; RFC-015 (PR 1); RFC-017 (PR 1) | [v0.2.0](https://github.com/rachelitab2/SENSE/releases/tag/v0.2.0) |
| `v0.3.0` | 2026-12-11 | `5657a10` (merge del PR #58) | `develop` | — | RFC-011 a RFC-015; RFC-016 (documentación); RFC-018 (PR 1) | [v0.3.0](https://github.com/rachelitab2/SENSE/releases/tag/v0.3.0) |
| `v1.0.0-rc.1` | 2026-12-11 | `af48efc` (merge del PR #62) | `release/1.0.0` | — | RFC-019 (PR 1); RFC-017 (registro de la candidata) | [v1.0.0-rc.1](https://github.com/rachelitab2/SENSE/releases/tag/v1.0.0-rc.1) |

## Versiones planificadas

| Versión | Contenido | Cuándo |
|---|---|---|
| `v1.0.0` | Versión final; establece BL-002 | Sobre el merge del PR `release/1.0.0` → `main` |

## Notas por versión

### v0.1.0
- Se etiqueta el merge del PR #11, que integró la línea base BL-001 en `develop` el
  2026-11-28. Ese commit forma parte de `main` desde el PR #22.
- El commit no contiene `release.yml`, así que el workflow no se ejecuta con esta
  etiqueta. Su GitHub Release se crea a mano con las notas de la sección `[0.1.0]` del
  `CHANGELOG.md`.
- Etiqueta creada el 2026-12-09.

### v0.2.0
- Primera versión publicada con `release.yml`; sirve de prueba del workflow (RFC-017,
  plan de implementación, paso 2). [Run](https://github.com/rachelitab2/SENSE/actions/runs/48450999333) en verde y Release creado por
  `github-actions` con `sense-frontend-dist-0.2.0.zip`.
- Se etiqueta `f82950d`, el último commit de RFC-017 (PR 1). Esos commits se integraron
  directamente en `develop`, sin Pull Request (desviación registrada en RFC-017).
- Además de la infraestructura (RFC-003 a RFC-009), incluye RFC-010 completa y el primer
  PR de RFC-015 (servicio AI Agent), integrados en `develop` antes de etiquetar.

### v0.3.0
- Se etiqueta el merge en `develop` del PR que agrega la sección `[0.3.0]` al `CHANGELOG.md`
  (RFC-017, PR 2), porque `release.yml` toma las notas del CHANGELOG del commit etiquetado.
- Además de las RFC funcionales incluye la documentación de RFC-016 y el primer PR de RFC-018,
  integrados en `develop` antes de etiquetar. Por eso la candidata `v1.0.0-rc.1` ya no se
  define por la documentación, sino por el congelamiento con los datos de demo (RFC-019).
- [Run de `release.yml`](https://github.com/rachelitab2/SENSE/actions/runs/48712376650) en verde (3 min 21 s) y
  Release creado por `github-actions` con `sense-frontend-dist-0.3.0.zip`.
- Contiene commits integrados sin Pull Request: el backend del dashboard y las correcciones del
  asistente (ver las notas de la versión en el `CHANGELOG.md`).

### v1.0.0-rc.1
- Se etiqueta `af48efc`, el merge del PR #62 en `release/1.0.0`. La rama se creó desde `develop`
  después de integrar RFC-019 (#61).
- [Run de `release.yml`](https://github.com/rachelitab2/SENSE/actions/runs/48717313129) en verde (3 min 13 s);
  el Release se publicó como *prerelease* con `sense-frontend-dist-1.0.0-rc.1.zip`.
- Las notas publicadas citan el PR #60 para RFC-019; ese PR se integró en `main` por error y el
  cambio entró en `develop` con el #61. El CHANGELOG está corregido.

## Cómo comprobar una versión

```bash
git checkout v0.2.0
cp .env.example .env    # y definir JWT_SECRET
docker compose up -d --build
```

Para comparar dos versiones: `git log v0.1.0..v0.2.0 --oneline` y `git diff v0.1.0 v0.2.0 --stat`.
