# Reporte de pruebas — SENSE

RFC: RFC-018 · Estrategia de pruebas: [`docs/pruebas.md`](../pruebas.md) (RFC-008)

| Dato | Valor |
|---|---|
| Versión probada | Candidata `v1.0.0-rc.1` (`af48efc`), 2026-12-11. Las pruebas manuales se hicieron entre el 2026-12-09 y el 2026-12-11 sobre `develop`; desde `v0.3.0` solo cambió documentación |
| Run sobre la candidata | [Release 48717313129](https://github.com/rachelitab2/SENSE/actions/runs/48717313129): validación completa del CI en verde |
| Elaborado por | Tomás |

> Primera versión del reporte: 2026-12-10 sobre `e057196` (mismos resultados automatizados).

## 1. Pruebas automatizadas

Ejecución local del 2026-12-11 sobre la etiqueta `v1.0.0-rc.1`. El backend usó un PostgreSQL 18 local
(`SENSE_TEST_POSTGRES`); en el CI usa un contenedor `postgres:17-alpine` (Testcontainers).

| Componente | Herramienta | Pruebas | Resultado | Cobertura |
|---|---|---|---|---|
| Backend (`Sense.Api.Tests`) | xUnit, `WebApplicationFactory`, PostgreSQL real | 119 | 119 superadas, 0 fallidas | Líneas 74,0 % · ramas 54,6 % |
| AI Agent (`Sense.AiAgent.Tests`) | xUnit con un `HttpMessageHandler` falso (simula Ollama) | 8 | 8 superadas, 0 fallidas | No configurada |
| Frontend | Vitest, Testing Library y jsdom | 53 | 53 superadas, 0 fallidas | No configurada |
| **Total** | | **180** | **180 superadas** | |

Además: `npm run lint` sin errores y `npm run build` correcto.

### Detalle por área

| Área del MVP | RFC | Backend | Frontend | Qué se comprueba |
|---|---|---|---|---|
| Salud y configuración | RFC-004, RFC-006 | 2 métodos (4 casos) | — | `/api/health`, base de datos no configurada o inaccesible |
| Usuarios y negocios | RFC-010 | 15 métodos | 15 (`App`, `api.js`) | Registro, login, token inválido, 401, contraseñas con hash, aislamiento entre negocios |
| Productos e inventario | RFC-011 | 15 métodos | 11 | CRUD, categorías, inventario, validaciones, aislamiento |
| Ventas | RFC-012 | 20 métodos | 15 | Venta en una transacción, stock insuficiente (409), concurrencia, historial |
| Importación | RFC-014 | 23 métodos | 9 | CSV y Excel, validación por fila, errores, plantilla |
| Dashboard, reportes y alertas | RFC-013 | 11 métodos | — | Resumen, ventas por día, más vendidos, bajo inventario, aislamiento |
| Asistente | RFC-015 | 10 métodos | 3 | Cliente del AI Agent, contexto solo del negocio del token, endpoint |
| AI Agent | RFC-015 | 8 métodos (servicio aparte) | — | Respuesta, errores, JSON inválido, `<think>`, timeout, cancelación |

Los métodos con `[Theory]` ejecutan varios casos; por eso el total (119) supera la suma de métodos.

### En el CI

Cada push y cada PR ejecutan las tres suites (RFC-007, RFC-008). Del inicio del proyecto
al 2026-12-11 hubo **104 ejecuciones del CI**: 93 en verde, 7 fallidas y 4 canceladas por un push
posterior. Además, las 3 ejecuciones de `release.yml` (`v0.2.0`, `v0.3.0` y `v1.0.0-rc.1`), que
repiten el CI completo, terminaron en verde. Los fallos fueron:

| Run | Fecha | Causa | Resolución |
|---|---|---|---|
| [47407839541](https://github.com/rachelitab2/SENSE/actions/runs/47407839541), [47410397873](https://github.com/rachelitab2/SENSE/actions/runs/47410397873), [47437705735](https://github.com/rachelitab2/SENSE/actions/runs/47437705735) | 2026-12-04 | `docker compose`: *empty compose file*; el workflow llegó antes que el Compose | Integrar RFC-006 (#21) y reintegrar el workflow en `develop` (#23) |
| 3 runs de `feature/frontend-nginx-rfc006` | 2026-12-08 | Fallos en la rama durante el desarrollo de RFC-005 | Corregidos en la rama; el PR #25 se integró con el CI en verde |
| [48222126042](https://github.com/rachelitab2/SENSE/actions/runs/48222126042) | 2026-12-09 | **Fallo provocado a propósito** para demostrar que el CI detecta una prueba rota | Revertido en el commit siguiente (RFC-008) |

## 2. Pruebas manuales: criterios de aceptación del MVP

Criterios de [`docs/alcance-mvp.md`](../alcance-mvp.md) §6.

| # | Criterio | Pasos | Resultado esperado | Resultado obtenido | Evidencia |
|---|---|---|---|---|---|
| 1 | El usuario puede acceder a la plataforma | Registrar un negocio, cerrar sesión, iniciar sesión; probar una contraseña incorrecta | Entra al dashboard; con la contraseña incorrecta ve un mensaje y no entra | ✅ Correcto | [Registro](pruebas/RFC-010_registro-validacion.jpg) · [Dashboard tras registro](pruebas/RFC-010_dashboard-tras-registro.jpg) · [Contraseña incorrecta](pruebas/RFC-010_login-contrasena-incorrecta.jpg) |
| 2 | Se pueden registrar y consultar productos | Crear productos con categoría, precio, existencias y mínimo; buscarlos | Aparecen en el catálogo con su inventario | ✅ Correcto | [Productos](pruebas/productos.png) · [Manual: nuevo producto](../img/manual/05-nuevo-producto.jpg) |
| 3 | Se pueden registrar ventas | Armar una venta con varios productos y registrarla; revisar el inventario y el historial | Se guarda la venta, baja el inventario y aparece en el historial | ✅ Correcto | [Inventario antes](pruebas/RFC-012_1-inventario-antes.jpg) · [Venta](pruebas/RFC-012_2-venta-armada.jpg) · [Registrada](pruebas/RFC-012_3-venta-registrada.jpg) · [Inventario después](pruebas/RFC-012_4-inventario-despues.jpg) · [Historial](pruebas/RFC-012_5-historial.jpg) |
| 4 | Se puede incorporar información por los mecanismos previstos | Registro manual (criterios 2 y 3) e importación de la plantilla CSV y de un archivo con errores | Los datos válidos se guardan; los errores se muestran por fila sin guardar nada | ✅ Correcto | [Importación correcta](pruebas/importacion-correcta.jpg) · [Importación con errores](pruebas/importacion-errores.jpg) |
| 5 | El dashboard muestra información registrada | Con 10 productos y 12 ventas registradas, abrir el dashboard | Indicadores, ventas por día, más vendidos y alertas de bajo inventario con esos datos | ✅ Correcto (ver nota 1) | [Dashboard 1](pruebas/RFC-018_dashboard-con-datos-1_2026-12-10.jpg) · [Dashboard 2](pruebas/RFC-018_dashboard-con-datos-2_2026-12-10.jpg) · [Validación de la API](pruebas/RFC-013-validacion.md) |
| 6 | El asistente responde con información del negocio | Preguntar por las ventas y los productos con bajo inventario | Respuesta en español basada solo en los datos del negocio; si falta el dato, lo dice sin inventarlo | ✅ Correcto contra el AI Agent; faltan las capturas de la interfaz (ver nota 2) | [Validación del asistente](pruebas/RFC-015-validacion.md) |
| 7 | Los componentes se ejecutan con Docker Compose | Instalación en limpio siguiendo `docs/instalacion.md` | Los cinco servicios en `healthy` y la aplicación accesible | ✅ Correcto con observaciones (ver nota 3) | [Prueba de instalación](instalacion.md) · [Docker](docker/README.md) |

**Notas**

1. **Dashboard.** La evidencia de RFC-013 se tomó con un negocio sin datos (todo en 0). Para
   este criterio se repitió el 2026-12-10 con `npm run dev`, la API y un PostgreSQL local: el
   negocio de prueba "Colmado La Esquina" con 10 productos y 12 ventas registradas por la API.
   Para que la gráfica mostrara varios días, se cambió en la base de datos la fecha de 10 de
   esas ventas a días anteriores. Observación para RFC-013: con anchos de 1280 a 1440 px los
   importes largos (por ejemplo `RD$16,759.00`) se parten en dos líneas dentro de las tarjetas.
2. **Asistente.** Rachel lo validó el 2026-12-10 con Docker Compose y el modelo real (`qwen2.5:3b`):
   7 consultas enviadas directamente al AI Agent con contextos del formato que genera el backend.
   El asistente respondió en español con los datos del contexto y, cuando el dato no existía,
   respondió que no tenía información suficiente. La validación encontró y corrigió un defecto:
   con montos como `RD$1,500.00` el modelo respondía 500.00, y desde `0a653ba` el backend envía
   los montos sin formato. Limitación conocida: con la lista vacía, el modelo no responde bien a
   "¿qué productos tienen poco inventario?", así que la pregunta sugerida usa "stock mínimo".
   Falta la captura desde `/asistente`, que se tomará con la demo de RFC-019; se guardará como
   `pruebas/RFC-015_asistente-respuesta_<fecha>.png`.
3. **Docker Compose.** La prueba de instalación (Rachel, 2026-12-10, commit `7b350ed`) funcionó,
   pero con asistencia y tras ajustar puertos y nombres de recursos; RFC-016 los documentó
   (PR #55). Falta una validación independiente que siga solo la guía.

## 3. Resumen

| Tipo | Resultado |
|---|---|
| Pruebas automatizadas | 180 de 180 superadas sobre `v1.0.0-rc.1`; validación del CI en verde en su release |
| Criterios del MVP | 7 de 7 con evidencia; al asistente le faltan las capturas de la interfaz |
| Defectos abiertos | Importes que se parten en las tarjetas del dashboard (visual, menor). Respuesta del asistente a "poco inventario" con la lista vacía (limitación del modelo, mitigada) |
