# Líneas base

Registro de las líneas base aprobadas de SENSE. Una línea base es una versión
aprobada del sistema que sirve de referencia. Se conserva como registro
histórico: no se edita ni se mueve su etiqueta. Cualquier cambio se gestiona
mediante una [RFC](RFC/Plantilla-rfc.md) y un Pull Request.

## BL-001 — Línea base de inicialización del proyecto

| Campo | Valor |
|---|---|
| **Identificador** | BL-001 |
| **Estado** | Establecida (regularizada por RFC-017); aprobación pendiente de registrar |
| **Versión / etiqueta** | `v0.1.0` |
| **Rama de referencia** | `develop` (el commit forma parte de `main` desde el PR #22) |
| **Commit aprobado** | `0e5a4834b765288511dfcf0833ebc234315e6d8b` (merge del PR #11) |
| **Fecha de establecimiento** | 2026-11-28 (integración) · etiqueta `v0.1.0` creada el 2026-12-09 |
| **Responsable principal** | Tomás |
| **Aprobada por** | _Pendiente: Rachel (revisora de RFC-017) registra su aprobación en el Issue #40_ |
| **RFC asociada** | [RFC-001](RFC/RFC-001-inicializacion-proyecto.md) |
| **Pull Request de integración** | [#11](https://github.com/rachelitab2/SENSE/pull/11) (`baseline` → `develop`) |

### Alcance
Estado inicial oficial del proyecto SENSE: documentación base, plantilla de RFC,
estructura de carpetas por componente y archivos de configuración inicial.
No incluye código funcional de la aplicación.

### Elementos incluidos

| Elemento | Ruta | Descripción |
|---|---|---|
| Descripción del proyecto | `README.md` | Objetivo, tecnologías, arquitectura general y SCM |
| Arquitectura | `docs/arquitectura.md` | Componentes, contenedores y decisiones de diseño |
| Alcance del MVP | `docs/alcance-mvp.md` | Qué entra y qué no en el MVP |
| Plantilla de RFC | `docs/RFC/Plantilla-rfc.md` | Formato de las solicitudes de cambio |
| RFC-001 | `docs/RFC/RFC-001-inicializacion-proyecto.md` | Inicialización del proyecto |
| Frontend | `frontend/README.md` | Responsabilidad del componente |
| Backend | `backend/README.md` | Responsabilidad del componente |
| Agente de IA | `ai-agent/README.md` | Responsabilidad del componente |
| Base de datos | `database/README.md` | Responsabilidad del componente |
| Orquestación de contenedores | `docker-compose.yml` | Configuración inicial existente |
| Variables de entorno | `.env.example` | Variables documentadas, sin secretos |
| Exclusiones de Git | `.gitignore` | Archivos que no se versionan |
| Registro de líneas base | `docs/lineas-base-001.md` | Este documento |

### Procedimiento de aprobación
1. La RFC-001 está revisada y aprobada por el equipo, con la decisión registrada en su tabla de Aprobación.
2. Se abre un Pull Request de `develop` hacia `main` con los elementos de esta línea base.
3. Otro integrante, distinto de quien abre el PR, lo revisa y lo aprueba.
4. El PR se integra con *merge commit*, para conservar los hashes.
5. Se crea la etiqueta `v0.1.0` sobre el commit aprobado de `main`.
6. Se registran en esta tabla el hash del commit, la etiqueta, la fecha y los responsables de aprobación, y el estado pasa a **Establecida**.

BL-001 no se considera establecida hasta completar los seis pasos.

### Regularización (RFC-017)
El procedimiento no se siguió tal como estaba previsto, y RFC-017 lo regulariza:
- La línea base se integró en `develop` con el PR #11, sin un PR `develop` → `main` y sin
  revisión registrada en GitHub. El commit llegó a `main` el 2026-12-04 dentro del PR #22.
- No se creó la etiqueta `v0.1.0`.

Para cerrarla se toma como commit aprobado el merge del PR #11 (`0e5a483`), que contiene
todos los elementos de la tabla anterior. La etiqueta `v0.1.0` se creó sobre ese commit el
2026-12-09. La aprobación iba a quedar en la revisión del PR de RFC-017, pero esos cambios
se integraron sin PR; por eso se registra con un comentario de la revisora en el Issue #40.

### Criterios de aceptación
- [x] Los elementos incluidos están identificados en este documento.
- [x] La RFC-001 tiene autorización documentada (tabla de Aprobación de RFC-001).
- [x] Este documento está incorporado al repositorio.
- [ ] Existe un Pull Request revisado y aprobado que integra la versión inicial en `main`. _(No existió; ver Regularización.)_
- [x] La etiqueta `v0.1.0` apunta al commit aprobado.
- [x] Se registraron el commit exacto y los responsables de aprobación.
- [ ] El equipo conoce el procedimiento para solicitar cambios (sección siguiente).

### Cómo solicitar un cambio sobre una línea base aprobada
1. Abrir un Issue con la plantilla de solicitud de cambio y redactar una RFC nueva que cite BL-001 y los elementos afectados.
2. Obtener la aprobación del equipo y registrarla en la RFC.
3. Implementar en una rama `feature/SENSE-XX-descripcion` creada desde `develop`, con los commits en el formato de `CONTRIBUTING.md`.
4. Abrir un Pull Request, revisarlo y aprobarlo.
5. Crear la etiqueta de la nueva versión según la política de `CONTRIBUTING.md` (sección 9) y, si cierra una línea base, registrarla en este documento.

La etiqueta `v0.1.0` no se borra ni se mueve. Para volver a este estado se usa
`git checkout v0.1.0` o se revierten los commits posteriores.

### Registro de auditoría
Para comparar el repositorio con esta línea base:
`git diff v0.1.0 HEAD` (cambios en archivos) y `git log v0.1.0..HEAD` (commits posteriores).

## BL-002 — Línea base de la versión final

| Campo | Valor |
|---|---|
| **Identificador** | BL-002 |
| **Estado** | Aprobada para establecer: se establece al crear `v1.0.0` |
| **Versión / etiqueta** | `v1.0.0` |
| **Rama de referencia** | `main` |
| **Commit aprobado** | _Merge del PR `release/1.0.0` → `main`_ |
| **Fecha de establecimiento** | _Se registra al crear la etiqueta_ |
| **Responsable principal** | Tomás |
| **Aprobada por** | _Se registra tras la revisión del Pull Request_ |
| **RFC asociada** | [RFC-017](RFC/RFC-017-versionado-release-v1.md) |
| **Pull Request de integración** | _`release/1.0.0` → `main`_ |
| **Candidata auditada** | `v1.0.0-rc.1` (`af48efc`): auditoría física en `docs/informe-final-scm.md` §5.2 |

### Alcance
Versión final funcional del MVP: los componentes `frontend`, `backend`, `ai-agent` y
`database`, su orquestación con Docker Compose, el CI y el workflow de release, y la
documentación técnica y de instalación (RFC-002 a RFC-019).

### Procedimiento
1. Congelar las funcionalidades en `release/1.0.0` y etiquetar `v1.0.0-rc.1`.
2. Corregir en esa rama solo lo que tenga su RFC o Issue.
3. Abrir el PR `release/1.0.0` → `main`, revisarlo y aprobarlo con el CI en verde.
4. Integrarlo con *merge commit* y crear `v1.0.0` sobre ese commit.
5. Registrar aquí el commit, la fecha y los aprobadores; el estado pasa a **Establecida**.
6. Integrar `main` en `develop`.

### Elementos incluidos
Los 221 archivos de `v1.0.0-rc.1` ([lista](evidencias/scm/elementos-v1.0.0-rc.1.txt)), más la
documentación que se agrega al cerrar la versión (informe final de SCM y registro de la versión).

| Elemento | Ruta | RFC |
|---|---|---|
| Frontend | `frontend/` | RFC-002, 005, 010 a 015 |
| Backend | `backend/` | RFC-004, 008, 010 a 015 |
| AI Agent | `ai-agent/` | RFC-015 |
| Base de datos y datos de demostración | `database/init/`, `database/seed/` | RFC-003, 019 |
| Orquestación | `docker-compose.yml`, `.env.example` | RFC-006 |
| CI y release | `.github/workflows/` | RFC-007, 017 |
| Plantillas del proceso | `.github/ISSUE_TEMPLATE/`, `.github/pull_request_template.md` | RFC-009 |
| Documentación | `README.md`, `CONTRIBUTING.md`, `CHANGELOG.md`, `docs/` | RFC-001, 009, 016 a 019 |
| Script de auditoría | `scripts/` | RFC-018 |

### Estado del procedimiento
| Paso | Estado |
|---|---|
| 1. Congelar en `release/1.0.0` y etiquetar `v1.0.0-rc.1` | ✅ 2026-12-11 (`af48efc`) |
| 2. Correcciones con RFC o Issue | ✅ Solo documentación de RFC-017 y RFC-018 |
| 3. PR `release/1.0.0` → `main` aprobado con el CI en verde | Pendiente |
| 4. Merge commit y etiqueta `v1.0.0` | Pendiente |
| 5. Registro del commit, la fecha y los aprobadores | Se registra en `develop` tras publicar |
| 6. Integrar `main` en `develop` | Pendiente |
