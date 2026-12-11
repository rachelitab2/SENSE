# Referencia de la API de SENSE

RFC-016 · Backend: ASP.NET Core (.NET 10) · Código: [`backend/Sense.Api/Controllers/`](../backend/Sense.Api/Controllers)

Esta guía describe cada endpoint del backend: método, ruta, autenticación, cuerpo y respuestas.
El servicio de IA es independiente y se describe al final.

## Convenciones

| Tema | Regla |
|---|---|
| Dirección base | `http://localhost:5000` con Docker Compose (también por `http://localhost:3000/api/...`, que Nginx reenvía al backend) y `http://localhost:5243` con `dotnet run`. Todas las rutas empiezan por `/api` |
| Formato | JSON en minúsculas iniciales (`precioVenta`, `categoriaId`), salvo la importación, que recibe un archivo |
| Autenticación | Cabecera `Authorization: Bearer <token>`. El token se obtiene en `/api/auth/registro` o `/api/auth/login`. Todos los endpoints lo exigen salvo los marcados como **Pública** |
| Negocio | Sale siempre del token, nunca del cuerpo ni de la URL. Cada negocio solo ve y modifica sus datos; un recurso de otro negocio responde `404` |
| Errores | `application/problem+json` con `title` y `detail`. Los errores de validación de campos añaden `errors` (campo → mensajes) |
| Dinero y cantidades | Números decimales con punto. Precios y costos: 2 decimales. Cantidades: hasta 3 decimales |
| Fechas | ISO 8601 en UTC (`2026-12-09T15:30:00Z`), salvo los reportes, que usan `yyyy-MM-dd` |

Códigos de respuesta comunes:

| Código | Significa |
|---|---|
| `400` | Datos inválidos (campo faltante, fuera de rango, parámetro mal formado) |
| `401` | Falta el token, es inválido o expiró |
| `404` | El recurso no existe en el negocio del usuario |
| `409` | Conflicto con el estado actual (código o correo repetido, stock insuficiente) |
| `503` | Falta una dependencia: base de datos o `Jwt__Secret` sin configurar, o PostgreSQL caído |

## Índice

