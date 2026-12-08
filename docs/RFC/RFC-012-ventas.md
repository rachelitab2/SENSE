# RFC-012: Registro e historial de ventas

| Campo | Valor |
|---|---|
| **ID** | RFC-012 |
| **Estado** | Propuesta |
| **Tipo** | Funcional |
| **Prioridad** | Alta |
| **Tamaño estimado** | M |
| **Requisito que cubre** | Entrega 2: #1 Versión final funcional (MVP 3.4) |
| **Solicitante** | Equipo SENSE |
| **Responsable** | Elian |
| **Revisor** | Tomas |
| **Fecha** | 2026-12-05 |
| **Fecha objetivo** | 2026-12-09 |
| **Issue de implementación** | _Por crear_ |
| **Rama** | `feature/SENSE-XX-ventas` → `develop` |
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

## Pruebas y criterios de aceptación
- [ ] Se registra una venta de varios productos y el inventario baja en la cantidad vendida.
- [ ] Una venta sin stock suficiente se rechaza y no cambia nada en la base de datos.
- [ ] El historial filtra por fechas y muestra el detalle.
- [ ] Pruebas automatizadas en verde en el CI.

## Evidencia requerida
Capturas de una venta, del inventario antes y después, y resultados de las pruebas, en `docs/evidencias/pruebas/`.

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
