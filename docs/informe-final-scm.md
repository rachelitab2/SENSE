# Informe final de gestión de configuración — SENSE

| Dato | Valor |
|---|---|
| Proyecto | SENSE: gestión y análisis operativo para pequeños negocios |
| Repositorio | [rachelitab2/SENSE](https://github.com/rachelitab2/SENSE) |
| Equipo | Tomás (líder, SCM), Rachel (frontend y documentación), Elian (backend y base de datos) |
| Periodo | 2026-11-27 a 2026-12-12 |
| RFC | RFC-018 |
| Estado del informe | **Borrador** sobre `develop` en `e6c65c6` (2026-12-10). Se cierra sobre `v1.0.0-rc.1` |

## 1. Introducción y alcance

SENSE es una aplicación web para que un pequeño negocio registre productos, inventario y
ventas, importe datos desde CSV o Excel, consulte un dashboard con alertas y haga preguntas
a un asistente de IA sobre su información. El alcance funcional está en
[`docs/alcance-mvp.md`](alcance-mvp.md) y la arquitectura en [`docs/arquitectura.md`](arquitectura.md).

Este informe muestra cómo el equipo aplicó las cuatro actividades de la gestión de
configuración del software (SCM) durante el desarrollo:

1. **Identificación** de los elementos de configuración (sección 2).
2. **Control de cambios** mediante RFC, Issues, ramas, Pull Requests y CI (sección 3).
3. **Registro del estado** con líneas base, versiones y CHANGELOG (sección 4).
4. **Auditoría** funcional, física y de trazabilidad (sección 5).

## 2. Identificación de la configuración

### 2.1 Elementos de configuración

| Elemento | Ruta | Responsable | Se introdujo en |
|---|---|---|---|
| Frontend (React 19 + Vite 8, Nginx) | `frontend/` | Rachel | RFC-002, RFC-005 |
| Backend (ASP.NET Core .NET 10, Dapper) | `backend/` | Elian | RFC-004 |
| AI Agent (ASP.NET Core, Ollama) | `ai-agent/` | Rachel | RFC-015 |
| Base de datos (PostgreSQL 17) | `database/init/` | Elian | RFC-003 |
| Orquestación | `docker-compose.yml`, `.env.example` | Tomás | RFC-006 |
| Integración continua y release | `.github/workflows/ci.yml`, `release.yml` | Tomás | RFC-007, RFC-017 |
| Plantillas del proceso | `.github/ISSUE_TEMPLATE/`, `.github/pull_request_template.md`, `docs/RFC/Plantilla-rfc.md` | Rachel | RFC-009 |
| Reglas de contribución y versiones | `CONTRIBUTING.md` | Rachel, Tomás | RFC-009, RFC-017 |
| Solicitudes de cambio | `docs/RFC/` | Cada responsable | RFC-009 |
| Líneas base y versiones | `docs/lineas-base-001.md`, `docs/historial-versiones.md`, `CHANGELOG.md` | Tomás | RFC-017 |
| Documentación técnica y de usuario | `docs/instalacion.md`, `configuracion.md`, `api.md`, `manual-usuario.md`, `pruebas.md` | Elian | RFC-016 |
| Evidencias | `docs/evidencias/` | Cada responsable | RFC-018 |
| Script de auditoría | `scripts/auditoria-trazabilidad.sh` | Tomás | RFC-018 |

Al 2026-12-10 el repositorio versiona 202 archivos. Los secretos no se versionan: `.env`
está en `.gitignore` y `.env.example` solo trae valores de ejemplo (`JWT_SECRET` es
obligatorio y Compose no arranca sin él).

### 2.2 Convenciones de nombres

| Elemento | Convención | Ejemplo |
|---|---|---|
| RFC | `RFC-NNN-titulo.md` | `RFC-012-ventas.md` |
| Issue | `SENSE-XX — [RFC-NNN] Título` | `SENSE-38 — [RFC-017] Versionado…` |
| Rama | `feature\|fix\|docs/SENSE-XX-descripcion`, `release/X.Y.Z` | `feature/SENSE-42-ventas` |
| Commit | `SENSE-XX: descripción en imperativo (RFC-NNN)` | `SENSE-42: agregar la API de ventas (RFC-012)` |
| Pull Request | `[RFC-NNN] Descripción`, con `Closes #XX` o `Issue: … (#XX)` | `[RFC-014] Importación de datos desde CSV y Excel` |
| Versión | `vMAYOR.MENOR.PARCHE` (SemVer), etiqueta anotada | `v0.2.0` |
| Imagen | `sense/<servicio>:<versión>` | `sense/backend:0.2.0` |
| Evidencia | `RFC-NNN_<descripcion>_<AAAA-MM-DD>.<ext>` | `RFC-018_dashboard-con-datos-1_2026-12-10.jpg` |

### 2.3 Ramas

| Rama | Uso |
|---|---|
| `main` | Versiones estables. Solo recibe `release/X.Y.Z` mediante PR |
| `develop` | Integración de los cambios aprobados |
| `feature/*`, `fix/*`, `docs/*` | Trabajo de cada Issue; se borran o quedan inactivas tras el merge |
| `release/1.0.0` | Congelamiento de la versión final (RFC-017) |

## 3. Control de cambios

### 3.1 Proceso

Definido en RFC-009 y en [`CONTRIBUTING.md`](../CONTRIBUTING.md):

```
RFC (propuesta) → autorización en el Issue → rama → commits → Pull Request
   → CI en verde + revisión de otro integrante → merge en develop
   → trazabilidad de la RFC, índice de RFC y CHANGELOG
```

- **RFC:** describe motivo, alcance, impacto, riesgos, plan, reversión y criterios de aceptación.
  Las 19 RFC están en [`docs/RFC/`](RFC/README.md) con su índice y matriz requisito → RFC.
- **Issue:** plantillas `rfc.yml` y `tarea.yml`; el número del Issue identifica la tarea (`SENSE-XX`).
- **Pull Request:** plantilla con RFC, tipo de cambio, pruebas, trazabilidad y lista de verificación.
- **CI:** `ci.yml` valida conflictos de merge y configuración, ejecuta lint, pruebas y build
  del frontend, compila y prueba el backend y el AI Agent, y construye y arranca los contenedores.
- **Revisión:** al menos una aprobación de una persona distinta del autor.

### 3.2 Estado de las RFC

Estado real al 2026-12-10, contrastado con los PR integrados. Cuando el índice de RFC dice
otra cosa, se indica en "Observaciones".

| RFC | Título | Responsable | Issue | PR | Estado real | Observaciones |
|---|---|---|---|---|---|---|
| RFC-001 | Inicialización | Tomás | #10 | #9, #11 | Integrada (`v0.1.0`) | |
| RFC-002 | Frontend React y Docker | Rachel | #14 | #15 | Retirada; sustituida por RFC-005 | No se formalizó en el repositorio |
| RFC-003 | Modelo de datos | Elian | #16 | #19 | Integrada | Índice: "Autorizada"; sin PR registrado |
| RFC-004 | API base | Elian | #17 | #20 | Integrada | Índice: "Autorizada"; sin PR registrado |
| RFC-005 | Frontend base y Dockerfile (regularización) | Rachel | #12 | #25 | Integrada | RFC retroactiva |
| RFC-006 | Contenedorización | Tomás | #7, #13, #18 | #21, #22, #23, #33 | Integrada | Dockerfile del backend sin PR identificado |
| RFC-007 | Integración continua | Tomás | #8 | #22, #32 | Integrada; **evidencia pendiente** | Índice: "Propuesta" |
| RFC-008 | Pruebas automatizadas | Elian | #29 | #30, #31 | Integrada | |
| RFC-009 | Proceso de cambios | Rachel | #26 | #27, #28 | Integrada | |
| RFC-010 | Autenticación | Tomás | #34 | #35, #39 | Integrada (`v0.2.0`) | |
| RFC-011 | Productos e inventario | Elian | #36 | #41, #48 | Integrada | |
| RFC-012 | Ventas | Elian | #42 | #44, #48, #49 | Integrada | |
| RFC-013 | Dashboard, reportes y alertas | Rachel | #50 | #51 | Integrada | Trazabilidad completada después del merge (`a9a32b9`) |
| RFC-014 | Importación CSV y Excel | Elian | #45 | #46, #48 | Integrada | |
| RFC-015 | AI Agent y asistente | Rachel | — | #38, #53 | Integrada | Sin Issue, registrado en la RFC. Ajustes del prompt con commits directos (sección 5.3). Faltan las capturas de la interfaz |
| RFC-016 | Documentación e instalación | Elian | #37 | #47, #52, #54, #55 | Integrada | Índice y RFC: "Propuesta" |
| RFC-017 | Versionado y release | Tomás | #40 | Commits directos, #43 | En curso | PR 1 integrado sin PR |
| RFC-018 | Evidencias e informe de SCM | Tomás | #56 | _este PR_ | En curso | |
| RFC-019 | Datos de demo y presentación | _sin asignar_ | — | — | Sin empezar | |

Resumen: 16 RFC integradas, 2 en curso, 1 sin empezar y 1 retirada. Cuatro RFC integradas
(003, 004, 007 y 016) no tienen actualizado su estado o su tabla de trazabilidad en el índice.

### 3.3 Revisión e integración

- **31 Pull Requests integrados**: 13 de Elian, 10 de Rachel y 8 de Tomás; 30 en `develop`
  y 1 en `main` (#22, por error; ver sección 8).
- **Tiempo desde que se abre un PR hasta su merge:** mediana de 0,4 horas y media de 3,2 horas.
- **CI:** 88 ejecuciones, 78 en verde, 6 fallidas (una provocada a propósito) y 4 canceladas
  por un push posterior. Detalle en el [reporte de pruebas](evidencias/reporte-pruebas.md#en-el-ci).

## 4. Registro del estado de la configuración

### 4.1 Líneas base

| Línea base | Versión | Commit | Estado | Registro |
|---|---|---|---|---|
| BL-001: inicialización | `v0.1.0` | `0e5a483` (PR #11) | Establecida, regularizada por RFC-017 | [`lineas-base-001.md`](lineas-base-001.md#bl-001--línea-base-de-inicialización-del-proyecto) |
| BL-002: versión final | `v1.0.0` | _merge de `release/1.0.0` → `main`_ | Planificada | [`lineas-base-001.md`](lineas-base-001.md#bl-002--línea-base-de-la-versión-final) |

### 4.2 Versiones

Política SemVer en `CONTRIBUTING.md` §9. Cada etiqueta `v*` ejecuta `release.yml`, que
valida con `ci.yml`, construye las imágenes `sense/*:X.Y.Z` y publica el GitHub Release
con las notas del `CHANGELOG.md`.

| Versión | Fecha | Commit | Contenido | Release |
|---|---|---|---|---|
| `v0.1.0` | 2026-11-28 | `0e5a483` | BL-001 | Etiqueta creada; Release manual pendiente |
| `v0.2.0` | 2026-12-09 | `f82950d` | Infraestructura (RFC-003 a 009), RFC-010, AI Agent | [Release](https://github.com/rachelitab2/SENSE/releases/tag/v0.2.0), [run](https://github.com/rachelitab2/SENSE/actions/runs/48450999333) en verde |
| `v0.3.0` | _pendiente_ | | MVP funcional: RFC-011 a RFC-015 | |
| `v1.0.0-rc.1` | _pendiente_ | | Candidata con la documentación | |
| `v1.0.0` | _pendiente_ | | Versión final, BL-002 | |

Detalle: [`historial-versiones.md`](historial-versiones.md) y [`CHANGELOG.md`](../CHANGELOG.md).

### 4.3 Registro de cambios

- **`CHANGELOG.md`** (formato *Keep a Changelog*): cada entrada cita su RFC y su PR.
- **Índice de RFC** ([`docs/RFC/README.md`](RFC/README.md)): estado, Issue, PR y versión de cada RFC.
- **Tabla de trazabilidad de cada RFC:** Issue, PR, commit de merge, run del CI y versión.

## 5. Auditoría

### 5.1 Auditoría funcional

Se comparó `develop` (`e057196`, y `e6c65c6` para el asistente) con los criterios de aceptación del MVP
(`alcance-mvp.md` §6). Detalle, pasos y capturas en el [reporte de pruebas](evidencias/reporte-pruebas.md).

| Criterio del MVP | Resultado |
|---|---|
| Acceso a la plataforma | ✅ |
| Registrar y consultar productos | ✅ |
| Registrar ventas | ✅ |
| Incorporar información (manual e importación) | ✅ |
| Dashboard con información registrada | ✅ |
| Asistente con información del negocio | ✅ Validado con el modelo real contra el AI Agent; faltan las capturas de la interfaz |
| Ejecución con Docker Compose | ✅ Con observaciones de la prueba de instalación |

Pruebas automatizadas: **180 de 180 superadas** (119 del backend, 8 del AI Agent y 53 del
frontend); cobertura de líneas del backend 74,0 %.

_Se repite sobre `v1.0.0-rc.1`._

### 5.2 Auditoría física

_Pendiente: se ejecuta sobre `v1.0.0-rc.1` y `v1.0.0`._ Consiste en comprobar que la
etiqueta contiene los elementos de BL-002 y nada más:

```bash
git ls-files --with-tree=v1.0.0 > elementos-v1.0.0.txt   # elementos de la etiqueta
git diff --stat v0.2.0 v1.0.0                              # cambios desde la versión anterior
git status --ignored                                       # que no haya secretos ni artefactos versionados
```

y que `git checkout v1.0.0` seguido de `docker compose up -d --build` levanta la aplicación.

### 5.3 Auditoría de trazabilidad

[`scripts/auditoria-trazabilidad.sh`](../scripts/auditoria-trazabilidad.sh) revisa cada PR
integrado. Resultado del 2026-12-10
([salida completa](evidencias/scm/auditoria-trazabilidad_2026-12-10.txt)):

| Comprobación | Resultado |
|---|---|
| El PR cita una RFC | 30 de 31 |
| El PR enlaza un Issue | 18 de 31 |
| La rama sigue la convención `tipo/SENSE-XX-descripcion` | 13 de 31 |

Excepciones:

| PR | Problema | Justificación o acción |
|---|---|---|
| #24 | Sin RFC | Agregó las RFC 009 a 019; es la propia documentación del proceso. Se justifica aquí |
| #9, #11, #15 a #25 | Ramas sin `SENSE-XX` | Anteriores a RFC-009 (2026-12-08), que fijó la convención |
| #32, #35 | Título `Feature/...` sin RFC en el título | La RFC está en la descripción; no siguieron la plantilla de título |
| #38, #53 | Sin Issue | RFC-015 se implementó sin Issue dedicado; la RFC lo registra como desviación |
| `43044f3` a `e6c65c6` (6 commits) | Commits directos en `develop`, sin PR, con formato `fix(ai-agent): …` en lugar de `SENSE-XX: … (RFC-NNN)` | Ajustes del prompt de RFC-015 y trazabilidad de RFC-013 y RFC-015, hechos tras la validación con el modelo real. El CI los validó en `develop`; quedan registrados aquí |
| RFC-017 (PR 1) | Commits directos en `develop` | La rama local seguía a `origin/develop`; registrado en RFC-017 y `historial-versiones.md` |

## 6. Herramientas

| Herramienta | Uso en SENSE |
|---|---|
| Git | Control de versiones, ramas, etiquetas anotadas, *merge commits* |
| GitHub | Repositorio, Issues con plantillas, Pull Requests con plantilla y revisión, Releases |
| GitHub Actions | `ci.yml` (validación en cada push y PR) y `release.yml` (publicación de versiones) |
| Docker y Docker Compose | Imágenes multi-etapa de frontend, backend y AI Agent; orquestación con PostgreSQL y Ollama |
| xUnit, Vitest, Testcontainers | Pruebas automatizadas; PostgreSQL real en las pruebas del backend |
| Markdown en `docs/` | RFC, líneas base, historial, evidencias e informe, versionados con el código |

## 7. Métricas

| Métrica | Valor (2026-12-10) |
|---|---|
| RFC | 19 (16 integradas, 2 en curso, 1 sin empezar, 1 retirada) |
| Issues | 24 (5 abiertos: #3, #5, #7, #8 ya resueltos sin cerrar, y #40 en curso) |
| Pull Requests integrados | 31 |
| Commits en `develop` | 138 (96 de trabajo y 42 *merges*) |
| Commits de trabajo por persona | Elian 44, Rachel 28, Tomás 24 |
| Ejecuciones del CI | 88: 78 verdes, 6 fallidas, 4 canceladas |
| Tiempo hasta el merge de un PR | Mediana 0,4 h · media 3,2 h |
| Pruebas automatizadas | 180, todas superadas |
| Versiones publicadas | 2 (`v0.1.0`, `v0.2.0`) |

_Se actualizan sobre `v1.0.0`._

## 8. Problemas encontrados y cómo se resolvieron

| Problema | Impacto | Resolución |
|---|---|---|
| Marcador de conflicto de merge en `.env.example` | La configuración quedó inválida | Se corrigió el archivo; el job `repositorio` del CI ahora busca marcadores de conflicto en todo el repositorio (RFC-007) |
| *empty compose file* en el CI (2026-12-04) | CI en rojo | El workflow llegó antes que `docker-compose.yml`. Se integró RFC-006 y el job `repositorio` verifica que Compose no esté vacío |
| PR #22 integrado en `main` en lugar de `develop` | `main` quedó por delante de `develop` | PR #23 (`main` → `develop`). `main` no se volvió a tocar hasta la versión final |
| Dockerfile del backend y commits de RFC-006 sin PR | Cambios sin revisión | Registrados en RFC-006; regla de revisión reforzada en RFC-009 |
| RFC-002 sin formalizar | Cambio sin RFC en el repositorio | RFC-005, retroactiva, regulariza el frontend |
| Prefijos de commit equivocados en RFC-010 (`SENSE-11`) | Trazabilidad cruzada con otro Issue | Registrado como desviación en RFC-010 |
| PR #35 integrado antes de subir el frontend | La mitad de RFC-010 quedó fuera | Segundo PR (#39); se verifica `develop` tras cada merge |
| Commits de RFC-017 directos en `develop` | Sin revisión | La rama se creó siguiendo `origin/develop`. `CONTRIBUTING.md` §3 indica crear las ramas con `--no-track` |
| `.gitignore` ocultaba `docs/evidencias/release/` | Evidencias sin versionar | Excepción en `.gitignore` (PR #43) |
| Modelo `deepseek-r1:1.5b` mezclaba español e inglés | Respuestas del asistente inservibles | Cambio a `qwen2.5:3b` (RFC-015) |
| Montos con formato `RD$1,500.00` en el contexto del asistente | El modelo respondía 500.00 | El backend envía los montos sin formato (`0a653ba`); encontrado en la validación con el modelo real |
| Instalación en un equipo con otra copia de SENSE | Contenedores y volúmenes compartidos | Nombres de recursos y puertos configurables (PR #55) |

## 9. Lecciones aprendidas y conclusiones

_Borrador; se cierra con el equipo sobre `v1.0.0`._

- **Escribir las RFC antes de implementar** ordenó la última semana: cada persona sabía qué
  le tocaba, de qué dependía y cuándo terminaba. Las RFC escritas después (RFC-005) sirvieron
  para regularizar, pero costaron más.
- **El CI pagó su coste pronto:** detectó el Compose vacío y el marcador de conflicto, y el
  fallo provocado de RFC-008 demostró que una prueba rota hace fallar el CI.
- **La trazabilidad se pierde en los detalles:** prefijos de commit, ramas que siguen a otra
  rama, PR integrados antes de tiempo. El script de auditoría los hace visibles, pero conviene
  ejecutarlo a mitad del proyecto y no solo al final.
- **Las evidencias hay que capturarlas al terminar cada RFC.** Las que se dejaron para después
  (CI de RFC-007, capturas del asistente de RFC-015) son las que siguen pendientes.
- **Proteger `main` y `develop` en GitHub** habría evitado el PR #22 en `main` y los commits
  directos en `develop` (RFC-017 y los ajustes del asistente).
- **Probar con el modelo real encuentra defectos que las pruebas con un modelo simulado no ven:**
  el formato de los montos confundía al modelo y solo apareció al validar con `qwen2.5:3b`.

## Anexo: pendientes para cerrar este informe

- [x] Crear el Issue de RFC-018 (#56).
- [x] Trazabilidad de RFC-013 y RFC-015 (Rachel, `a9a32b9`).
- [ ] Actualizar el estado y la trazabilidad de RFC-003, 004, 007 y 016.
- [ ] Evidencias de RFC-007 (capturas del CI y protección de ramas) y capturas de RFC-015 desde `/asistente`.
- [ ] Release de `v0.1.0` y etiquetas `v0.3.0`, `v1.0.0-rc.1` y `v1.0.0`.
- [ ] Auditoría física y métricas finales sobre `v1.0.0-rc.1`.
- [ ] Cerrar los Issues #3, #5, #7 y #8, ya resueltos.
- [ ] Exportar este informe a PDF si la entrega lo exige.
