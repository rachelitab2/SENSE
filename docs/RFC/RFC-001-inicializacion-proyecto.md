# RFC-001: Inicialización del proyecto SENSE

| Campo | Valor |
|---|---|
| **ID** | RFC-001 |
| **Estado** | Autorizada |
| **Tipo** | Cambio inicial |
| **Prioridad** | Alta |
| **Solicitante** | Equipo SENSE |
| **Responsable** | Tomás |
| **Fecha** | 2026-11-28 |
| **Rama** | `feature/RFC-001` |
| **Línea base** | BL-001 (v0.1.0) |

## Motivo
Establecer una estructura organizada para el desarrollo y el control de
configuración del proyecto, de modo que todo cambio posterior parta de un
estado conocido, documentado y aprobado.

## Alcance
Incluido:
- Repositorio en GitHub y estructura de carpetas por componente
  (`frontend`, `backend`, `ai-agent`, `database`, `docs`).
- Documentación de tecnologías, arquitectura y alcance del MVP.
- Plantilla de RFC y esta RFC.
- Archivos de configuración inicial existentes (`.gitignore`, `docker-compose.yml`, `.env.example`).
- Ramas de trabajo `main` y `develop`, y flujo de Pull Requests.
- Documento `docs/lineas-base-001.md` con la línea base BL-001.

Fuera de alcance:
- Código funcional de la aplicación.
- Pipeline de CI/CD, Dockerfiles y reglas detalladas de commits: se tratarán en RFC posteriores.

## Impacto
Establece la base de trabajo para los siguientes módulos. No hay código en
ejecución que pueda verse afectado. Cada integrante sabe en qué carpeta trabaja.

## Riesgos
| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| Estructura insuficiente al crecer el código | Media | Baja | Los cambios de estructura pasan por RFC |
| Carpetas vacías no versionadas por Git | Alta | Baja | Cada carpeta tiene un README |

## Plan de implementación y reversión
1. Crear la rama de trabajo desde `develop`.
2. Aplicar los cambios y abrir un Pull Request con revisión de otro integrante.
3. Integrar en `develop`, luego en `main` mediante Pull Request, y crear la etiqueta `v0.1.0`.

Reversión: volver a un commit anterior de `main` o revertir los commits de esta RFC.

## Pruebas y criterios de aceptación
- Los archivos listados en el alcance existen y tienen contenido.
- Cada componente tiene un README con su responsabilidad.
- `docs/arquitectura.md` y `docs/alcance-mvp.md` reflejan la propuesta del proyecto.
- El Pull Request hacia `main` está revisado y aprobado por otro integrante.

## Aprobación
Cada integrante registra su decisión aquí después de revisar la RFC en el Pull Request.

| Rol | Nombre | Decisión | Fecha |
|---|---|---|---|
| Solicitante | Tomás | Aprobada | 28-11-2026 |
| Revisor 1 | Rachel | Aprobada | 28-11-2026 |
| Revisor 2 | Elian | Aprobada | 28-11-2026 |

## Trazabilidad
- Rama: `feature/RFC-001`
- Pull Request: #
- Commits: pie `Refs: RFC-001` en cada commit asociado.
- Línea base: BL-001, etiqueta `v0.1.0`.