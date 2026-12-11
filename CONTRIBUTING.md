
# Guía de contribución — SENSE

## 1. Propósito

Este documento establece las convenciones y el flujo de trabajo para contribuir al proyecto SENSE, garantizando orden, revisión de cambios y trazabilidad.

## 2. Flujo de trabajo Git

Durante el desarrollo, la rama de integración será `develop`.

- `main`: contiene las versiones estables del proyecto.
- `develop`: integra los cambios aprobados durante el desarrollo.
- Las funcionalidades y correcciones se desarrollan en ramas independientes.

Al finalizar el proyecto, los cambios integrados en `develop` se incorporarán a `main`.

## 3. Convenciones de ramas

Cada tarea debe desarrollarse en una rama independiente.

| Tipo          | Convención                      | Ejemplo                              |
| ------------- | -------------------------------- | ------------------------------------ |
| Funcionalidad | `feature/SENSE-XX-descripcion` | `feature/SENSE-26-proceso-cambios` |
| Corrección   | `fix/SENSE-XX-descripcion`     | `fix/SENSE-15-validacion-login`    |
| Versión      | `release/X.Y.Z`                | `release/1.0.0`                    |

Las descripciones deben ser breves, claras y utilizar minúsculas separadas por guiones.

La rama se crea desde `develop` actualizado y **sin seguir a `develop`**, para que `git push` no envíe los commits directamente a esa rama:

```bash
git fetch origin
git switch -c feature/SENSE-XX-descripcion --no-track origin/develop
git push -u origin feature/SENSE-XX-descripcion
```

## 4. Convención de commits

Los mensajes deben seguir este formato:

`SENSE-XX: descripción en imperativo (RFC-0YY)`

Ejemplos:

- `SENSE-26: agregar plantilla de RFC (RFC-009)`
- `SENSE-26: configurar plantilla de Pull Request (RFC-009)`
- `SENSE-26: documentar flujo de contribución (RFC-009)`

Los commits deben describir el cambio realizado y mantener su relación con el Issue y RFC correspondiente.

## 5. Pull Requests

Todo cambio debe integrarse mediante un Pull Request.

### Reglas

1. Crear el PR desde la rama de trabajo hacia `develop`.
2. Utilizar el título: `[RFC-0YY] Descripción del cambio`.
3. Relacionar el Issue correspondiente mediante `Closes #XX` cuando el PR complete esa tarea.
4. Describir los cambios realizados y las pruebas ejecutadas.
5. Solicitar al menos una aprobación de una persona distinta del autor.
6. Verificar que los controles de CI hayan finalizado correctamente.
7. Resolver las observaciones del revisor antes de integrar el cambio.

No se deben integrar cambios directamente en `develop` sin revisión.

## 6. Proceso de cambios

El flujo de trazabilidad será:

1. Crear y documentar la propuesta RFC.
2. Revisar y autorizar la propuesta.
3. Crear el Issue de implementación.
4. Crear una rama asociada al Issue.
5. Implementar y registrar los cambios mediante commits.
6. Abrir un Pull Request hacia `develop`.
7. Completar la revisión y las verificaciones de CI.
8. Integrar el cambio aprobado.
9. Actualizar la documentación y la trazabilidad del RFC.

## 7. Trazabilidad

Cada cambio debe mantener la siguiente relación:

`RFC → Issue → Rama → Commit → Pull Request → Versión`

Los identificadores y enlaces correspondientes deben registrarse en el RFC y en la documentación del proyecto.

## 8. Revisión e integración

Antes de integrar un Pull Request se debe comprobar:

- [ ] El cambio corresponde a un Issue y RFC identificables, cuando aplique.
- [ ] La implementación cumple los criterios de aceptación.
- [ ] Las pruebas correspondientes fueron ejecutadas.
- [ ] Los controles de CI finalizaron correctamente.
- [ ] Existe al menos una aprobación de otro integrante.
- [ ] No quedan observaciones pendientes.

Durante el desarrollo, la integración se realiza en `develop`. La incorporación final a `main` se realizará al completar el proyecto y conforme al proceso de liberación establecido.

## 9. Versiones y releases

SENSE sigue [Versionado Semántico](https://semver.org/lang/es/) (`MAYOR.MENOR.PARCHE`), definido en RFC-017.

| Parte | Se incrementa cuando | Ejemplo |
| ----- | -------------------- | ------- |
| `MAYOR` | La versión se entrega como estable o cambia algo incompatible | `0.3.0` → `1.0.0` |
| `MENOR` | Se integra un grupo de funcionalidades o de infraestructura | `0.2.0` → `0.3.0` |
| `PARCHE` | Solo hay correcciones sobre una versión publicada | `1.0.0` → `1.0.1` |

Mientras `MAYOR` sea `0`, el proyecto está en desarrollo. Las candidatas se marcan con un sufijo: `1.0.0-rc.1`.

### Reglas

1. Cada versión es una etiqueta anotada `vX.Y.Z` creada sobre un commit integrado mediante Pull Request (un *merge commit* de `develop` o de `main`).
2. Antes de crear la etiqueta, `CHANGELOG.md` debe tener la sección `## [X.Y.Z] - AAAA-MM-DD` con los cambios, su RFC y su PR.
3. Al subir la etiqueta, el workflow `release.yml` valida el código, construye las imágenes y crea el GitHub Release con las notas del `CHANGELOG.md`.
4. Una etiqueta publicada no se mueve ni se borra. Un error se corrige con una nueva versión de parche y su RFC.
5. Cada versión se registra en `docs/historial-versiones.md`. Las versiones que cierran una línea base se registran además en `docs/lineas-base-001.md`.

### Crear una versión

```bash
git switch develop
git pull
git tag -a vX.Y.Z -m "SENSE vX.Y.Z"
git push origin vX.Y.Z
```

### Congelamiento y versión final

Para la versión final se crea `release/X.Y.Z` desde `develop`. Esa rama solo admite correcciones con su RFC o Issue. Se integra a `main` mediante un Pull Request con *merge commit*, se etiqueta sobre ese commit de `main` y después se integra `main` en `develop`.

## 10. Documentación y evidencias

Los cambios relevantes deben mantener actualizados los documentos correspondientes.

Las evidencias del proceso de gestión de configuración se almacenarán en:

`docs/evidencias/scm/`

## 11. Etiquetas de GitHub

Se utilizarán etiquetas para clasificar los Issues y facilitar su seguimiento:

- `rfc`
- `frontend`
- `backend`
- `ai-agent`
- `database`
- `infra`
- `docs`
