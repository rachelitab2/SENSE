# RFC-011: Productos, categorías e inventario

| Campo | Valor |
|---|---|
| **ID** | RFC-011 |
| **Estado** | Implementada e integrada |
| **Tipo** | Funcional |
| **Prioridad** | Alta |
| **Tamaño estimado** | L |
| **Requisito que cubre** | Entrega 2: #1 Versión final funcional (MVP 3.3) |
| **Solicitante** | Equipo SENSE |
| **Responsable** | Elian |
| **Revisor** | Rachel |
| **Fecha** | 2026-12-05 |
| **Fecha objetivo** | 2026-12-09 |
| **Issue de implementación** | SENSE-36 (#36) |
| **Rama** | `feature/SENSE-36-productos-inventario` → `develop` |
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

## Notas de implementación
### Backend
| Punto del alcance | Resultado |
|---|---|
| `/api/categorias` | `GET`, `POST`, `PUT /{id}` y `DELETE /{id}`. Nombre repetido en el negocio: 409. Al eliminar una categoría, sus productos quedan sin categoría |
| `/api/productos` | `GET` (activos; `buscar` por nombre o código y `categoriaId`), `GET /{id}`, `POST`, `PUT /{id}` y `DELETE /{id}` |
| Inventario | Al crear un producto se crea su fila en `inventarios` en la misma transacción. `PUT /api/productos/{id}/inventario` ajusta cantidad y mínimo. La respuesta incluye `bajoStock` (cantidad menor o igual al mínimo) |
| Eliminar | Con ventas en `detalle_ventas` se marca `activo = false`; sin ventas se borra (el inventario se borra en cascada). Un producto dado de baja deja de aparecer y responde 404 |
| Validaciones | Nombre obligatorio, precio entre 0 y 9 999 999 999,99, cantidades 0 o más: 400. Código repetido en el negocio: 409. Categoría de otro negocio: 400 |
| Aislamiento | El `negocio_id` sale del token y toda consulta lo filtra; un producto o categoría de otro negocio responde 404 |
| Pruebas | 20 pruebas nuevas en `Sense.Api.Tests/ProductosTests.cs` sobre PostgreSQL real |

Decisiones tomadas durante la implementación:
- **Dos clases de datos para el producto**: crear recibe cantidad inicial y mínimo; editar no
  toca el inventario, que se ajusta en `/inventario`.
- **La búsqueda usa `position()` y no `ILIKE`**, para que un `%` o un `_` escritos por el
  usuario no actúen como comodines.
- **Códigos opcionales**: varios productos sin código pueden coexistir (la restricción
  única de la base de datos ignora los valores nulos).
- **Reutilización por el RFC-014**: el acceso a datos está en `Data/ProductoRepository.cs`
  para que la importación lo reutilice, como pide el análisis de riesgos.

### Frontend
| Punto del alcance | Resultado |
|---|---|
| Página Productos (`/productos`) | Tabla con código, categoría, precio, existencia, mínimo y estado; búsqueda con espera de 250 ms y filtro por categoría |
| Bajo stock | Insignia «Bajo stock» y fila resaltada cuando la existencia es menor o igual al mínimo |
| Crear y editar | Ventana con validación en el navegador y errores de la API junto a cada campo; un código repetido se muestra en el campo Código. Al editar, si cambia la cantidad o el mínimo, se llama también a `/inventario` |
| Eliminar | Ventana de confirmación que avisa de que un producto con ventas se da de baja |
| Categorías | Ventana para crear, renombrar y eliminar categorías |
| Pruebas | 11 pruebas de Vitest con un servidor falso en memoria (`Productos.test.jsx`) |

Verificación manual con `docker compose up -d --build database backend frontend`:
registro de un negocio, alta de productos, categorías, aviso de bajo stock y código
repetido (409) a través del proxy de Nginx.

## Pruebas y criterios de aceptación
- [x] Se crea, edita, busca y elimina un producto desde la interfaz.
- [x] Los productos se pueden asignar a una categoría y filtrar por ella.
- [x] Un producto con cantidad menor o igual a su mínimo aparece marcado.
- [x] Un código repetido devuelve un error claro.
- [x] Pruebas automatizadas de CRUD y de aislamiento en verde en el CI.

## Evidencia requerida
Capturas de la pantalla de productos y resultados de las pruebas, en `docs/evidencias/pruebas/`.

## Trazabilidad
| Elemento | Referencia |
|---|---|
| Issue | SENSE-36 (#36) |
| Pull Request | #41 |
| Commit de merge | `044a919fd1ef2a164c869a768aa6b515011a1387` |
| Ejecución de CI | Comprobaciones aprobadas en el PR #41; [run en `develop`](https://github.com/rachelitab2/SENSE/actions/runs/48451697684) en verde |
| Versión / etiqueta | `v0.3.0` (planificada en RFC-017) |

## Aprobación
| Rol | Nombre | Decisión | Fecha |
|---|---|---|---|
| Solicitante | | | |
| Revisor | Rachel | Comentó el [PR #41](https://github.com/rachelitab2/SENSE/pull/41#pullrequestreview-6270764938) | 2026-12-09 |
| Autorización | Tomás | [Aprobado](https://github.com/rachelitab2/SENSE/issues/36#issuecomment-7563032207) | 2026-12-09 |
