# RFC-015 — Evidencia de validación funcional del asistente

**Fecha:** 2026-12-10
**Entorno:** stack local Docker Compose (`sense-ai-agent-1` healthy, `sense-ollama-1`, modelo `qwen2.5:3b`, temperature 0.1). Consultas ejecutadas directamente contra `POST /api/consultas` del AI Agent (`localhost:5001`) con contextos representativos del formato real que genera `ContextoAsistente` (montos como decimales planos tras el fix `0a653ba`).

## Batería de consultas reales

### Pregunta general
**P:** ¿Cómo puedes ayudarme a administrar mi negocio?
**R:** *(respuesta natural en español describiendo capacidades reales: monitoreo de inventario y stock mínimo, productos más vendidos, ventas por día, resumen del negocio — sin funciones inventadas)*

### Inventario con datos
**P:** ¿Qué productos tienen poco inventario?
**Contexto:** Harina de trigo 2 disponibles (mín. 5); Azúcar 1 disponible (mín. 3)
**R:** "Los productos que tienen poco inventario son Harina de trigo y Azúcar, ya que están bajo el stock mínimo."

### Inventario sin productos bajo el mínimo
**P:** ¿Hay productos bajo el stock mínimo?
**Contexto:** "Sin productos bajo el stock mínimo."
**R:** "No hay productos bajo el stock mínimo."

**Nota:** la variante "¿Qué productos tienen poco inventario?" con lista vacía sigue devolviendo el fallback en el modelo de 3B — limitación conocida; por eso la pregunta sugerida del frontend usa el phrasing "stock mínimo" (commit `a088cf4`).

### Ventas con datos
**P:** ¿Cuánto vendí durante el mes?
**Contexto:** Ventas del mes: 1500.00 (25 ventas)
**R:** "Durante el mes vendiste 1500.00." ✅ (con el formato anterior `RD$1,500.00` el modelo respondía 500.00 — bug corregido en `0a653ba`)

### Efectivo sin desglose de pagos
**P:** ¿Cuánto se vendió hoy en efectivo?
**Contexto:** solo total de ventas, sin métodos de pago
**R:** "No tengo información suficiente en el contexto proporcionado para responder a esa pregunta." ✅ (fallback exacto, sin texto adicional)

### Efectivo con desglose
**P:** ¿Cuánto se vendió hoy en efectivo?
**Contexto:** Efectivo hoy: 100.00 / Tarjeta hoy: 50.00
**R:** "Se vendió hoy 100.00 en efectivo." ✅

### Dato realmente ausente
**P:** ¿Cuánto gasté en proveedores este mes?
**Contexto:** sin datos de gastos
**R:** Fallback exacto ✅

## Resultados de pruebas automatizadas

- Backend: **119/119** tests (`dotnet test`, Release; incluye `ContextoAsistenteTests` con aislamiento por `negocio_id` en PostgreSQL desechable).
- AI Agent: **8/8** tests (`Sense.AiAgent.Tests`, `HttpMessageHandler` falso).
- Frontend: **53/53** tests; `npm run build` y `npm run lint` sin errores.

## Pendiente

- Capturas de pantalla de consultas reales desde la interfaz `/asistente` (requieren sesión autenticada del equipo; se registrarán junto a la evidencia de RFC-019).
