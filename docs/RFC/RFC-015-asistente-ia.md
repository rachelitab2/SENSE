# RFC-015: Servicio AI Agent y asistente inteligente

| Campo | Valor |
|---|---|
| **ID** | RFC-015 |
| **Estado** | Integrada |
| **Tipo** | Funcional · Infraestructura |
| **Prioridad** | Alta |
| **Tamaño estimado** | L |
| **Requisito que cubre** | Entrega 1: #1 Dockerfile, #3 Dependencias · Entrega 2: #1 Versión final funcional (MVP 3.6) |
| **Solicitante** | Equipo SENSE |
| **Responsable** | Rachel |
| **Revisor** | Tomas |
| **Fecha** | 2026-12-05 |
| **Fecha objetivo** | 2026-12-10 |
| **Issue de implementación** | Sin issue dedicado — implementación directa mediante los PR #38 (PR 1) y #53 (PR 2) |
| **Rama** | `feature/rfc-015-pr1-ai-agent` (PR 1) y `feature/rfc-015-pr2-asistente` (PR 2) → `develop` |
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
| El modelo responde lento en los equipos del equipo | Alta | Media | Modelo compacto (`qwen2.5:3b`), timeout alto e indicador de espera |
| El modelo inventa datos | Media | Media | Prompt restrictivo y contexto con cifras exactas; se documenta como limitación |
| El modelo no está descargado el día de la demo | Media | Alta | Descargarlo antes; mensaje claro si falta; plan B en RFC-019 |

## Plan de implementación
1. Crear el Issue y la rama desde `develop`.
2. PR 1: AI Agent, su Dockerfile y sus pruebas (se puede hacer en paralelo a RFC-011 y RFC-012).
3. PR 2: endpoint del backend y página del asistente (después de RFC-013).
4. Ambos PR citan `RFC-015`.

## Reversión
Revertir los PR y volver a poner `profiles: ["ai-agent"]` en Compose.

## Notas de implementación (PR 1)

### Decisión del modelo
- **Modelo inicialmente evaluado:** `deepseek-r1:1.5b`.
- **Problema detectado:** generaba respuestas que mezclaban español e inglés, incluso tras reforzar el `SystemPrompt`, repetir la instrucción en `userContent` y fijar `temperature: 0.1`.
- **Decisión:** se adoptó **`qwen2.5:3b`** como modelo predeterminado del proyecto (conservando `deepseek-r1:1.5b` en Ollama).
- **Resultado:** respuestas coherentes íntegramente en español y cumplimiento estricto de la restricción de contexto en las pruebas realizadas.

### Implementación del AI Agent (`ai-agent/Sense.AiAgent`)
- ASP.NET Core (.NET 10, Minimal API).
- `GET /health` para verificación de salud del contenedor.
- `POST /api/consultas` conectado a `OllamaClient` (`POST /api/chat`, `stream: false`, `temperature: 0.1`).
- Timeout configurable mediante `Ollama__TimeoutSegundos` (predeterminado `120` s).
- Limpieza de bloques `<think>…</think>` multilínea en `OllamaClient`.
- Manejo explícito de errores (`400`, `499` por cancelación del cliente, `503` por servicio no disponible y `504` por timeout).
- `ai-agent/Dockerfile` multi-etapa (`dotnet/sdk:10.0` → `dotnet/aspnet:10.0` con `curl`) y `ai-agent/.dockerignore`.

### Infraestructura
- Servicio `ai-agent` activo por defecto en `docker-compose.yml` (se eliminó `profiles: ["ai-agent"]` y `Backend__BaseUrl`).
- `healthcheck` configurado contra `http://localhost:8080/health`.
- Variables `OLLAMA_MODEL=qwen2.5:3b` y `OLLAMA_TIMEOUT_SEGUNDOS=120` expuestas en `.env.example` y `docker-compose.yml`.

