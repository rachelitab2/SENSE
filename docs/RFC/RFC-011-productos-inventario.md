# RFC-011: Productos, categorías e inventario

| Campo | Valor |
|---|---|
| **ID** | RFC-011 |
| **Estado** | Propuesta |
| **Tipo** | Funcional |
| **Prioridad** | Alta |
| **Tamaño estimado** | L |
| **Requisito que cubre** | Entrega 2: #1 Versión final funcional (MVP 3.3) |
| **Solicitante** | Equipo SENSE |
| **Responsable** | Elian |
| **Revisor** | Rachel |
| **Fecha** | 2026-12-05 |
| **Fecha objetivo** | 2026-12-09 |
| **Issue de implementación** | _Por crear_ |
| **Rama** | `feature/SENSE-XX-productos-inventario` → `develop` |
| **Depende de** | RFC-010 |
| **Línea base afectada** | BL-002 (v1.0.0) |

## Motivo
El MVP (§3.3) exige registrar, consultar, modificar y eliminar productos, organizarlos
por categoría y definir existencias y mínimos. Las tablas `productos`, `categorias` e
`inventarios` ya existen (RFC-003), pero no hay API ni pantallas.

## Alcance
Incluido:
- Backend (todo filtrado por el `negocio_id` del token):
  - Categorías: `GET`, `POST`, `PUT /{id}`, `DELETE /{id}` en `/api/categorias`.
  - Productos: `GET /api/productos` (búsqueda por nombre o código, filtro por categoría),
    `GET /{id}`, `POST`, `PUT /{id}`, `DELETE /{id}`.
  - Al crear un producto se crea su fila en `inventarios` (cantidad inicial y `stock_minimo`).
  - `PUT /api/productos/{id}/inventario`: ajustar la cantidad y el mínimo.
  - Eliminar un producto con ventas lo marca `activo = false` en lugar de borrarlo (para no romper `detalle_ventas`).
  - Validaciones: nombre obligatorio, precio ≥ 0, código único por negocio (409 si se repite).
- Frontend:
  - Página Productos: tabla con búsqueda y filtro, indicador de bajo stock, formulario para crear y editar, y confirmación al eliminar.
  - Gestión de categorías (modal o página sencilla).
- Pruebas: CRUD, código duplicado (409), validaciones (400) y aislamiento por negocio.

Fuera de alcance:
- Proveedores (la tabla existe, pero no está en el MVP).
- Historial de movimientos de inventario.

## Elementos de configuración afectados
| Elemento | Ruta | Acción |
|---|---|---|
| Controladores | `backend/Sense.Api/Controllers/ProductosController.cs`, `CategoriasController.cs` | Nuevo |
| Acceso a datos | `backend/Sense.Api/Data/` | Nuevo |
| Páginas | `frontend/src/pages/Productos*.jsx` | Nuevo |
| Pruebas | `backend/Sense.Api.Tests/ProductosTests.cs`, pruebas del frontend | Nuevo |

## Impacto
Ventas (RFC-012), dashboard (RFC-013), importación (RFC-014) y asistente (RFC-015) leen estos datos.

## Riesgos
| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| Borrar un producto con ventas rompe la integridad | Media | Alta | Baja lógica (`activo = false`) |
| Choque con RFC-014, que también inserta productos | Media | Media | RFC-014 reutiliza el servicio de productos de esta RFC |

## Plan de implementación
1. Crear el Issue y la rama desde `develop` (después de RFC-010).
2. Implementar el backend con pruebas.
3. Implementar las pantallas.
4. Abrir el PR con `Closes #XX` y `RFC-011`.

## Reversión
Revertir el PR. No hay cambios de esquema.

## Pruebas y criterios de aceptación
- [ ] Se crea, edita, busca y elimina un producto desde la interfaz.
- [ ] Los productos se pueden asignar a una categoría y filtrar por ella.
- [ ] Un producto con cantidad menor o igual a su mínimo aparece marcado.
- [ ] Un código repetido devuelve un error claro.
- [ ] Pruebas automatizadas de CRUD y de aislamiento en verde en el CI.

## Evidencia requerida
Capturas de la pantalla de productos y resultados de las pruebas, en `docs/evidencias/pruebas/`.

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
