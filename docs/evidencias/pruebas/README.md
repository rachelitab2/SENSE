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

## Productos e inventario (RFC-011)

Pruebas automatizadas: 20 del backend (`ProductosTests.cs`, PostgreSQL real) y 11 del
frontend (`Productos.test.jsx`). El detalle de lo que cubren está en
[`docs/pruebas.md`](../../pruebas.md).

Verificación manual con `docker compose up -d --build database backend frontend`:
página **Productos** con un producto en estado «Bajo stock» (existencia 2, mínimo 20)
y otro «Disponible» (existencia 20, mínimo 5).

![Página Productos con un producto en bajo stock y otro disponible](productos.png)
