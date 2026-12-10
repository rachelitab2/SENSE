# RFC-012: Registro e historial de ventas

| Campo | Valor |
|---|---|
| **ID** | RFC-012 |
| **Estado** | Implementada e integrada |
| **Tipo** | Funcional |
| **Prioridad** | Alta |
| **Tamaño estimado** | M |
| **Requisito que cubre** | Entrega 2: #1 Versión final funcional (MVP 3.4) |
| **Solicitante** | Equipo SENSE |
| **Responsable** | Elian |
| **Revisor** | Tomas |
| **Fecha** | 2026-12-05 |
| **Fecha objetivo** | 2026-12-09 |
| **Issue de implementación** | SENSE-42 (#42) |
| **Rama** | `feature/SENSE-42-ventas` → `develop` |
| **Depende de** | RFC-010, RFC-011 |
| **Línea base afectada** | BL-002 (v1.0.0) |

## Motivo
El MVP (§3.4) exige registrar ventas y consultar su historial. Las tablas `ventas` y
`detalle_ventas` existen, pero no hay lógica que las use ni que descuente el inventario.

## Alcance
Incluido:
- Backend:
  - `POST /api/ventas`: recibe una lista de `{producto_id, cantidad}`. En **una sola transacción**:
    toma `precio_venta` del producto, inserta la venta y su detalle, calcula el `total`,
    descuenta `inventarios.cantidad` y registra el `usuario_id` del token.
  - Si algún producto no tiene existencias suficientes, la venta completa se rechaza con 409 e indica qué producto falló.
  - `GET /api/ventas?desde=&hasta=`: historial paginado, del más reciente al más antiguo.
  - `GET /api/ventas/{id}`: venta con su detalle.
- Frontend:
  - Página Nueva venta: buscar producto, agregar líneas, ver el subtotal y el total y confirmar.
  - Página Historial: tabla con filtro de fechas y detalle de cada venta.
- Pruebas: venta correcta (descuenta el stock), stock insuficiente (409 y nada cambia), total correcto y aislamiento por negocio.

Fuera de alcance:
- Anular o devolver ventas.
- Facturación electrónica e impuestos (fuera del MVP).
- Gastos (la tabla existe, pero no está en las funcionalidades del MVP).

## Elementos de configuración afectados
| Elemento | Ruta | Acción |
|---|---|---|
| Controlador | `backend/Sense.Api/Controllers/VentasController.cs` | Nuevo |
| Acceso a datos | `backend/Sense.Api/Data/` | Nuevo |
| Páginas | `frontend/src/pages/Ventas*.jsx` | Nuevo |
| Pruebas | `backend/Sense.Api.Tests/VentasTests.cs` | Nuevo |

## Impacto
El dashboard (RFC-013) y el asistente (RFC-015) calculan sus indicadores a partir de las ventas.

## Riesgos
| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| Dos ventas simultáneas dejan el stock negativo | Baja | Media | `UPDATE ... SET cantidad = cantidad - @n WHERE cantidad >= @n` dentro de la transacción; el `CHECK (cantidad >= 0)` de la tabla también lo impide |
| El cliente envía un precio manipulado | Media | Alta | El precio se lee siempre de la base de datos, nunca del cuerpo |

## Plan de implementación
1. Crear el Issue y la rama desde `develop` (después de RFC-011).
2. Implementar el servicio transaccional con pruebas.
3. Implementar las pantallas.
4. Abrir el PR con `Closes #XX` y `RFC-012`.

## Reversión
Revertir el PR.

## Notas de implementación
### Backend
| Punto del alcance | Resultado |
|---|---|
| `POST /api/ventas` | Recibe `{ lineas: [{ productoId, cantidad }] }`. En una sola transacción descuenta el inventario, inserta la venta y su detalle, calcula el `total` y registra el `usuario_id` del token. Responde 201 con la venta completa |
| Stock insuficiente | La venta completa se rechaza con 409; el detalle del error nombra el producto (`productoId`, existencias disponibles y solicitadas). No cambia ni el inventario ni las ventas |
| Producto no vendible | Producto inexistente, de otro negocio o dado de baja: 400 y no se aplica nada |
| Precio | Se lee de `productos.precio_venta` dentro de la transacción; si el cuerpo trae precios o total, se ignoran |
| Total | Suma de los subtotales que calcula la base de datos (`cantidad × precio_unitario`, redondeado a 2 decimales) |
| `GET /api/ventas` | Historial del más reciente al más antiguo. Parámetros: `desde` y `hasta` (fecha y hora ISO 8601, inclusivos), `pagina` (1 o más) y `tamano` (1 a 100, por defecto 20). Responde `items`, `pagina`, `tamanoPagina`, `totalVentas` y `totalPaginas` |
| `GET /api/ventas/{id}` | La venta con su detalle (producto, cantidad, precio unitario y subtotal); 404 si no es del negocio |
| Aislamiento | El negocio y el usuario salen del token; un negocio no ve ni vende los productos de otro |
| Pruebas | 24 pruebas nuevas en `Sense.Api.Tests/VentasTests.cs` sobre PostgreSQL real |

Decisiones tomadas durante la implementación:
- **Descuento atómico**: cada producto se descuenta con `UPDATE ... SET cantidad = cantidad - @n
  WHERE cantidad >= @n` dentro de la transacción, como pide el análisis de riesgos. Una prueba
  lanza 8 ventas simultáneas de la última unidad y comprueba que solo se concretan las que
  tienen existencias y que el inventario nunca queda negativo.
- **Sin interbloqueos**: los productos de una venta se procesan ordenados por `id`, de modo
  que dos ventas simultáneas bloquean las filas siempre en el mismo orden.
- **Un producto repetido** en la solicitud se suma en una sola línea.
- **Fechas con hora**: `desde` y `hasta` son instantes ISO 8601. El frontend envía el inicio
  y el final del día en la hora del navegador, así una venta de las 8 p. m. aparece en su día.

### Frontend
| Punto del alcance | Resultado |
|---|---|
| Nueva venta (`/ventas/nueva`) | Búsqueda de productos, líneas con cantidad editable, subtotal por línea, total y botón «Confirmar venta». Tras registrar muestra el resumen y permite empezar otra venta |
| Validaciones en pantalla | Un producto agotado no se puede agregar; una cantidad vacía, cero o mayor que la existencia bloquea la confirmación. Si el servidor rechaza la venta (409), muestra su mensaje y conserva las líneas |
| Historial (`/ventas`) | Tabla con fecha, quién atendió, número de productos y total; filtro «Desde» y «Hasta», paginación y ventana con el detalle de cada venta |
| Pruebas | 15 pruebas de Vitest con un servidor falso en memoria (`Ventas.test.jsx`) |

Verificación manual con `docker compose up -d --build database backend frontend`: venta de
dos productos (el inventario bajó en la cantidad vendida), venta rechazada por stock
insuficiente sin cambios y venta con cantidad decimal (2,5 × 95,50 = 238,75).

## Pruebas y criterios de aceptación
- [x] Se registra una venta de varios productos y el inventario baja en la cantidad vendida.
- [x] Una venta sin stock suficiente se rechaza y no cambia nada en la base de datos.
- [x] El historial filtra por fechas y muestra el detalle.
- [x] Pruebas automatizadas en verde en el CI.

## Evidencia requerida
Capturas de una venta, del inventario antes y después, y resultados de las pruebas, en `docs/evidencias/pruebas/`.

Entregadas en [`docs/evidencias/pruebas/README.md`](../evidencias/pruebas/README.md#evidencias-de-ventas-rfc-012): venta, inventario antes y después, historial y el rechazo por stock insuficiente (409). Los resultados de las pruebas automatizadas están en [`docs/pruebas.md`](../pruebas.md) y en el CI.

## Trazabilidad
| Elemento | Referencia |
|---|---|
| Issue | SENSE-42 (#42) |
| Pull Request | #44 |
| Commit de merge | `13dcfe4e5d17df0b9571a33ccc1b48d6e90ecdb5` |
| Ejecución de CI | Comprobaciones aprobadas en el PR #44; [run en `develop`](https://github.com/rachelitab2/SENSE/actions/runs/48458149946) en verde |
| Versión / etiqueta | `v0.3.0` (planificada en RFC-017) |

## Aprobación
| Rol | Nombre | Decisión | Fecha |
|---|---|---|---|
| Solicitante | | | |
| Revisor | Tomás | Aprobó el [PR #44](https://github.com/rachelitab2/SENSE/pull/44#pullrequestreview-6272653908) | 2026-12-10 |
