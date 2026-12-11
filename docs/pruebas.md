# Pruebas automatizadas — SENSE

RFC: RFC-008 · Pruebas de autenticación: RFC-010 · Pruebas de productos: RFC-011 · Pruebas de ventas: RFC-012 · Pruebas de importación: RFC-014

## Estrategia

| Componente | Herramienta | Ubicación |
|---|---|---|
| Backend | xUnit y `Microsoft.AspNetCore.Mvc.Testing` | `backend/Sense.Api.Tests/` |
| Frontend | Vitest, Testing Library y jsdom | junto al componente (`*.test.jsx`) |

Las pruebas de salud y de configuración no necesitan PostgreSQL. Las de autenticación
(RFC-010) sí: cada ejecución crea una base de datos vacía con los scripts de
`database/init` (el mismo esquema que usa Docker Compose) y la borra al terminar.

| Origen de PostgreSQL | Cuándo se usa |
|---|---|
| Variable `SENSE_TEST_POSTGRES` | Si está definida: cadena de conexión a un servidor con permiso para crear bases de datos |
| Contenedor `postgres:17-alpine` (Testcontainers) | Si la variable no existe. Requiere Docker; el runner del CI lo tiene |

## Qué se prueba

| Prueba | Resultado esperado |
|---|---|
| `GET /api/health` | 200, `status: ok` |
| `GET /api/health/database` sin cadena de conexión | 503, `status: not_configured` |
| `GET /api/health/database` con PostgreSQL inaccesible | 503, `status: unavailable` |
| Registro | 201 con token; crea el negocio y el usuario `propietario` |
| Registro con correo repetido (sin distinguir mayúsculas) | 409 y no crea otro negocio |
| Registro con datos inválidos (4 casos) | 400 con los errores de validación |
| Contraseña en la base de datos | Se guarda con hash y el hash verifica la contraseña |
| Login correcto | 200 con token y los datos del usuario |
| Login con contraseña incorrecta o correo inexistente | 401 con el mismo mensaje |
| `GET /api/auth/yo` con token | 200 con el usuario y su negocio |
| Endpoint protegido sin token | 401 |
| Token firmado con otra clave | 401 |
| Salud con autenticación activa | `/api/health` y `/api/health/database` siguen siendo públicos |
| Aislamiento: usuario del negocio A | Solo ve los datos del negocio A |
| Aislamiento: token válido con el negocio de otro usuario | 401 |
| Sin `Jwt__Secret` | Login 503 y ningún token es aceptado |
| Productos y categorías sin token | 401 |
| Crear producto | 201; crea también su inventario con la cantidad inicial y el mínimo |
| Obtener, editar y eliminar un producto | 200, 200 y 204; después del borrado responde 404 y no quedan filas |
| Eliminar un producto con ventas | 204; queda con `activo = false` y su historial intacto |
| Código repetido | 409 en el mismo negocio; otro negocio puede usarlo. Sin código se pueden repetir |
| Datos inválidos de producto (5 casos y precio ausente) | 400 y no se crea nada |
| Categorías | Asignar y filtrar por categoría; categoría de otro negocio: 400; nombre repetido: 409; renombrar y eliminar (los productos quedan sin categoría) |
| Búsqueda | Por nombre o código, sin distinguir mayúsculas; un `%` no actúa como comodín |
| Ajustar inventario | Cambia cantidad y mínimo; `bajoStock` si la cantidad es menor o igual al mínimo; cantidad negativa: 400 |
| Aislamiento de productos y categorías | El negocio B no los ve, edita, ajusta ni elimina (404) y los del negocio A quedan intactos |
| Ventas sin token | 401 |
| Venta de varios productos | 201; descuenta el inventario en la cantidad vendida, calcula el total y registra al usuario del token |
| Precio manipulado | El precio y el total del cuerpo se ignoran: se usa el precio de la base de datos |
| Producto repetido y cantidades decimales | Se suman en una línea; el subtotal se redondea a 2 decimales (2,5 × 33,33 = 83,33) |
| Stock insuficiente | 409 con el nombre del producto; no cambia el inventario ni se crea la venta (aunque otras líneas sí alcanzaran) |
| Ventas simultáneas de la última unidad | Solo se concretan las que tienen existencias y el inventario nunca queda negativo |
| Venta inválida | Sin productos, cantidad 0 o negativa, línea sin producto o sin cantidad: 400. Producto inexistente, de otro negocio o dado de baja: 400 |
| Historial | Del más reciente al más antiguo, paginado, con filtro `desde` y `hasta`; parámetros inválidos: 400 |
| Detalle de una venta | 200 con sus líneas; una venta inexistente o de otro negocio responde 404 |
| Aislamiento de ventas | El negocio B no ve las ventas del A ni puede vender sus productos |
| Frontend: ventas | Armar la venta y confirmarla, producto agotado, cantidad mayor que la existencia o inválida, error de stock del servidor, búsqueda, y en el historial: lista, filtro de fechas, rango al revés, paginación y detalle |
| Importar la plantilla CSV | Crea los 3 productos de ejemplo con su categoría, precios e inventario |
| Importar la plantilla Excel | Mismo resultado que el CSV |
| Archivo con errores | 400 con la lista (fila, columna, mensaje); no se crean productos ni categorías |
| `?validar=true` | 200 con el resumen y los errores; no escribe nada |
| Columnas requeridas faltantes y códigos repetidos | Se reportan con su fila (1 para el encabezado) |
| Números inválidos (coma decimal, miles, demasiados decimales, fuera de rango) | Error con un mensaje que explica el formato correcto |
| Archivo de más de 5 MB, extensión no admitida, `.xlsx` dañado, vacío o ausente | 413 / 400, nunca 500 |
| CSV con `;` y BOM, Excel con fórmulas y filas en blanco | Se leen bien |
| Reimportar | Actualiza por código sin duplicar; una celda vacía conserva el valor actual; un producto dado de baja se reactiva |
| Categorías al importar | Se reutilizan sin distinguir mayúsculas; solo se crean las que faltan |
| Importar sin token | 401 |
| Aislamiento de importaciones | El mismo código en dos negocios no se mezcla |
| Frontend: importar | Plantillas, botones deshabilitados sin archivo, validar y luego importar, tabla de errores, error de formato, cambio de archivo y límite de 200 errores |
| Frontend: página Productos | Lista y marca el bajo stock, busca y filtra, crea, valida, muestra el código repetido, edita con inventario, confirma antes de eliminar y gestiona categorías |
| Sin base de datos | Login 503 |
| Frontend: ruta protegida sin sesión | Redirige a la página de inicio de sesión |
| Frontend: token guardado y válido | Muestra el layout con el negocio del usuario y envía `Authorization: Bearer` |
| Frontend: token caducado (401 en `/api/auth/yo`) | Borra el token y vuelve al inicio de sesión |
| Frontend: cerrar sesión | Borra el token y vuelve al inicio de sesión |
| Frontend: login correcto | Guarda el token y abre la ruta que se había pedido |
| Frontend: login con contraseña incorrecta | Muestra el mensaje de la API y no guarda token |
| Frontend: login sin conexión con el servidor | Muestra un aviso |
| Frontend: registro con campos inválidos | Muestra los errores junto a cada campo sin llamar a la API |
| Frontend: registro correcto | Entra al dashboard |
| Frontend: registro con correo en uso (409) | Muestra el error junto al campo de correo |
| Frontend: cliente `api.js` (5 casos) | Token, cuerpo JSON, 401, errores de validación y 503 |

Las pruebas del frontend simulan `fetch` (`src/test/utilidades.jsx`), así que no
necesitan el backend. Sustituyen a las de la plantilla inicial (título y contador),
que dejó de existir con RFC-010.

## Ejecución en local

Backend, desde la raíz del repositorio:

```
dotnet test backend/Sense.slnx
```

Sin Docker, con un PostgreSQL propio (PowerShell):

```
$env:SENSE_TEST_POSTGRES = "Host=localhost;Port=5432;Username=<usuario>;Password=<contraseña>;Database=postgres"
dotnet test backend/Sense.slnx
```

Frontend:

```
cd frontend
npm ci
npm test
```

## En el CI

El workflow ejecuta ambas suites. Si una prueba falla, el job falla. Los
resultados quedan como artefactos del run:

| Artefacto | Contenido |
|---|---|
| `test-results-backend` | resultados (`.trx`) y cobertura (Cobertura XML) |
| `test-results-frontend` | resultados (JUnit XML) |

La cobertura es informativa: no hay un umbral obligatorio.

## Regla para los módulos nuevos

Cada RFC funcional (010 a 015) incluye las pruebas de su módulo en el mismo
Pull Request.