| Módulo | Endpoints |
|---|---|
| [Salud](#salud) | `GET /api/health`, `GET /api/health/database` |
| [Autenticación](#autenticación) | `POST /api/auth/registro`, `POST /api/auth/login`, `GET /api/auth/yo` |
| [Categorías](#categorías) | `GET`, `POST /api/categorias`; `PUT`, `DELETE /api/categorias/{id}` |
| [Productos e inventario](#productos-e-inventario) | `GET`, `POST /api/productos`; `GET`, `PUT`, `DELETE /api/productos/{id}`; `PUT /api/productos/{id}/inventario` |
| [Ventas](#ventas) | `POST`, `GET /api/ventas`; `GET /api/ventas/{id}` |
| [Importación](#importación) | `POST /api/importaciones/productos`; `GET /api/importaciones/productos/plantilla` |
| [Dashboard, reportes y alertas](#dashboard-reportes-y-alertas) | `GET /api/dashboard/resumen`; `GET /api/reportes/ventas-por-dia`; `GET /api/reportes/productos-mas-vendidos`; `GET /api/alertas/bajo-inventario` |
| [Asistente](#asistente) | `POST /api/asistente/consultas` |
| [Servicio de IA](#servicio-de-ia) | `GET /health`, `POST /api/consultas` (servicio aparte) |

---

## Salud

Públicos. Los usan el `healthcheck` de Docker y el CI.

| Método y ruta | Respuesta |
|---|---|
| `GET /api/health` | `200` `{ "status": "ok", "service": "sense-api" }` |
| `GET /api/health/database` | `200` `{ "status": "ok" }`; `503` con `status` `not_configured` (falta la cadena de conexión) o `unavailable` (PostgreSQL no responde) |

## Autenticación

RFC-010. El token JWT (HMAC-SHA256) lleva los claims `sub`, `negocio_id`, `rol`, `name` y `email`, y
expira a las `Jwt__ExpiraHoras` horas (8 por defecto).

### `POST /api/auth/registro` — Pública

Crea un negocio y su usuario propietario.

```json
{ "nombreNegocio": "Colmado Ana", "nombre": "Ana Pérez", "email": "ana@ejemplo.com", "password": "Clave-Segura-123" }
```

| Campo | Regla |
|---|---|
| `nombreNegocio`, `nombre` | Obligatorios, hasta 150 caracteres |
| `email` | Obligatorio, correo válido, hasta 254 caracteres. No distingue mayúsculas |
| `password` | Obligatoria, de 8 a 100 caracteres |

Respuestas: `201` con `AuthResponse`; `400` datos inválidos; `409` el correo ya tiene cuenta; `503` sin `Jwt__Secret`.

```json
{
  "token": "eyJhbGciOiJIUzI1NiIs...",
  "expiraEn": "2026-12-09T23:30:00+00:00",
  "usuario": { "id": 1, "nombre": "Ana Pérez", "email": "ana@ejemplo.com", "rol": "propietario",
               "negocio": { "id": 1, "nombre": "Colmado Ana" } }
}
```

### `POST /api/auth/login` — Pública

Cuerpo: `{ "email": "...", "password": "..." }`. Respuestas: `200` con `AuthResponse`; `400` datos inválidos;
`401` correo o contraseña incorrectos (el mismo mensaje en ambos casos, para no revelar qué correos existen).

### `GET /api/auth/yo`

Datos del usuario autenticado y de su negocio. `200` con el objeto `usuario` de `AuthResponse`;
`401` si no hay token, es inválido o el usuario ya no existe.

## Categorías

RFC-011. Los nombres son únicos por negocio.

| Método y ruta | Cuerpo | Respuestas |
|---|---|---|
| `GET /api/categorias` | — | `200` lista de `{ "id", "nombre" }` |
| `POST /api/categorias` | `{ "nombre": "Granos" }` (obligatorio, hasta 100 caracteres) | `201` la categoría creada; `400`; `409` ya existe una con ese nombre |
| `PUT /api/categorias/{id}` | `{ "nombre": "..." }` | `200` la categoría; `404`; `409` nombre repetido |
| `DELETE /api/categorias/{id}` | — | `204`; `404`. Sus productos quedan sin categoría |

## Productos e inventario

RFC-011. Cada producto tiene su fila de inventario (cantidad y stock mínimo). Los productos dados de baja
no aparecen en ningún listado.

Objeto `Producto`:

```json
{
  "id": 10, "codigo": "ARR-001", "nombre": "Arroz Selecto 5 lb",
  "categoriaId": 3, "categoriaNombre": "Granos",
  "precioVenta": 150.00, "costo": 120.00, "activo": true,
  "cantidad": 20, "stockMinimo": 5, "bajoStock": false
}
```

`bajoStock` es `true` cuando `cantidad <= stockMinimo`.

| Método y ruta | Cuerpo o parámetros | Respuestas |
|---|---|---|
| `GET /api/productos` | Opcionales: `buscar` (texto en el nombre o el código, sin distinguir mayúsculas) y `categoriaId` | `200` lista de `Producto`, ordenada por nombre |
| `GET /api/productos/{id}` | — | `200` `Producto`; `404` |
| `POST /api/productos` | Ver abajo | `201` `Producto` (crea también su inventario); `400`; `409` código en uso |
| `PUT /api/productos/{id}` | `nombre`, `codigo`, `categoriaId`, `precioVenta`, `costo` | `200` `Producto`; `400`; `404`; `409` código en uso |
| `PUT /api/productos/{id}/inventario` | `{ "cantidad": 15, "stockMinimo": 5 }` | `200` `Producto`; `400`; `404` |
| `DELETE /api/productos/{id}` | — | `204`; `404`. Con ventas registradas se **da de baja** (`activo = false`) para no romper el historial; sin ventas se borra |

Cuerpo de `POST /api/productos`:

| Campo | Regla |
|---|---|
| `nombre` | Obligatorio, hasta 150 caracteres |
| `codigo` | Opcional, hasta 50 caracteres, único por negocio |
| `categoriaId` | Opcional; debe ser una categoría del negocio (si no, `400`) |
| `precioVenta` | Obligatorio, de 0 a 9 999 999 999.99 |
| `costo` | Opcional, mismo rango |
| `cantidadInicial`, `stockMinimo` | Opcionales (0 por defecto), de 0 a 999 999 999.999 |

La cantidad en existencia no se cambia con `PUT /api/productos/{id}`: se ajusta en `/inventario`
o se descuenta al vender.

## Ventas

RFC-012.

### `POST /api/ventas`

Registra una venta y descuenta el inventario en **una sola transacción**.

```json
{ "lineas": [ { "productoId": 10, "cantidad": 2 }, { "productoId": 11, "cantidad": 1.5 } ] }
```

| Regla | Detalle |
|---|---|
| Líneas | De 1 a 200. Cantidad de 0.001 a 999 999 999.999. Un producto repetido se suma en una sola línea |
| Precio | Siempre el actual de la base de datos. Si el cuerpo trae precios o un total, se ignoran |
| Total | Suma de `cantidad × precioUnitario` por línea, con cada subtotal redondeado a 2 decimales |
| Usuario | El `usuarioId` sale del token |

Respuestas:

| Código | Cuándo |
|---|---|
| `201` | La venta registrada (ver `Venta`) |
| `400` | Sin líneas, cantidad inválida, o un producto que no existe, es de otro negocio o está dado de baja |
| `409` | **Stock insuficiente**. La venta completa se rechaza y no cambia nada. El `detail` nombra el producto y trae `productoId` |

Cuando varias ventas compiten por la última unidad, solo se concretan las que tienen existencias:
el inventario nunca queda negativo.

Objeto `Venta`:

```json
{
  "id": 7, "fecha": "2026-12-09T15:42:11Z", "total": 385.00,
  "usuarioId": 1, "usuarioNombre": "Ana Pérez",
  "lineas": [
    { "productoId": 10, "productoNombre": "Arroz Selecto 5 lb", "productoCodigo": "ARR-001",
      "cantidad": 2, "precioUnitario": 150.00, "subtotal": 300.00 },
    { "productoId": 11, "productoNombre": "Jugo de naranja 1 L", "productoCodigo": "JUG-001",
      "cantidad": 1, "precioUnitario": 85.00, "subtotal": 85.00 }
  ]
}
```

### `GET /api/ventas`

Historial, de la venta más reciente a la más antigua.

| Parámetro | Regla |
|---|---|
| `desde`, `hasta` | Opcionales. Fecha y hora ISO 8601; ambos extremos son inclusivos. `desde` no puede ser posterior a `hasta` |
| `pagina` | 1 o más. Por defecto 1 |
| `tamano` | De 1 a 100. Por defecto 20 |

`200`:

```json
{
  "items": [ { "id": 7, "fecha": "2026-12-09T15:42:11Z", "total": 385.00, "usuarioNombre": "Ana Pérez", "lineas": 2 } ],
  "pagina": 1, "tamanoPagina": 20, "totalVentas": 1, "totalPaginas": 1
}
```

`400` si algún parámetro no es válido.

### `GET /api/ventas/{id}`

`200` con la `Venta` y su detalle; `404` si no existe en el negocio.

## Importación

RFC-014. Carga productos desde un archivo CSV o Excel (`.xlsx`).

### `POST /api/importaciones/productos`

Cuerpo `multipart/form-data` con el archivo en el campo **`archivo`**. Parámetro opcional `validar=true`.

| Regla | Detalle |
|---|---|
| Formatos | `.csv` (separador `,`, `;` o tabulador; UTF-8) y `.xlsx` (se lee la primera hoja y el valor calculado de las fórmulas) |
| Límites | 5 MB y 5 000 productos por archivo |
| Columnas | Obligatorias: `codigo`, `nombre`, `precio_venta`. Opcionales: `categoria`, `costo`, `cantidad`, `stock_minimo`. Se ignoran las mayúsculas y las columnas desconocidas |
| Números | Con punto decimal y sin separador de miles. Máximo 2 decimales en precios y 3 en cantidades; nunca negativos |
| Códigos | Únicos dentro del archivo |

Comportamiento:

- **Con `validar=true`:** valida y devuelve el resumen, sin escribir nada. Responde `200` aunque haya errores (vienen en `errores`).
- **Sin `validar`:** si hay algún error no guarda nada y responde `400`. Si no hay errores, crea los productos nuevos y **actualiza por `codigo`** los que ya existen, todo en una transacción. Las categorías que faltan se crean (se comparan sin distinguir mayúsculas).
- Al actualizar, una celda vacía **conserva** el valor actual. Un producto dado de baja se reactiva si su código aparece en el archivo.

Respuesta `200`:

```json
{ "guardado": true, "totalFilas": 3, "nuevos": 2, "actualizados": 1, "categoriasNuevas": 1, "errores": [] }
```

Respuesta `400` con errores de filas (la fila 1 es el encabezado):

```json
{
  "title": "El archivo tiene errores",
  "detail": "Se encontraron 2 errores. No se guardó nada.",
  "status": 400,
  "errores": [
    { "fila": 3, "columna": "nombre", "mensaje": "El nombre es obligatorio." },
    { "fila": 4, "columna": "precio_venta", "mensaje": "«85,00» no es válido: usa punto como separador decimal (por ejemplo 12.50) y sin separador de miles." }
  ]
}
```

Otros códigos: `400` extensión no admitida, archivo vacío, ausente o dañado (sin lista `errores`); `409` otro proceso creó
un código a la vez; `413` el archivo pesa más de 5 MB.

### `GET /api/importaciones/productos/plantilla` — Pública

Descarga una plantilla de ejemplo. Parámetro `formato`: `csv` (por defecto) o `xlsx`; otro valor responde `400`.
Es pública porque no lleva datos de ningún negocio. Copias en [`docs/plantillas/`](plantillas).

## Dashboard, reportes y alertas

RFC-013.

### `GET /api/dashboard/resumen`

Ventas de hoy y del mes (monto y cantidad), productos activos, productos con la cantidad en el mínimo o por debajo,
y el valor del inventario. El valor se calcula **a costo** (`cantidad × costo`, contando solo productos activos).

```json
{
  "ventasHoyMonto": 385.00, "ventasHoyCantidad": 2,
  "ventasMesMonto": 1240.50, "ventasMesCantidad": 9,
  "productosActivos": 4, "valorInventario": 9170.00, "productosBajoMinimo": 1
}
```

### `GET /api/reportes/ventas-por-dia`

| Parámetro | Regla |
|---|---|
| `desde`, `hasta` | Obligatorios, formato `yyyy-MM-dd`. `desde` no puede ser posterior a `hasta` y el rango no puede pasar de 366 días |

`200`: una fila por día del rango, **incluidos los días sin ventas**:

```json
[ { "fecha": "2026-12-08", "cantidadVentas": 0, "montoTotal": 0.00 },
  { "fecha": "2026-12-09", "cantidadVentas": 2, "montoTotal": 385.00 } ]
```

`400` si faltan las fechas, tienen otro formato o el rango no es válido.

Los días se agrupan en la zona horaria `America/Santo_Domingo`, la misma que usa el resumen para «hoy» y «este mes».

### `GET /api/reportes/productos-mas-vendidos`

Los productos con mayor cantidad vendida en un rango de fechas.

| Parámetro | Regla |
|---|---|
| `desde`, `hasta` | Obligatorios, formato `yyyy-MM-dd`, mismas reglas que `ventas-por-dia` (máximo 366 días) |
| `limite` | Opcional, entero mayor que cero. Por defecto `5` |

`200`: ordenados de mayor a menor cantidad (y por nombre si empatan):

```json
[ { "productoId": 21, "nombre": "Aceite 1 L", "cantidadVendida": 11.000 },
  { "productoId": 18, "nombre": "Arroz 5 lb", "cantidadVendida": 10.000 } ]
```

`400` si faltan las fechas, el rango no es válido o `limite` no es mayor que cero.

### `GET /api/alertas/bajo-inventario`

Los productos **activos** cuya existencia es igual o menor que su stock mínimo, ordenados por nombre. Devuelve la
lista de objetos `Producto` (los mismos de `GET /api/productos`, con `cantidad` y `stockMinimo`); `200` con `[]`
si no hay ninguno. Un producto sale de la lista en cuanto se repone por encima de su mínimo.

## Asistente

RFC-015. Pregunta en lenguaje natural sobre el negocio. El backend arma el contexto **solo con los datos del negocio
del token** (resumen del dashboard, ventas de los últimos 30 días, productos bajo el mínimo y más vendidos) y se lo
envía al [servicio de IA](#servicio-de-ia); el modelo responde únicamente con ese contexto.

### `POST /api/asistente/consultas`

```json
{ "pregunta": "¿Qué productos tienen poco inventario?" }
```

| Campo | Regla |
|---|---|
| `pregunta` | Obligatoria, de 1 a 1000 caracteres |

Respuestas:

| Código | Cuándo |
|---|---|
| `200` | `{ "respuesta": "..." }`, en español. Si el contexto no tiene la información, el modelo lo dice en vez de inventarla |
| `400` | Pregunta vacía o de más de 1000 caracteres |
| `401` | Falta el token |
| `503` | El servicio de IA no está configurado (`AiAgent__BaseUrl`), no responde o tardó más de `AiAgent__TimeoutSegundos` (120 por defecto) |

La primera respuesta puede tardar, porque Ollama carga el modelo en memoria. El modelo debe estar descargado
(`ollama pull qwen2.5:3b`; ver [`instalacion.md`](instalacion.md)).

## Servicio de IA

RFC-015. Servicio independiente (`ai-agent`, puerto `5001`) que consulta al modelo de Ollama. No usa el token
de SENSE: lo llama el backend desde `POST /api/asistente/consultas`, que es quien arma el contexto del negocio.

| Método y ruta | Cuerpo | Respuesta |
|---|---|---|
| `GET /health` | — | `200` `{ "status": "healthy" }` |
| `POST /api/consultas` | `{ "pregunta": "...", "contexto": "..." }` | `200` `{ "respuesta": "..." }`, en español y solo con el contexto recibido |

Más detalles en [`ai-agent/README.md`](../ai-agent/README.md).

## Especificación OpenAPI

Mientras `ASPNETCORE_ENVIRONMENT` sea `Development` (el valor por defecto de `docker-compose.yml` y de `dotnet run`),
el backend publica la especificación en `/openapi/v1.json` (por ejemplo `http://localhost:5000/openapi/v1.json`).
En `Production` queda desactivada.