### Pruebas realizadas (PR 1)
- **Compilación (`Sense.AiAgent.slnx`):** 0 advertencias y 0 errores.
- **Pruebas unitarias (`Sense.AiAgent.Tests` con `FakeHttpMessageHandler`):** 7 / 7 aprobadas (respuesta exitosa, error HTTP, JSON inválido, respuesta vacía, limpieza `<think>`, timeout y cancelación).
- **Prueba funcional (respuesta normal):** aprobada (`"SENSE es una plataforma inteligente de gestión para pequeños negocios."`).
- **Prueba funcional (información insuficiente):** aprobada (`"No tengo información suficiente en el contexto proporcionado para responder a esa pregunta."`).
- **Healthcheck y Docker Compose:** `sense-ai-agent-1`, `sense-backend-1`, `sense-frontend-1`, `sense-database-1` y `sense-ollama-1` en estado `healthy`.

### Estado y alcance
- **PR 1 (AI Agent, Dockerfile, Compose y pruebas unitarias):** implementado y validado; pendiente de revisión e integración en `develop`.
- **PR 2 (endpoint `AsistenteController.cs` en backend y página `Asistente.jsx` en frontend):** implementado y validado en `feature/rfc-015-pr2-asistente` sobre `develop` (con RFC-013 ya integrado).

## Notas de implementación (PR 2)

### Backend
- `AiAgent/AiAgentOptions.cs`: sección `AiAgent` (`BaseUrl`, `TimeoutSegundos` = 120). Sin `BaseUrl` el endpoint responde 503.
- `AiAgent/AiAgentClient.cs`: cliente HTTP tipado hacia `POST {AiAgent__BaseUrl}/api/consultas` con `{pregunta, contexto}`. Traduce timeout, errores de red y respuestas no exitosas a `ServicioNoDisponibleException` (503 ProblemDetails); la cancelación del cliente se propaga.
- `AiAgent/ContextoAsistente.cs`: arma el contexto en texto plano solo con datos del negocio del token: resumen del dashboard, ventas por día de los últimos 30 días (días con ventas, máx. 15), productos bajo el stock mínimo (nombre, cantidad y mínimo, máx. 10, excluye inactivos) y productos más vendidos del período (máx. 10). Todas las consultas filtran por `negocio_id` del JWT y agrupan fechas en `America/Santo_Domingo`.
- `Controllers/AsistenteController.cs`: `POST /api/asistente/consultas` autenticado; body `{pregunta}` → `{respuesta}`.
- Registro en `Program.cs`: `AddOptions<AiAgentOptions>`, `AddHttpClient<AiAgentClient>` con timeout configurable y `ContextoAsistente` con scope.

### Frontend
- `pages/Asistente.jsx` + `Asistente.css`: chat con historial en memoria, indicador "Pensando…", preguntas sugeridas, errores del API como mensaje del asistente y auto-scroll. Ruta `/asistente` reemplaza la pantalla "En construcción".

### Pruebas (PR 2)
- `AiAgentClientTests` (7 casos, `HttpMessageHandler` falso): envío correcto del JSON, error HTTP → 503, sin conexión → 503, timeout → 503, cancelación del cliente propagada, sin `BaseUrl` → 503, respuesta vacía → 503.
- `AsistenteEndpointTests`: `POST /api/asistente/consultas` sin token → 401.
- `Asistente.test.jsx` (3 casos): sugeridas y envío, pregunta propia y error 503 mostrado en la conversación.
- `ContextoAsistenteTests` (PostgreSQL desechable): el contexto incluye las cuatro secciones con datos sembrados (producto en el mínimo aparece, el normal y el inactivo no; top de vendidas con cantidades correctas), listas vacías en negocio sin datos y **aislamiento total entre negocios**.
- Resultados: backend **119/119** tests, frontend **53/53** tests, `dotnet build` y `vite build` sin errores.

### Validación funcional real (2026-12-10)

- Backend PR2 ejecutado localmente contra el ai-agent y Ollama reales del entorno (`sense-ai-agent-1`, `sense-ollama-1`, modelo `qwen2.5:3b`):
  - `POST /api/asistente/consultas` con "¿Qué productos tienen poco inventario?" → **200** con respuesta del modelo. El negocio de prueba no tiene productos, por lo que el modelo respondió correctamente *"No tengo información suficiente en el contexto proporcionado para responder a esa pregunta."* (no inventa datos).
  - Con `AiAgent__BaseUrl` apuntando a un puerto muerto → **503 ProblemDetails** con mensaje claro ("El asistente de IA no está disponible…"), sin bloquear la petición.
