# Historial de cambios — SENSE

Todos los cambios relevantes del proyecto se registran en este archivo.

El formato sigue [Keep a Changelog](https://keepachangelog.com/es-ES/1.1.0/) y el proyecto
usa [Versionado Semántico](https://semver.org/lang/es/) (ver `CONTRIBUTING.md`, sección 9).
Cada entrada cita su RFC y el Pull Request que la integró. El workflow `release.yml` copia
la sección de cada versión en las notas de su GitHub Release.

## [Sin publicar]

## [0.2.0] - 2026-12-09

Infraestructura, proceso de cambios y primeras funcionalidades: modelo de datos, API base,
contenedores, integración continua, pruebas automatizadas, autenticación y AI Agent.

### Agregado
- Modelo inicial de datos en PostgreSQL: negocios, usuarios, categorías, proveedores, productos, inventarios, ventas y gastos (RFC-003, #19).
- API REST base con ASP.NET Core (.NET 10) y endpoints de salud (RFC-004, #20).
- Frontend con React y Vite (RFC-002, #15), con Dockerfile multi-stage y Nginx como proxy de `/api` (RFC-005, #25).
- Docker Compose con frontend, backend, base de datos, redes, volúmenes y variables de entorno (RFC-006, #21, #33).
- Integración continua con GitHub Actions: comprobaciones del repositorio, frontend, .NET y Docker Compose (RFC-006, #22; RFC-007, #32).
- Pruebas automatizadas del backend (xUnit) y del frontend (Vitest), con resultados como artefactos del CI (RFC-008, #30, #31).
- Proceso de cambios: plantillas de RFC, Issue y Pull Request, y guía `CONTRIBUTING.md` (RFC-009, #27, #28).
- RFC-009 a RFC-019 para la última etapa del proyecto (#24).
- Autenticación: registro del negocio, inicio de sesión con JWT y aislamiento de datos por negocio (RFC-010, #35).
- Aplicación web: páginas de acceso, layout con menú y rutas protegidas (RFC-010, #39).
- Servicio AI Agent con integración con Ollama y su contenedor (RFC-015, #38).
- Política de versiones, este historial, `docs/historial-versiones.md` y el workflow `release.yml` (RFC-017, Issue #40; integrado en `develop` sin Pull Request).

### Corregido
- Se reintegró en `develop` el workflow que se había integrado directamente en `main` (RFC-006, #23).

### Notas
- El Dockerfile del backend (SENSE-11) se integró en `develop` sin un Pull Request identificado; queda registrado en RFC-006.

## [0.1.0] - 2026-11-28

Línea base BL-001: inicialización del proyecto.

### Agregado
- Estructura de carpetas por componente: `frontend`, `backend`, `ai-agent` y `database` (#9).
- Documentación base: `README.md`, arquitectura, alcance del MVP y plantilla de RFC (RFC-001, #9).
- Configuración inicial: `docker-compose.yml`, `.env.example` y `.gitignore` (#9).
- RFC-001 aprobada y registro de líneas base `docs/lineas-base-001.md` (RFC-001, #11).

[Sin publicar]: https://github.com/rachelitab2/SENSE/compare/v0.2.0...develop
[0.2.0]: https://github.com/rachelitab2/SENSE/compare/v0.1.0...v0.2.0
[0.1.0]: https://github.com/rachelitab2/SENSE/releases/tag/v0.1.0
