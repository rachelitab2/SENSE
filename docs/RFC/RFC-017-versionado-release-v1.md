# RFC-017: Versionado, historial de versiones y release v1.0.0

| Campo | Valor |
|---|---|
| **ID** | RFC-017 |
| **Estado** | En implementación |
| **Tipo** | Proceso · Infraestructura |
| **Prioridad** | Alta |
| **Tamaño estimado** | M |
| **Requisito que cubre** | Entrega 2: #2 Release etiquetado v1.0.0, #6 Historial de versiones |
| **Solicitante** | Equipo SENSE |
| **Responsable** | Tomas |
| **Revisor** | Rachel |
| **Fecha** | 2026-12-05 |
| **Fecha objetivo** | 2026-12-11 (tags intermedias durante la semana) |
| **Issue de implementación** | SENSE-38 (#40) |
| **Rama** | `feature/SENSE-38-versionado` → `develop`; luego `release/1.0.0` → `main` |
| **Depende de** | RFC-007, RFC-009; para v1.0.0, todas las RFC 005 a 016 |
| **Línea base afectada** | BL-001 (v0.1.0) se cierra · BL-002 (v1.0.0) se establece |

## Motivo
La entrega final exige un release etiquetado `v1.0.0` y un historial de versiones. Hoy no
hay ninguna etiqueta. La línea base BL-001 (`v0.1.0`) sigue "Pendiente de aprobación" y no
hay CHANGELOG. Un historial con una sola etiqueta no demuestra gestión de versiones, así
que se proponen versiones intermedias.

## Alcance
Incluido:
- **Política de versiones** (SemVer), documentada en `CONTRIBUTING.md`.
- **Plan de etiquetas:**

  | Versión | Contenido | Cuándo |
  |---|---|---|
  | `v0.1.0` | BL-001: inicialización (RFC-001) | Cerrar ahora, sobre el commit aprobado en `main` |
  | `v0.2.0` | Infraestructura: RFC-003 a RFC-009 (modelo, API base, Docker, CI, pruebas, proceso) | Al integrar RFC-009 |
  | `v0.3.0` | Funcionalidad: RFC-010 a RFC-015 | Al integrar el MVP |
  | `v1.0.0-rc.1` | Candidata con la documentación (RFC-016) | Al congelar en `release/1.0.0` |
  | `v1.0.0` | Versión final, BL-002 | Tras aprobar el PR `release/1.0.0` → `main` |

- `CHANGELOG.md` en formato *Keep a Changelog*. Cada entrada cita su RFC y su PR.
- `docs/historial-versiones.md`: tabla con versión, fecha, commit, RFC incluidas y enlace al GitHub Release.
- `docs/lineas-base-001.md`: completar BL-001 y agregar BL-002 (v1.0.0) con sus elementos de configuración.
- Workflow `.github/workflows/release.yml`, que se dispara con tags `v*`:
  - Ejecuta las mismas validaciones del CI.
  - Construye las imágenes `frontend`, `backend` y `ai-agent`.
  - Opcional: publica las imágenes en GitHub Container Registry con la etiqueta de la versión.
  - Crea el GitHub Release con las notas del CHANGELOG y adjunta `frontend-dist`.
  - Permisos mínimos: `contents: write` (y `packages: write` si se publica).
- **Congelamiento:** rama `release/1.0.0` desde `develop`. Solo admite correcciones con su RFC
  o Issue. Se integra a `main` con merge commit, se etiqueta `v1.0.0` y se vuelve a integrar `main` en `develop`.
- `SENSE_VERSION=1.0.0` en la documentación de despliegue de la versión final.

Fuera de alcance:
- Despliegue en un servidor público.

## Elementos de configuración afectados
| Elemento | Ruta | Acción |
|---|---|---|
| Historial de cambios | `CHANGELOG.md` | Nuevo |
| Historial de versiones | `docs/historial-versiones.md` | Nuevo |
| Líneas base | `docs/lineas-base-001.md` | Modificado |
| Workflow de release | `.github/workflows/release.yml` | Nuevo |
| Convenciones | `CONTRIBUTING.md` | Modificado |
| Etiquetas Git | `v0.1.0` … `v1.0.0` | Nuevo |

## Impacto
Cierra formalmente el proyecto en una línea base aprobada. El informe de SCM (RFC-018)
usa este historial como registro del estado de la configuración.

## Riesgos
| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| Se cuelan cambios sin revisar después del congelamiento | Media | Alta | Protección de `release/*` igual que `main` |
| Se etiqueta un commit equivocado | Baja | Alta | Etiquetar solo el merge commit aprobado en `main`; nunca mover una etiqueta publicada (se crea una nueva versión de parche) |
| `v1.0.0` sale tarde por retrasos funcionales | Media | Alta | Fecha límite de congelamiento: 2026-12-10. Lo que no esté integrado queda fuera y se documenta |

## Plan de implementación
1. Al inicio de la semana: cerrar BL-001, crear `v0.1.0`, `CHANGELOG.md` y `historial-versiones.md`.
2. Crear `release.yml` y probarlo con `v0.2.0`.
3. Crear `v0.3.0` al integrar las RFC funcionales.
4. Crear `release/1.0.0`, etiquetar `v1.0.0-rc.1` y corregir lo que aparezca.
5. PR `release/1.0.0` → `main` y aprobarlo. Etiquetar `v1.0.0` y establecer BL-002.

## Reversión
Una etiqueta publicada no se borra. Si `v1.0.0` tiene un error, se corrige y se publica `v1.0.1` con su RFC.

## Notas de implementación
### PR 1: política, historial y workflow de release
| Punto del alcance | Resultado |
|---|---|
| Política de versiones | `CONTRIBUTING.md`, sección 9: SemVer, reglas de etiquetado y cómo crear una versión |
| `CHANGELOG.md` | Formato *Keep a Changelog*; secciones `[0.1.0]` y `[0.2.0]` con la RFC y el PR de cada cambio |
| `docs/historial-versiones.md` | Versiones publicadas y planificadas, con commit, RFC y enlace al Release |
| BL-001 | Completada en `docs/lineas-base-001.md` con el commit `0e5a483`; se registra la regularización del procedimiento. BL-002 queda planificada |
| `release.yml` | Con etiquetas `v*`: valida la etiqueta y extrae sus notas del CHANGELOG, reutiliza `ci.yml`, construye `sense/<servicio>:X.Y.Z` y crea el Release con `frontend-dist` |
| Cierre de RFC-010 | Estado, PR #35 y #39, commits de merge, CI y evidencias |

Decisiones tomadas durante la implementación:
- **`ci.yml` como workflow reutilizable** (`workflow_call`): el release ejecuta exactamente las
  mismas validaciones, sin duplicarlas.
- **Sin publicar imágenes en GitHub Container Registry**: era opcional. Así el workflow solo
  necesita `contents: write` en el job que crea el Release.
- **`v0.1.0` sobre el merge del PR #11** (`0e5a483`), que contiene BL-001. Ese commit no tiene
  `release.yml`, así que su Release se crea a mano con las notas del CHANGELOG.
- **`v0.2.0` sobre el último commit de este trabajo** (`f82950d`), para que la etiqueta incluya
  `release.yml` y sirva de prueba del workflow. Incluye además RFC-010 y el primer PR de RFC-015.

Desviación registrada: los 5 commits del PR 1 llegaron a `develop` sin Pull Request ni
revisión, porque la rama local seguía a `origin/develop`. El equipo decidió mantenerlos así;
el CI de ese push ([run](https://github.com/rachelitab2/SENSE/actions/runs/48419359051)) pasó en
verde. Las referencias a un PR que no existió se corrigieron al registrar `v0.2.0`.

Resultado de `v0.2.0` (2026-12-09): [run de `release.yml`](https://github.com/rachelitab2/SENSE/actions/runs/48450999333) en verde (validación,
imágenes y publicación, 1 min 53 s) y [Release](https://github.com/rachelitab2/SENSE/releases/tag/v0.2.0)
creado por `github-actions` con las notas del CHANGELOG y `sense-frontend-dist-0.2.0.zip`.
Evidencias en `docs/evidencias/release/`.

### PR 2: versión v0.3.0 (2026-12-11)
| Punto del alcance | Resultado |
|---|---|
| `CHANGELOG.md` | Sección `[0.3.0]`: RFC-011 a RFC-015, documentación (RFC-016), RFC-018 (PR 1) y correcciones del asistente |
| `docs/historial-versiones.md` | Fila de `v0.3.0` y nuevo contenido de `v1.0.0-rc.1` |
| Etiqueta `v0.3.0` | Sobre el merge de este PR en `develop`; el Release lo crea `release.yml` |

Decisiones tomadas durante la implementación:
- **`v0.3.0` incluye la documentación.** RFC-016 se integró antes que el MVP terminara; la
  candidata `v1.0.0-rc.1` pasa a ser el congelamiento con los datos de demo (RFC-019).
- **El orden final cambia:** `v0.3.0` → RFC-019 en `develop` → `release/1.0.0` y
  `v1.0.0-rc.1` → RFC-018 (PR 2) → `v1.0.0`. Así los datos de demo forman parte de BL-002.

Resultado de `v0.3.0` (2026-12-11): etiqueta sobre `5657a10` (merge del PR #58),
[run de `release.yml`](https://github.com/rachelitab2/SENSE/actions/runs/48712376650) en verde y
[Release](https://github.com/rachelitab2/SENSE/releases/tag/v0.3.0) con `sense-frontend-dist-0.3.0.zip`.

### PR 3: candidata v1.0.0-rc.1 (2026-12-11)
| Punto del alcance | Resultado |
|---|---|
| Congelamiento | Rama `release/1.0.0` creada desde `develop` tras integrar RFC-019 (#60) |
| `CHANGELOG.md` | Sección `[1.0.0-rc.1]` |
| Registro de `v0.3.0` | `historial-versiones.md` y `docs/evidencias/release/` |
| Etiqueta `v1.0.0-rc.1` | Sobre el merge de este PR en `release/1.0.0`; `release.yml` la publica como *prerelease* |
| `ci.yml` | También se ejecuta con push y PR en `release/**`: sin esto, las correcciones del congelamiento no pasaban por el CI |

Resultado de `v1.0.0-rc.1` (2026-12-11): etiqueta sobre `af48efc` (merge del PR #62),
[run de `release.yml`](https://github.com/rachelitab2/SENSE/actions/runs/48717313129) en verde y
[Release](https://github.com/rachelitab2/SENSE/releases/tag/v1.0.0-rc.1) publicado como *prerelease*.

### PR 4: versión final v1.0.0 (2026-12-11)
| Punto del alcance | Resultado |
|---|---|
| `CHANGELOG.md` | Sección `[1.0.0]`; corregida la referencia de RFC-019 en `[1.0.0-rc.1]` (#61) |
| `docs/historial-versiones.md` | `v1.0.0-rc.1` registrada; `v1.0.0` se etiqueta sobre el merge en `main` |
| BL-002 | Elementos, candidata auditada y estado del procedimiento en `docs/lineas-base-001.md` |
| Publicación | PR `release/1.0.0` → `main`, etiqueta `v1.0.0` y PR `main` → `develop` |

Desviación registrada: el PR #60 (RFC-019) se integró en `main` en lugar de `develop`. Integrar
`release/1.0.0` en `main` no tiene conflictos y deja exactamente el contenido de la candidata, así
que no se reescribió `main`.

## Pruebas y criterios de aceptación
- [ ] Existen las etiquetas `v0.1.0`, `v0.2.0`, `v0.3.0` y `v1.0.0` en GitHub.
- [ ] Cada etiqueta tiene su GitHub Release con notas, generado por `release.yml`.
- [ ] `CHANGELOG.md` cita la RFC y el PR de cada cambio.
- [ ] BL-001 y BL-002 están en estado "Establecida" con su commit, fecha y aprobadores.
- [ ] `git checkout v1.0.0` seguido de `docker compose up -d --build` levanta la aplicación completa.

## Evidencia requerida
Capturas de la página de Releases, del run de `release.yml` y de las etiquetas, en `docs/evidencias/release/`.

## Trazabilidad
| Elemento | Referencia |
|---|---|
| Issue | SENSE-38 (#40) |
| Pull Request | Sin PR: los commits del PR 1 (`3b37028` a `f82950d`) se integraron directamente en `develop` |
| Commit de merge | |
| Ejecución de CI | |
| Versión / etiqueta | v1.0.0 |

## Aprobación
| Rol | Nombre | Decisión | Fecha |
|---|---|---|---|
| Solicitante | | | |
| Revisor | | | |
