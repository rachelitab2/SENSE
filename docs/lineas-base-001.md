# Líneas base

Registro de las líneas base aprobadas de SENSE. Una línea base es una versión
aprobada del sistema que sirve de referencia. Se conserva como registro
histórico: no se edita ni se mueve su etiqueta. Cualquier cambio se gestiona
mediante una [RFC](RFC/Plantilla-rfc.md) y un Pull Request.

## BL-001 — Línea base de inicialización del proyecto

| Campo | Valor |
|---|---|
| **Identificador** | BL-001 |
| **Estado** | Pendiente de aprobación |
| **Versión / etiqueta** | `v0.1.0` |
| **Rama de referencia** | `main` |
| **Commit aprobado** | _Se registra tras la integración en `main`_ |
| **Fecha de establecimiento** | _Se registra tras la integración en `main`_ |
| **Responsable principal** | Tomás |
| **Aprobada por** | _Se registra tras la revisión del Pull Request_ |
| **RFC asociada** | [RFC-001](RFC/RFC-001-inicializacion-proyecto.md) |
| **Pull Request de integración** | _# (develop → main)_ |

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

### Criterios de aceptación
- [ ] Los elementos incluidos están identificados en este documento.
- [ ] La RFC-001 tiene autorización documentada.
- [ ] Este documento está incorporado al repositorio.
- [ ] Existe un Pull Request revisado y aprobado que integra la versión inicial en `main`.
- [ ] La etiqueta `v0.1.0` apunta al commit aprobado.
- [ ] Se registraron el commit exacto y los responsables de aprobación.
- [ ] El equipo conoce el procedimiento para solicitar cambios (sección siguiente).

### Cómo solicitar un cambio sobre una línea base aprobada
1. Abrir un Issue con la plantilla de solicitud de cambio y redactar una RFC nueva que cite BL-001 y los elementos afectados.
2. Obtener la aprobación del equipo y registrarla en la RFC.
3. Implementar en una rama `feature/RFC-NNN` creada desde `develop`, con `Refs: RFC-NNN` en cada commit.
4. Abrir un Pull Request, revisarlo y aprobarlo.
5. Al integrarlo en `main`, crear una nueva etiqueta (`v0.1.1` o `v0.2.0`) y añadir una nueva línea base (BL-002) en este documento.

La etiqueta `v0.1.0` no se borra ni se mueve. Para volver a este estado se usa
`git checkout v0.1.0` o se revierten los commits posteriores.

### Registro de auditoría
Para comparar el repositorio con esta línea base:
`git diff v0.1.0 HEAD` (cambios en archivos) y `git log v0.1.0..HEAD` (commits posteriores).
