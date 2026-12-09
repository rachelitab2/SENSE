# Pruebas automatizadas — SENSE

RFC: RFC-008

## Estrategia

| Componente | Herramienta | Ubicación |
|---|---|---|
| Backend | xUnit y `Microsoft.AspNetCore.Mvc.Testing` | `backend/Sense.Api.Tests/` |
| Frontend | Vitest, Testing Library y jsdom | junto al componente (`*.test.jsx`) |

Las pruebas no necesitan PostgreSQL. La conexión real con la base de datos la
comprueba el job de Docker Compose del CI.

## Qué se prueba

| Prueba | Resultado esperado |
|---|---|
| `GET /api/health` | 200, `status: ok` |
| `GET /api/health/database` sin cadena de conexión | 503, `status: not_configured` |
| `GET /api/health/database` con PostgreSQL inaccesible | 503, `status: unavailable` |
| Renderizado de `App` | muestra el título principal |
| Contador de `App` | sube de 0 a 1 al hacer clic |

Las pruebas de `App` corresponden a la pantalla inicial de la plantilla. Al
reemplazarla se deben actualizar.

## Ejecución en local

Backend, desde la raíz del repositorio:

```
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
