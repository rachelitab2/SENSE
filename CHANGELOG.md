# Historial de cambios — SENSE

Todos los cambios relevantes del proyecto se registran en este archivo.

El formato sigue [Keep a Changelog](https://keepachangelog.com/es-ES/1.1.0/) y el proyecto
usa [Versionado Semántico](https://semver.org/lang/es/) (ver `CONTRIBUTING.md`, sección 9).
Cada entrada cita su RFC y el Pull Request que la integró. El workflow `release.yml` copia
la sección de cada versión en las notas de su GitHub Release.

## [Sin publicar]

## [1.0.0] - 2026-12-11

Versión final del MVP y línea base BL-002. Reúne todo lo publicado desde `v0.1.0`:
autenticación por negocio, productos e inventario, ventas, importación desde CSV y Excel,
dashboard con alertas, asistente de IA con un modelo local, Docker Compose, CI y release
automatizados, y la documentación técnica, de usuario y de gestión de configuración.

### Agregado
- Informe final de gestión de configuración, también en PDF, con la auditoría física y de trazabilidad sobre `v1.0.0-rc.1` y las métricas finales (RFC-018, Issue #56).
- Registro de la candidata `v1.0.0-rc.1` y de la línea base BL-002 (RFC-017, Issue #40).

### Cambiado
- `scripts/auditoria-trazabilidad.sh` también revisa los PR integrados en `release/*` (RFC-018, Issue #56).
- Índice de RFC: estado y PR de RFC-001, 003, 004, 007, 016, 018 y 019 corregidos según la auditoría (RFC-018, Issue #56).

### Notas
- Entre `v1.0.0-rc.1` y `v1.0.0` solo cambia documentación; no hay cambios en el código.
- Los números de los PR de esta versión se registran en `docs/historial-versiones.md` al publicarla.

## [1.0.0-rc.1] - 2026-12-11

Candidata de la versión final. Se congela en `release/1.0.0`: a partir de aquí solo entran
correcciones con su RFC o Issue.

### Agregado
- Datos de demostración en `database/seed/datos_demo.sql`: negocio de ejemplo con 30 productos y 60 días de ventas, que se cargan con un comando (RFC-019, #61).
- Archivos `productos-demo.csv` y `productos-demo-con-errores.csv` para demostrar la importación (RFC-019, #61).
- Guion de la demostración, contenido de las diapositivas y presentación en PDF (RFC-019, #61).

### Cambiado
- `docs/instalacion.md` y `database/README.md` explican cómo cargar los datos de demostración y el acceso de prueba (RFC-019, #61).
- El CI también valida los push y Pull Requests de `release/**` (RFC-017).

### Notas
- RFC-019 se integró en `develop` con el PR #61. El mismo cambio se había integrado antes en `main` por error (PR #60); las notas publicadas del Release citan #60.
- Registro de `v0.3.0`: commit, run de `release.yml` y evidencias (RFC-017).

## [0.3.0] - 2026-12-11

MVP funcional: productos e inventario, ventas, importación, dashboard con alertas y asistente
de IA, con su documentación técnica y de usuario.

### Agregado
- Productos y categorías con inventario, búsqueda y stock mínimo por producto (RFC-011, #41).
- Registro de ventas con varias líneas en una sola transacción, descuento del inventario e historial (RFC-012, #44).
- Importación de productos desde CSV y Excel, con validación por fila y plantilla descargable (RFC-014, #46).
- Dashboard con indicadores, ventas por día, productos más vendidos y alertas de bajo inventario (RFC-013, #51).
- Asistente de IA en la aplicación: el backend arma el contexto del negocio del usuario y consulta al AI Agent con `qwen2.5:3b` (RFC-015, #53).
- Documentación técnica y de usuario: instalación, configuración, API, manual de usuario y estrategia de pruebas (RFC-016, #47, #52, #54).
- Evidencias de las RFC funcionales y cierre de su trazabilidad (RFC-011, RFC-012, RFC-014, #48, #49).
- Índice de evidencias, reporte de pruebas, script `scripts/auditoria-trazabilidad.sh` y borrador del informe final de SCM (RFC-018, #57).

### Cambiado
- Los nombres de los recursos de Docker Compose y los puertos publicados son configurables (`COMPOSE_PROJECT_NAME`), para instalar más de una copia en el mismo equipo (RFC-016, #55).
- `CONTRIBUTING.md`: las ramas se crean con `--no-track` para no enviar commits directamente a `develop` (RFC-018, #57).

### Corregido
- El asistente distingue las preguntas generales de las consultas de datos, se limita a los datos del contexto y responde con un mensaje fijo cuando falta información (RFC-015, `43044f3`, `0557d3a`).
- El backend envía al modelo los montos sin formato monetario: con `RD$1,500.00` el modelo respondía 500.00 (RFC-015, `0a653ba`).
- La pregunta sugerida del asistente usa "stock mínimo", que el modelo responde bien con la lista vacía (RFC-015, `a088cf4`).

### Notas
- El backend del dashboard (`32eca43`) y las correcciones del asistente (`43044f3` a `e6c65c6`) se integraron directamente en `develop`, sin Pull Request. Quedan registrados en el informe de SCM (RFC-018, sección 5.3).
- Registro de `v0.2.0` y sus evidencias (RFC-017, #43).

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

[Sin publicar]: https://github.com/rachelitab2/SENSE/compare/v1.0.0...develop
[1.0.0]: https://github.com/rachelitab2/SENSE/compare/v1.0.0-rc.1...v1.0.0
[1.0.0-rc.1]: https://github.com/rachelitab2/SENSE/compare/v0.3.0...v1.0.0-rc.1
[0.3.0]: https://github.com/rachelitab2/SENSE/compare/v0.2.0...v0.3.0
[0.2.0]: https://github.com/rachelitab2/SENSE/compare/v0.1.0...v0.2.0
[0.1.0]: https://github.com/rachelitab2/SENSE/releases/tag/v0.1.0
