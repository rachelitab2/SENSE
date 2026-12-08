# RFC-016: Documentación técnica e instrucciones de instalación

| Campo | Valor |
|---|---|
| **ID** | RFC-016 |
| **Estado** | Propuesta |
| **Tipo** | Documentación |
| **Prioridad** | Alta |
| **Tamaño estimado** | M |
| **Requisito que cubre** | Entrega 2: #3 Documentación técnica completa, #4 Instrucciones de instalación y ejecución |
| **Solicitante** | Equipo SENSE |
| **Responsable** | Elian |
| **Revisor** | Tomas|
| **Fecha** | 2026-12-05 |
| **Fecha objetivo** | 2026-12-11 |
| **Issue de implementación** | _Por crear_ |
| **Rama** | `docs/SENSE-XX-documentacion-final` → `develop` |
| **Depende de** | RFC-010 a RFC-015 (se empieza en paralelo y se cierra al final) |
| **Línea base afectada** | BL-002 (v1.0.0) |

## Motivo
La documentación actual describe la fase inicial. El README dice "Fase inicial",
`docs/arquitectura.md` habla de una "propuesta" y no hay guía de instalación, referencia
de la API ni lista completa de variables de entorno. La entrega final exige documentación
técnica completa e instrucciones de instalación y ejecución.

## Alcance
Incluido:
- `README.md`: descripción, estado (v1.0.0), badge del CI, inicio rápido en 5 comandos y mapa de la documentación.
- `docs/instalacion.md`:
  - Requisitos: Docker Desktop, Git y, opcionalmente, .NET 10 SDK y Node 24.
  - Instalación con Docker Compose paso a paso, incluida la descarga del modelo de Ollama.
  - Ejecución sin Docker (backend con `dotnet run`, frontend con `npm run dev`).
  - Cómo cargar los datos de demo (RFC-019).
  - Solución de problemas: `empty compose file`, falta `POSTGRES_PASSWORD`, puerto ocupado,
    el esquema no se aplica (volumen existente) y el modelo no está descargado.
- `docs/configuracion.md`: tabla de todas las variables de entorno (nombre, servicio,
  valor por defecto, obligatoria o no, descripción).
- `docs/api.md`: endpoints por módulo (método, ruta, autenticación, cuerpo y respuestas).
  Opcionalmente, exponer la especificación OpenAPI que ya genera `MapOpenApi()`.
- `docs/arquitectura.md`: estado final, diagrama de contenedores y del flujo del asistente,
  y decisiones tomadas (Dapper, JWT, contexto armado por el backend), con enlace a la RFC de cada una.
- `docs/modelo-datos.md`: confirmar que coincide con el esquema final.
- `docs/manual-usuario.md`: guía corta con capturas de cada pantalla.
- READMEs de `frontend/`, `backend/`, `ai-agent/` y `database/` al día.
- Revisión final: ningún enlace roto ni referencia a archivos inexistentes.

Fuera de alcance:
- Historial de versiones y CHANGELOG (RFC-017).
- Informe de SCM y evidencias (RFC-018).

## Elementos de configuración afectados
| Elemento | Ruta | Acción |
|---|---|---|
| README principal | `README.md` | Modificado |
| Instalación | `docs/instalacion.md` | Nuevo |
| Configuración | `docs/configuracion.md` | Nuevo |
| Referencia de la API | `docs/api.md` | Nuevo |
| Manual de usuario | `docs/manual-usuario.md` | Nuevo |
| Arquitectura y modelo | `docs/arquitectura.md`, `docs/modelo-datos.md` | Modificado |
| READMEs de componentes | `*/README.md` | Modificado |

## Impacto
Es lo primero que lee el evaluador. Permite que cualquiera instale el proyecto sin ayuda del equipo.

## Riesgos
| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| La documentación no coincide con el código final | Alta | Media | Se cierra después de las RFC funcionales; cada RFC funcional deja notas de sus endpoints |
| Las instrucciones fallan en otro equipo | Media | Alta | Criterio de aceptación: otro integrante instala desde cero siguiendo solo la guía |

## Plan de implementación
1. Crear el Issue y la rama desde `develop`.
2. Escribir primero `instalacion.md` y `configuracion.md`, que no dependen de las pantallas.
3. Completar `api.md`, el manual y la arquitectura a medida que se integran las RFC funcionales.
4. Abrir el PR con `Closes #XX` y `RFC-016`.

## Reversión
Revertir el PR.

## Pruebas y criterios de aceptación
- [ ] Un integrante distinto del autor clona el repositorio en limpio y levanta la aplicación siguiendo solo `docs/instalacion.md`.
- [ ] Todas las variables de `.env.example` aparecen en `docs/configuracion.md`.
- [ ] Todos los endpoints del backend aparecen en `docs/api.md`.
- [ ] No hay enlaces rotos en `README.md` ni en `docs/`.

## Evidencia requerida
Nota de la prueba de instalación en limpio (quién, en qué equipo, cuánto tardó y qué problemas hubo),
en `docs/evidencias/instalacion.md`.

## Trazabilidad
| Elemento | Referencia |
|---|---|
| Issue | |
| Pull Request | |
| Commit de merge | |
| Ejecución de CI | |
| Versión / etiqueta | |

## Aprobación
| Rol | Nombre | Decisión | Fecha |
|---|---|---|---|
| Solicitante | | | |
| Revisor | | | |
