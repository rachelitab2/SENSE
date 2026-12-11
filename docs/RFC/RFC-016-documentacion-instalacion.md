# RFC-016: Documentación técnica e instrucciones de instalación

| Campo | Valor |
|---|---|
| **ID** | RFC-016 |
| **Estado** | Implementada e integrada (validación independiente de la instalación pendiente) |
| **Tipo** | Documentación |
| **Prioridad** | Alta |
| **Tamaño estimado** | M |
| **Requisito que cubre** | Entrega 2: #3 Documentación técnica completa, #4 Instrucciones de instalación y ejecución |
| **Solicitante** | Equipo SENSE |
| **Responsable** | Elian |
| **Revisor** | Tomas|
| **Fecha** | 2026-12-05 |
| **Fecha objetivo** | 2026-12-11 |
| **Issue de implementación** | SENSE-37 (#37) |
| **Rama** | `docs/SENSE-37-documentacion-final` → `develop` |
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

## Notas de implementación
| Documento | Resultado |
|---|---|
| `README.md` | Descripción, funcionalidades con su estado, inicio rápido en 5 comandos, tecnologías, componentes, mapa de la documentación y SCM |
| `docs/instalacion.md` | Requisitos, instalación con Docker Compose (incluida la descarga del modelo), ejecución sin Docker y solución de problemas |
| `docs/configuracion.md` | Las 18 variables de `.env.example`, con servicio, valor por defecto y si son obligatorias |
| `docs/api.md` | Los 22 endpoints del backend y los 2 del servicio de IA: autenticación, categorías, productos, ventas, importación, dashboard y reportes |
| `docs/manual-usuario.md` | Guía de uso con 9 capturas (`docs/img/manual/`): cuenta, productos, ventas, historial e importación |
| `docs/arquitectura.md` | Estado final: componentes, estado de cada módulo, diagrama de contenedores, flujos (petición, venta, importación y asistente) y decisiones con su RFC |
| `docs/modelo-datos.md` | Revisado contra `001_esquema.sql`: se añadieron los campos que faltaban en el diagrama y cómo usa cada módulo las tablas |
| READMEs de componentes | `backend/`, `frontend/`, `database/` y `ai-agent/` al día |

Verificación automática (script que recorre el repositorio):
- **Enlaces:** 0 enlaces relativos rotos en `README.md`, `CONTRIBUTING.md` y `docs/`.
- **Variables:** las 18 de `.env.example` aparecen en `docs/configuracion.md`.
- **Endpoints:** los 22 de los controladores aparecen en `docs/api.md`.

Decisiones tomadas:
- **Se documenta el estado real.** El dashboard (RFC-013) y el asistente (RFC-015) todavía no tienen pantalla, y el
  backend no tiene el endpoint del asistente. Los documentos lo dicen de forma explícita en vez de describir
  pantallas inexistentes. **Cuando esas piezas se integren hay que actualizar** `docs/manual-usuario.md`,
  `docs/api.md` (agregar `POST /api/asistente/consultas`), `docs/arquitectura.md` (tabla de estado y flujo del
  asistente) y los README del frontend y del AI Agent.
- **Prueba de instalación en limpio: realizada con asistencia (Rachel, 2026-12-10).** Funcionaron los cinco servicios,
  la descarga del modelo, el registro, una venta y la importación, pero la prueba recibió ayuda, por lo que **no cuenta
  como la validación independiente** que exige el RFC. Dejó dos hallazgos, ya corregidos: nombres fijos de red y
  volúmenes en Compose (ahora `COMPOSE_PROJECT_NAME`) y la guía para cambiar puertos y tener dos copias. Detalle en
  `docs/evidencias/instalacion.md`. **Pendiente:** que una persona distinta del autor y de Rachel siga solo
  `docs/instalacion.md`, sin ayuda, con estas correcciones ya integradas.

## Pruebas y criterios de aceptación
- [ ] Un integrante distinto del autor clona el repositorio en limpio y levanta la aplicación siguiendo solo `docs/instalacion.md`.
- [x] Todas las variables de `.env.example` aparecen en `docs/configuracion.md`.
- [x] Todos los endpoints del backend aparecen en `docs/api.md`.
- [x] No hay enlaces rotos en `README.md` ni en `docs/`.

## Evidencia requerida
Nota de la prueba de instalación en limpio (quién, en qué equipo, cuánto tardó y qué problemas hubo),
en `docs/evidencias/instalacion.md`.

## Trazabilidad
| Elemento | Referencia |
|---|---|
| Issue | SENSE-37 (#37) |
| Pull Request | #47 (documentación) · #52 (dashboard) · #54 (asistente) · #55 (prueba de instalación y aislamiento de copias) |
| Commit de merge | `e8d9a44c3bc9f571b5a58acd6547e6ce933322be` (#47) · `bdf2b0142ad2f53cf260668601569d102a6c38b3` (#52) · `e4150dbd56599edb2b961738497c5482af025a72` (#54) · `e0571962ee34a752ba96c751405991f4184f6b84` (#55) |
| Ejecución de CI | Los cuatro PR con las 5 comprobaciones aprobadas; runs en `develop`: [#47](https://github.com/rachelitab2/SENSE/actions/runs/48464564889), [#52](https://github.com/rachelitab2/SENSE/actions/runs/48578516881), [#54](https://github.com/rachelitab2/SENSE/actions/runs/48582915171) y [#55](https://github.com/rachelitab2/SENSE/actions/runs/48602832367), en verde |
| Versión / etiqueta | `v0.3.0` (documentación) · `v1.0.0` (planificada en RFC-017) |

Desviación registrada: la prueba de instalación en limpio (Rachel, 2026-12-10) recibió asistencia, por lo que el criterio de la validación independiente sigue abierto. Ver `docs/evidencias/instalacion.md`.

## Aprobación
| Rol | Nombre | Decisión | Fecha |
|---|---|---|---|
| Solicitante | Elian | Elaboró y presentó los cuatro PR | 2026-12-10 |
| Revisor | Tomás | [Aprobó el PR #47](https://github.com/rachelitab2/SENSE/pull/47#pullrequestreview-6273199324); dio su visto bueno a #52, #54 y #55 y autorizó que Elian los integrara | 2026-12-10 |
