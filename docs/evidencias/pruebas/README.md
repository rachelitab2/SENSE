# Evidencias de pruebas (RFC-008)

## Ejecución local (2026-12-08)

| Comando | Resultado |
|---|---|
| `dotnet test backend/Sense.slnx` | 3 pruebas superadas, 0 fallidas |
| `npm test` (en `frontend/`) | 2 pruebas superadas, 0 fallidas |

## Ejecución en el CI

| Caso | Resultado | Run |
|---|---|---|
| Pruebas correctas | Todos los jobs en verde; artefactos `test-results-backend` y `test-results-frontend` | [48221922110](https://github.com/rachelitab2/SENSE/actions/runs/48221922110) |
| Prueba rota a propósito (commit `73ec70e`, revertido después) | Falla el job del backend | [48222126042](https://github.com/rachelitab2/SENSE/actions/runs/48222126042) |

Los artefactos se conservan 7 días.

## Capturas

### Resumen de pruebas en el CI

![Resumen: 3 pruebas del backend superadas](ci-resumen-pruebas.png)

### Run correcto

![Run en verde con todos los jobs](ci-correcto.png)

### Fallo provocado

![Run en rojo: falla el job del backend](ci-fallo-provocado.png)

# Evidencias de autenticación (RFC-010)

## Ejecución local (2026-12-09, sobre `develop` en `2fea9d7`)

| Comando | Resultado |
|---|---|
| `dotnet test backend/Sense.slnx` (PostgreSQL local con `SENSE_TEST_POSTGRES`) | 22 pruebas superadas, 0 fallidas |
| `npm run lint`, `npm test` y `npm run build` (en `frontend/`) | Sin errores; 15 pruebas superadas |

## Ejecución en el CI

| Caso | Resultado | Run |
|---|---|---|
| Merge del backend (PR #35) | Todos los jobs en verde | [48371019354](https://github.com/rachelitab2/SENSE/actions/runs/48371019354) |
| Merge del frontend (PR #39) | Todos los jobs en verde | [48379948483](https://github.com/rachelitab2/SENSE/actions/runs/48379948483) |

## Prueba manual en el navegador

`npm run dev` contra la API (`dotnet run`) y un PostgreSQL local con el esquema de
`database/init`. Datos de prueba: negocio "Colmado Demo", usuaria "Ana Demo".

### Registro: validación en el navegador

![Formulario de registro con los errores de cada campo](RFC-010_registro-validacion.jpg)

### Dashboard después del registro

![Layout con el menú, el negocio y el usuario](RFC-010_dashboard-tras-registro.jpg)

### Login con contraseña incorrecta

![Mensaje "El correo o la contraseña no son correctos."](RFC-010_login-contrasena-incorrecta.jpg)

### Vista móvil

![Menú como barra superior con el botón de cerrar sesión](RFC-010_vista-movil.png)

## Productos e inventario (RFC-011)

Pruebas automatizadas: 20 del backend (`ProductosTests.cs`, PostgreSQL real) y 11 del
frontend (`Productos.test.jsx`). El detalle de lo que cubren está en
[`docs/pruebas.md`](../../pruebas.md).

Verificación manual con `docker compose up -d --build database backend frontend`:
página **Productos** con un producto en estado «Bajo stock» (existencia 2, mínimo 20)
y otro «Disponible» (existencia 20, mínimo 5).

![Página Productos con un producto en bajo stock y otro disponible](productos.png)

## Importación desde CSV y Excel (RFC-014)

Pruebas automatizadas: 28 del backend (`ImportacionTests.cs`, PostgreSQL real) y 9 del
frontend (`Importar.test.jsx`). El detalle está en [`docs/pruebas.md`](../../pruebas.md).

Verificación manual con `docker compose up -d --build database backend frontend`.

### Archivo con errores: no se guarda nada

Un CSV con el nombre vacío (fila 3), un precio con coma decimal (fila 4) y un código repetido
(fila 5). Cada error indica su fila, su columna y cómo corregirlo.

![Validación con tres errores](importacion-errores.jpg)

### Importación correcta

Importar un archivo con un producto existente (`ARR-001`, con nuevo precio y cantidad) y uno
nuevo: se actualiza el existente y se crea el otro, sin duplicar.

![Importación completa: 1 producto nuevo y 1 por actualizar](importacion-correcta.jpg)

# Evidencias de ventas (RFC-012)

Prueba manual del 2026-12-09 sobre `develop` (commit `e8d9a44`), con Docker Compose y un negocio de ejemplo
("Colmado Doña Rosa", cuenta de dominio `.test`). Existencias iniciales: Arroz 20, Aceite 12, Azúcar 30.

| Paso | Resultado esperado | Resultado obtenido |
|---|---|---|
| Vender 2 Arroz y 1 Aceite | Total RD$630.00; el inventario baja | Venta registrada por RD$630.00; Arroz 20→18, Aceite 12→11, Azúcar sin cambios (30) |
| Vender 15 Aceite con 11 en existencia | Se rechaza y no cambia nada | `409` «Stock insuficiente: disponibles 11, solicitadas 15»; el Aceite siguió en 11 |
| Abrir el historial | La venta aparece con su total | 1 venta, atendida por Rosa Demo, RD$630.00 |

### 1. Inventario antes

![Productos con Arroz 20, Aceite 12 y Azúcar 30](RFC-012_1-inventario-antes.jpg)

### 2. Venta armada

![Venta de 2 Arroz y 1 Aceite por RD$630.00](RFC-012_2-venta-armada.jpg)

### 3. Venta registrada

![Confirmación: el inventario ya se descontó](RFC-012_3-venta-registrada.jpg)

### 4. Inventario después

![Productos con Arroz 18, Aceite 11 y Azúcar 30](RFC-012_4-inventario-despues.jpg)

### 5. Historial

![Historial con la venta de RD$630.00](RFC-012_5-historial.jpg)

