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

## Pendiente

- [ ] Capturas de ambos runs.
