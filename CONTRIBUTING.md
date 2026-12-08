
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

## 9. Documentación y evidencias

Los cambios relevantes deben mantener actualizados los documentos correspondientes.

Las evidencias del proceso de gestión de configuración se almacenarán en:

`docs/evidencias/scm/`

## 10. Etiquetas de GitHub

Se utilizarán etiquetas para clasificar los Issues y facilitar su seguimiento:

- `rfc`
- `frontend`
- `backend`
- `ai-agent`
- `database`
- `infra`
- `docs`
