# Evidencias de versiones (RFC-017)

## Etiquetas

| Etiqueta | Commit | Fecha | Release |
|---|---|---|---|
| `v0.1.0` | `0e5a483` | 2026-12-09 | Pendiente de crear a mano (el commit no contiene `release.yml`) |
| `v0.2.0` | `f82950d` | 2026-12-09 | [SENSE v0.2.0](https://github.com/rachelitab2/SENSE/releases/tag/v0.2.0), creado por `release.yml` |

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

> Las notas publicadas citan el PR #41 para RFC-017. Ese número corresponde a otro PR
> (RFC-011); el CHANGELOG ya está corregido y las notas del Release se editaron a mano.