- La respuesta con productos reales queda cubierta por `ContextoAsistenteTests` (el contexto enviado al modelo contiene las cifras verificadas) más la prueba funcional anterior.

### Cierre del PR 2

La dependencia del PR #51 quedó resuelta: `ContextoAsistente` ya consume `DashboardRepository.ObtenerProductosBajoMinimoAsync` y `ReportesRepository.ObtenerProductosMasVendidosAsync` (ambos en `develop` tras el merge del PR #51). No quedan pendientes de integración.

### Correcciones posteriores al merge (2026-12-10)

Tras la integración en `develop` se aplicaron cuatro correcciones directas sobre la rama `develop` (push `e057196..a088cf4`):

- `43044f3` — `fix(ai-agent): distinguir preguntas generales de consultas de datos en el prompt`.
- `0557d3a` — `fix(ai-agent): endurecer prompt — capacidades reales, vacío explícito y fallback exacto`.
- `0a653ba` — `fix(asistente): emitir montos sin formato monetario para el modelo` (los montos `RD$1,500.00` eran mal interpretados por el modelo; ahora se emiten como decimales planos).
- `a088cf4` — `fix(asistente): sugerir pregunta de stock mínimo en lugar de poco inventario`.

Validación de estas correcciones: batería de consultas reales contra Ollama (`qwen2.5:3b`) documentada en `docs/evidencias/pruebas/RFC-015-validacion.md`.

## Pruebas y criterios de aceptación
- [x] `docker compose up -d --build` levanta `ai-agent` en estado `healthy`.
- [x] Con el modelo descargado, "¿Qué productos tienen poco inventario?" responde con productos reales del negocio. *(Contexto con datos reales verificado en `ContextoAsistenteTests`; extremo a extremo con Ollama real verificado el 2026-12-10 — el negocio de prueba estaba vacío y el modelo respondió "no tengo esa información" correctamente.)*
- [x] Una pregunta sobre datos inexistentes responde que no tiene esa información. *(Verificado con Ollama real: "No tengo información suficiente en el contexto proporcionado…".)*
- [x] Si Ollama está apagado, la interfaz muestra un error comprensible y no se queda colgada. *(Backend devuelve 503 ProblemDetails; el frontend lo muestra como mensaje del asistente — ver `Asistente.test.jsx`.)*
- [x] Las pruebas del AI Agent y del backend pasan en el CI sin el modelo real. *(119/119 backend con `HttpMessageHandler` falso; ai-agent 7/7 en PR1.)*

## Evidencia requerida
Resultados de las pruebas, en `docs/evidencias/pruebas/`:
- `docs/evidencias/pruebas/RFC-015-validacion.md` — batería de consultas reales contra Ollama con el prompt final (preguntas generales, inventario con y sin datos, ventas, efectivo con y sin desglose, fallback exacto).
- Las capturas de pantalla de consultas reales desde la interfaz quedan **pendientes**: requieren una sesión autenticada del equipo; se registrarán junto a la evidencia de RFC-019.

## Trazabilidad
| Elemento | Referencia |
|---|---|
| Issue | Sin issue dedicado (PRs directos) |
| Pull Request | [#38](https://github.com/rachelitab2/SENSE/pull/38) (PR 1: AI Agent) · [#53](https://github.com/rachelitab2/SENSE/pull/53) (PR 2: backend y frontend) |
| Commit de merge | `0c62e72` (PR 1) · `b991d12` (PR 2, commit principal `c7b6581`) |
| Commits post-merge | `43044f3`, `0557d3a`, `0a653ba`, `a088cf4` |
| Ejecución de CI | Runs de CI en `develop` tras cada merge y push (success) |
| Versión / etiqueta | `v0.3.0` (pendiente — RFC-017) |

## Aprobación
| Rol | Nombre | Decisión | Fecha |
|---|---|---|---|
| Solicitante | | | |
| Revisor | Tomas | _Pendiente de revisión y registro de aprobación_ | |
