# RFC-015: Servicio AI Agent y asistente inteligente

| Campo | Valor |
|---|---|
| **ID** | RFC-015 |
| **Estado** | Propuesta |
| **Tipo** | Funcional · Infraestructura |
| **Prioridad** | Alta |
| **Tamaño estimado** | L |
| **Requisito que cubre** | Entrega 1: #1 Dockerfile, #3 Dependencias · Entrega 2: #1 Versión final funcional (MVP 3.6) |
| **Solicitante** | Equipo SENSE |
| **Responsable** | Rachel |
| **Revisor** | Tomas |
| **Fecha** | 2026-12-05 |
| **Fecha objetivo** | 2026-12-10 |
| **Issue de implementación** | _Por crear_ |
| **Rama** | `feature/SENSE-XX-ai-agent` → `develop` |
| **Depende de** | RFC-006, RFC-010 (RFC-013 para reutilizar el resumen) |
| **Línea base afectada** | BL-002 (v1.0.0) |

## Motivo
El MVP (§3.6) exige un asistente que responda preguntas con los datos del negocio. Uno
de sus criterios de aceptación es que "el asistente pueda responder consultas utilizando
información disponible del negocio". `ai-agent/` solo tiene un README y su servicio en
Compose está desactivado porque no tiene `Dockerfile`.

## Decisión de diseño
El **backend** arma el contexto con los datos del negocio del token y lo envía al AI Agent.
El AI Agent **no** accede a la base de datos ni al backend. Así la autorización queda en
un solo lugar y el asistente no puede ver datos de otro negocio. La variable
`Backend__BaseUrl` del servicio `ai-agent` en `docker-compose.yml` se elimina.

## Alcance
Incluido:
- AI Agent (`ai-agent/Sense.AiAgent`, ASP.NET Core .NET 10, Minimal API):
  - `GET /health`.
  - `POST /api/consultas` con `{pregunta, contexto}`: llama a Ollama `POST /api/chat` con el
    modelo `Ollama__Model`. El prompt de sistema le ordena responder en español, usar
    solo el contexto recibido y decir "no tengo esa información" cuando corresponda.
  - Quitar el bloque `<think>…</think>` que devuelven los modelos `deepseek-r1` antes de responder.
  - Tiempo límite configurable (`Ollama__TimeoutSegundos`, por defecto 120) y error claro si Ollama no responde o el modelo no está descargado.
  - `Dockerfile` multi-etapa y `.dockerignore`.
- Backend: `POST /api/asistente/consultas` (autenticado). Arma el contexto con el resumen
  del dashboard, los productos bajo mínimo, el top de ventas y las ventas recientes,
  limitado en tamaño, y llama al AI Agent con `AiAgent__BaseUrl`.
- Compose: quitar `profiles: ["ai-agent"]`, agregar `healthcheck` y documentar `ollama pull`.
- CI: el job `dotnet` ya incluye `ai-agent` en su matriz; empieza a compilar y probar el proyecto.
- Frontend: página Asistente con historial de la conversación (en memoria), indicador
  "pensando…", manejo de error y preguntas sugeridas.
- Pruebas: AI Agent con un `HttpMessageHandler` falso que simula a Ollama (el CI no descarga
  el modelo), limpieza de `<think>`, timeout y que el backend solo incluye datos del negocio del token.
- `ai-agent/README.md` actualizado.

Fuera de alcance:
- Búsqueda semántica o RAG (fuera del MVP).
- Guardar el historial de conversaciones en la base de datos.
- Ejecutar el modelo real en el CI.

## Elementos de configuración afectados
| Elemento | Ruta | Acción |
|---|---|---|
| Proyecto AI Agent | `ai-agent/Sense.AiAgent/`, `ai-agent/Sense.AiAgent.slnx` | Nuevo |
| Pruebas del AI Agent | `ai-agent/Sense.AiAgent.Tests/` | Nuevo |
| Dockerfile | `ai-agent/Dockerfile`, `ai-agent/.dockerignore` | Nuevo |
| Backend | `backend/Sense.Api/Controllers/AsistenteController.cs` | Nuevo |
| Orquestación | `docker-compose.yml` | Modificado |
| Variables | `.env.example` | Modificado (`OLLAMA_TIMEOUT_SEGUNDOS`) |
| Página | `frontend/src/pages/Asistente.jsx` | Nuevo |
| Documentación | `ai-agent/README.md`, `docs/docker-compose.md` | Modificado |

## Impacto
Completa los cuatro contenedores previstos en `docs/arquitectura.md`. Es la funcionalidad
más visible en la demostración.

## Riesgos
| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| El modelo responde lento en los equipos del equipo | Alta | Media | Modelo pequeño (`deepseek-r1:1.5b`), timeout alto e indicador de espera |
| El modelo inventa datos | Media | Media | Prompt restrictivo y contexto con cifras exactas; se documenta como limitación |
| El modelo no está descargado el día de la demo | Media | Alta | Descargarlo antes; mensaje claro si falta; plan B en RFC-019 |

## Plan de implementación
1. Crear el Issue y la rama desde `develop`.
2. PR 1: AI Agent, su Dockerfile y sus pruebas (se puede hacer en paralelo a RFC-011 y RFC-012).
3. PR 2: endpoint del backend y página del asistente (después de RFC-013).
4. Ambos PR citan `RFC-015`.

## Reversión
Revertir los PR y volver a poner `profiles: ["ai-agent"]` en Compose.

## Pruebas y criterios de aceptación
- [ ] `docker compose up -d --build` levanta `ai-agent` en estado `healthy`.
- [ ] Con el modelo descargado, "¿Qué productos tienen poco inventario?" responde con productos reales del negocio.
- [ ] Una pregunta sobre datos inexistentes responde que no tiene esa información.
- [ ] Si Ollama está apagado, la interfaz muestra un error comprensible y no se queda colgada.
- [ ] Las pruebas del AI Agent y del backend pasan en el CI sin el modelo real.

## Evidencia requerida
Capturas de dos o tres consultas con sus respuestas y resultados de las pruebas, en `docs/evidencias/pruebas/`.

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
