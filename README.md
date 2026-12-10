# SENSE

[![CI](https://github.com/rachelitab2/SENSE/actions/workflows/ci.yml/badge.svg?branch=develop)](https://github.com/rachelitab2/SENSE/actions/workflows/ci.yml?query=branch%3Adevelop)

### Plataforma inteligente de gestión y análisis operativo para pequeños negocios

## Descripción

SENSE es una plataforma web para pequeños negocios que centraliza su información comercial
(productos, inventario, ventas y gastos), facilita la gestión diaria y ofrece un asistente de
inteligencia artificial que responde preguntas sobre los datos del propio negocio.

Cada negocio ve únicamente su información: todos los datos se filtran por el negocio del
usuario autenticado.

## Funcionalidades

- **Cuentas y negocios:** registro del negocio, inicio de sesión con JWT y aislamiento de datos entre negocios.
- **Productos e inventario:** productos, categorías, existencias y alerta de bajo stock.
- **Ventas:** registro de ventas que descuenta el inventario de forma atómica e historial con filtro por fechas.
- **Dashboard, reportes y alertas:** indicadores del negocio, gráfico de ventas de los últimos 30 días, productos más vendidos y alertas de bajo inventario.
- **Centro de datos:** importación de productos desde archivos CSV y Excel, con validación previa.
- **Asistente inteligente:** consultas en lenguaje natural sobre el negocio, con un modelo que se ejecuta de forma local (el servicio de IA está listo; falta conectarlo al backend y a la pantalla).

El estado de cada módulo (propuesta, en desarrollo o integrado) está en el
[índice de RFC](docs/RFC/README.md).

## Inicio rápido

Requisitos: [Git](https://git-scm.com/) y [Docker Desktop](https://www.docker.com/products/docker-desktop/).

```bash
git clone https://github.com/rachelitab2/SENSE.git
cd SENSE
cp .env.example .env              # en PowerShell: Copy-Item .env.example .env
docker compose up -d --build
docker compose exec ollama ollama pull qwen2.5:3b    # modelo del asistente (una sola vez)
```

Luego abre http://localhost:3000 y registra tu negocio. Antes de usarlo fuera de una prueba
local, cambia en `.env` los valores de ejemplo de `POSTGRES_PASSWORD` y `JWT_SECRET`.

La guía completa, con la ejecución sin Docker y la solución de problemas, está en
[`docs/instalacion.md`](docs/instalacion.md).

## Tecnologías

| Área | Tecnología |
|---|---|
| Frontend | React 19, Vite y React Router |
| Backend | C# y ASP.NET Core Web API (.NET 10), Dapper y autenticación JWT |
| Base de datos | PostgreSQL 17 |
| Inteligencia artificial | Servicio ASP.NET Core independiente que consulta a Ollama (modelo local) |
| Contenedores | Docker y Docker Compose |
| Pruebas | xUnit (con PostgreSQL real mediante Testcontainers) y Vitest con Testing Library |
| Integración continua | GitHub Actions |
| Control de versiones | Git y GitHub |

## Arquitectura

SENSE está organizado en componentes independientes que se comunican por HTTP:

| Carpeta | Componente | Documentación |
|---|---|---|
| [`frontend/`](frontend/README.MD) | Interfaz web (React + Nginx en Docker) | [`frontend/README.MD`](frontend/README.MD) |
| [`backend/`](backend/README.md) | API y lógica de negocio | [`backend/README.md`](backend/README.md) |
| [`ai-agent/`](ai-agent/README.md) | Servicio que consulta al modelo de IA | [`ai-agent/README.md`](ai-agent/README.md) |
| [`database/`](database/README.md) | Esquema SQL de PostgreSQL | [`docs/modelo-datos.md`](docs/modelo-datos.md) |

El detalle está en [`docs/arquitectura.md`](docs/arquitectura.md).

## Mapa de la documentación

| Documento | Contenido |
|---|---|
| [`docs/instalacion.md`](docs/instalacion.md) | Instalación y ejecución paso a paso |
| [`docs/configuracion.md`](docs/configuracion.md) | Todas las variables de entorno |
| [`docs/manual-usuario.md`](docs/manual-usuario.md) | Guía de uso con capturas de cada pantalla |
| [`docs/api.md`](docs/api.md) | Referencia de todos los endpoints de la API |
| [`docs/arquitectura.md`](docs/arquitectura.md) | Componentes y decisiones técnicas |
| [`docs/modelo-datos.md`](docs/modelo-datos.md) | Modelo de datos |
| [`docs/plantillas/`](docs/plantillas) | Plantillas CSV y Excel para importar productos |
| [`docs/alcance-mvp.md`](docs/alcance-mvp.md) | Alcance del producto mínimo viable |
| [`docs/docker-compose.md`](docs/docker-compose.md) | Servicios, redes y volúmenes de Docker Compose |
| [`docs/pruebas.md`](docs/pruebas.md) | Estrategia de pruebas automatizadas |
| [`docs/ci-github-actions.md`](docs/ci-github-actions.md) | Integración continua |
| [`docs/RFC/`](docs/RFC/README.md) | Solicitudes de cambio (RFC) y su trazabilidad |
| [`docs/evidencias/`](docs/evidencias) | Evidencias de pruebas, CI y Docker |
| [`docs/lineas-base-001.md`](docs/lineas-base-001.md) | Líneas base del proyecto |
| [`CONTRIBUTING.md`](CONTRIBUTING.md) | Flujo de trabajo y convenciones |

## Gestión de configuración de software (SCM)

El proyecto aplica prácticas de SCM durante todo su desarrollo:

- Control de versiones con Git y GitHub: `main` (versiones estables), `develop` (integración) y ramas `feature/*`.
- Seguimiento de tareas con GitHub Issues.
- Revisión e integración de cambios mediante Pull Requests con al menos una aprobación.
- Solicitudes de cambio (RFC) con alcance, riesgos, criterios de aceptación y trazabilidad.
- Validaciones automáticas con GitHub Actions en cada push y Pull Request.

Las reglas completas están en [`CONTRIBUTING.md`](CONTRIBUTING.md).

## Equipo de desarrollo

Proyecto académico desarrollado en equipo para la asignatura Gestión de Configuración de Software.
