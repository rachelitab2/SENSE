# Evidencias de versiones (RFC-017)

## Etiquetas

| Etiqueta | Commit | Fecha | Release |
|---|---|---|---|
| `v0.1.0` | `0e5a483` | 2026-12-09 | Pendiente de crear a mano (el commit no contiene `release.yml`) |
| `v0.2.0` | `f82950d` | 2026-12-09 | [SENSE v0.2.0](https://github.com/rachelitab2/SENSE/releases/tag/v0.2.0), creado por `release.yml` |
| `v0.3.0` | `5657a10` (merge del PR #58) | 2026-12-11 | [SENSE v0.3.0](https://github.com/rachelitab2/SENSE/releases/tag/v0.3.0), creado por `release.yml` |
| `v1.0.0-rc.1` | `af48efc` (merge del PR #62, en `release/1.0.0`) | 2026-12-11 | [SENSE v1.0.0-rc.1](https://github.com/rachelitab2/SENSE/releases/tag/v1.0.0-rc.1), *prerelease* creado por `release.yml` |

![Etiquetas v0.1.0 y v0.2.0 en GitHub](etiquetas.jpg)

## v0.2.0

[Run de `release.yml`](https://github.com/rachelitab2/SENSE/actions/runs/48450999333): en verde, 1 min 53 s.

| Job | Resultado |
|---|---|
| Preparar · etiqueta y notas | Correcto |
| Validar (`ci.yml`): repositorio, frontend, backend, ai-agent y Docker Compose | Correcto |
| Imágenes · construir con la versión (`sense/*:0.2.0`) | Correcto |
| Publicar · GitHub Release | Correcto |

![Run de release.yml con los cuatro jobs en verde](v0.2.0_run-release.jpg)

### Notas del Release (tomadas de `CHANGELOG.md`)

![Notas del Release v0.2.0](v0.2.0_notas.jpg)

### Archivos adjuntos

`sense-frontend-dist-0.2.0.zip` (86,5 KB), sha256 `3682b45f2be3737c7b03afff565cbf6b7fca3d73d1b48e4c6032f4d0f8cce8f8`.

![Archivos del Release v0.2.0](v0.2.0_assets.jpg)

## v0.3.0

[Run de `release.yml`](https://github.com/rachelitab2/SENSE/actions/runs/48712376650): en verde, 3 min 21 s
(2026-12-11 04:19 a 04:22 UTC), sobre `5657a10`.

| Job | Resultado |
|---|---|
| Preparar · etiqueta y notas | Correcto |
| Validar (`ci.yml`): repositorio, frontend, backend, ai-agent y Docker Compose | Correcto (5 jobs) |
| Imágenes · construir con la versión (`sense/*:0.3.0`) | Correcto |
| Publicar · GitHub Release | Correcto |

Archivo adjunto: `sense-frontend-dist-0.3.0.zip` (95,5 KB), sha256
`84a0269a0c3787b10c667f7fdd578793e5fa7c13aa3efd8c14f4ab67962d29a5`. Datos tomados de la API de GitHub.

## v1.0.0-rc.1

[Run de `release.yml`](https://github.com/rachelitab2/SENSE/actions/runs/48717313129): en verde, 3 min 13 s
(2026-12-11 04:59 a 05:02 UTC), sobre `af48efc`. Los cuatro jobs (preparar, validar con `ci.yml`,
imágenes `sense/*:1.0.0-rc.1` y publicar) terminaron correctamente; el Release quedó marcado como *prerelease*.

Archivo adjunto: `sense-frontend-dist-1.0.0-rc.1.zip` (95,5 KB), sha256
`4df2cdda2d3e9e0d5034a3a0f9fcd33e3a3ea06b4ee85c9442c9587ceef70a33`.

## Nota sobre v0.2.0

> Las notas publicadas citan el PR #41 para RFC-017. Ese número corresponde a otro PR
> (RFC-011); el CHANGELOG ya está corregido y las notas del Release se editaron a mano.
