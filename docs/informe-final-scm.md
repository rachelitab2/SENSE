# Informe final de gestión de configuración — SENSE

| Dato | Valor |
|---|---|
| Proyecto | SENSE: gestión y análisis operativo para pequeños negocios |
| Repositorio | [rachelitab2/SENSE](https://github.com/rachelitab2/SENSE) |
| Equipo | Tomás (líder, SCM), Rachel (frontend y documentación), Elian (backend y base de datos) |
| Periodo | 2026-11-27 a 2026-12-12 |
| RFC | RFC-018 |
| Estado del informe | **Final** sobre la candidata `v1.0.0-rc.1` (`af48efc`, 2026-12-11), que se publica como `v1.0.0` |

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
| Datos de demostración y presentación | `database/seed/`, `docs/demo/`, `docs/presentacion/` | Tomás | RFC-019 |

La candidata `v1.0.0-rc.1` contiene 221 archivos (sección 5.2). Los secretos no se versionan: `.env`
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

Estado al 2026-12-11, contrastado con los PR integrados. El índice de RFC se corrigió con
esta auditoría donde no coincidía (RFC-001, 003, 004, 007 y 016).

| RFC | Título | Responsable | Issue | PR | Estado real | Observaciones |
|---|---|---|---|---|---|---|
| RFC-001 | Inicialización | Tomás | #10 | #9, #11 | Integrada (`v0.1.0`) | Índice: "Autorizada" sin PR; corregido |
| RFC-002 | Frontend React y Docker | Rachel | #14 | #15 | Retirada; sustituida por RFC-005 | No se formalizó en el repositorio |
| RFC-003 | Modelo de datos | Elian | #16 | #19 | Integrada | Índice: "Autorizada" sin PR; corregido |
| RFC-004 | API base | Elian | #17 | #20 | Integrada | Índice: "Autorizada" sin PR; corregido |
| RFC-005 | Frontend base y Dockerfile (regularización) | Rachel | #12 | #25 | Integrada | RFC retroactiva |
| RFC-006 | Contenedorización | Tomás | #7, #13, #18 | #21, #22, #23, #33 | Integrada | Dockerfile del backend sin PR identificado |
| RFC-007 | Integración continua | Tomás | #8 | #22, #23, #32 | Integrada; **faltan capturas** | Índice: "Propuesta"; corregido. `release/**` se agregó en RFC-017 (#62) |
| RFC-008 | Pruebas automatizadas | Elian | #29 | #30, #31 | Integrada | |
| RFC-009 | Proceso de cambios | Rachel | #26 | #27, #28 | Integrada | |
| RFC-010 | Autenticación | Tomás | #34 | #35, #39 | Integrada (`v0.2.0`) | |
| RFC-011 | Productos e inventario | Elian | #36 | #41, #48 | Integrada | |
| RFC-012 | Ventas | Elian | #42 | #44, #48, #49 | Integrada | |
| RFC-013 | Dashboard, reportes y alertas | Rachel | #50 | #51 | Integrada | Trazabilidad completada después del merge (`a9a32b9`) |
| RFC-014 | Importación CSV y Excel | Elian | #45 | #46, #48 | Integrada | |
| RFC-015 | AI Agent y asistente | Rachel | — | #38, #53 | Integrada | Sin Issue, registrado en la RFC. Ajustes del prompt con commits directos (sección 5.3). Faltan las capturas de la interfaz |
| RFC-016 | Documentación e instalación | Elian | #37 | #47, #52, #54, #55 | Integrada | Índice: "Propuesta" sin PR; corregido |
| RFC-017 | Versionado y release | Tomás | #40 | PR 1 sin PR, #43, #58, #62 | Se cierra con `v1.0.0` | `v0.1.0` a `v1.0.0-rc.1` publicadas |
| RFC-018 | Evidencias e informe de SCM | Tomás | #56 | #57 y este PR | Se cierra con `v1.0.0` | |
| RFC-019 | Datos de demo y presentación | Tomás | #59 | #61 (y #60 en `main`, por error) | Integrada (`v1.0.0-rc.1`) | Falta el ensayo general |

Resumen: 16 RFC integradas, 2 que se cierran con `v1.0.0` (RFC-017 y RFC-018) y 1 retirada
(RFC-002). Las tablas de trazabilidad dentro de RFC-003, 004, 007 y 016 son de sus responsables y
siguen incompletas (anexo).

### 3.3 Revisión e integración

- **36 Pull Requests integrados**: 13 de Tomás, 13 de Elian y 10 de Rachel. 33 en `develop`,
  1 en `release/1.0.0` (#62) y 2 en `main` por error (#22 y #60; ver sección 8).
- **Tiempo desde que se abre un PR hasta su merge:** mediana de 0,3 horas y media de 2,8 horas.
- **Revisión:** los PR #61 y #62 se integraron sin una aprobación registrada (sección 5.3).
- **GitHub Actions:** 107 ejecuciones. CI: 104 (93 en verde, 7 fallidas, una de ellas provocada a
  propósito, y 4 canceladas por un push posterior). Release: 3, todas en verde. Detalle en el
  [reporte de pruebas](evidencias/reporte-pruebas.md#en-el-ci).

## 4. Registro del estado de la configuración

### 4.1 Líneas base

| Línea base | Versión | Commit | Estado | Registro |
|---|---|---|---|---|
| BL-001: inicialización | `v0.1.0` | `0e5a483` (PR #11) | Establecida, regularizada por RFC-017 | [`lineas-base-001.md`](lineas-base-001.md#bl-001--línea-base-de-inicialización-del-proyecto) |
| BL-002: versión final | `v1.0.0` | _merge de `release/1.0.0` → `main`_ | Se establece con `v1.0.0`; su contenido es el auditado en `v1.0.0-rc.1` (sección 5.2) | [`lineas-base-001.md`](lineas-base-001.md#bl-002--línea-base-de-la-versión-final) |

### 4.2 Versiones

Política SemVer en `CONTRIBUTING.md` §9. Cada etiqueta `v*` ejecuta `release.yml`, que
valida con `ci.yml`, construye las imágenes `sense/*:X.Y.Z` y publica el GitHub Release
con las notas del `CHANGELOG.md`.

| Versión | Fecha | Commit | Contenido | Release |
|---|---|---|---|---|
| `v0.1.0` | 2026-11-28 | `0e5a483` | BL-001 | Etiqueta creada; Release manual pendiente |
| `v0.2.0` | 2026-12-09 | `f82950d` | Infraestructura (RFC-003 a 009), RFC-010, AI Agent | [Release](https://github.com/rachelitab2/SENSE/releases/tag/v0.2.0), [run](https://github.com/rachelitab2/SENSE/actions/runs/48450999333) en verde |
| `v0.3.0` | 2026-12-11 | `5657a10` (PR #58) | MVP funcional (RFC-011 a 015) y documentación (RFC-016) | [Release](https://github.com/rachelitab2/SENSE/releases/tag/v0.3.0), [run](https://github.com/rachelitab2/SENSE/actions/runs/48712376650) en verde |
| `v1.0.0-rc.1` | 2026-12-11 | `af48efc` (PR #62, en `release/1.0.0`) | Candidata: datos de demo y presentación (RFC-019) | [Release](https://github.com/rachelitab2/SENSE/releases/tag/v1.0.0-rc.1) (*prerelease*), [run](https://github.com/rachelitab2/SENSE/actions/runs/48717313129) en verde |
| `v1.0.0` | _pendiente_ | | Versión final, BL-002 | |

Detalle: [`historial-versiones.md`](historial-versiones.md) y [`CHANGELOG.md`](../CHANGELOG.md).

### 4.3 Registro de cambios

- **`CHANGELOG.md`** (formato *Keep a Changelog*): cada entrada cita su RFC y su PR.
- **Índice de RFC** ([`docs/RFC/README.md`](RFC/README.md)): estado, Issue, PR y versión de cada RFC.
- **Tabla de trazabilidad de cada RFC:** Issue, PR, commit de merge, run del CI y versión.

## 5. Auditoría

### 5.1 Auditoría funcional

Se comparó la candidata `v1.0.0-rc.1` con los criterios de aceptación del MVP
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

Pruebas automatizadas sobre `v1.0.0-rc.1` (2026-12-11): **180 de 180 superadas** (119 del
backend, 8 del AI Agent y 53 del frontend), lint y build del frontend sin errores; cobertura
del backend: líneas 74,0 %, ramas 54,6 %. Las pruebas manuales se hicieron entre el 2026-12-09
y el 2026-12-11 sobre `develop`; desde `v0.3.0` solo cambió documentación.

### 5.2 Auditoría física

Se hizo sobre la etiqueta `v1.0.0-rc.1` (`af48efc`) el 2026-12-11. Comprueba que la candidata
contiene los elementos de configuración de BL-002 y nada más.

| Comprobación | Comando | Resultado |
|---|---|---|
| Elementos de la etiqueta | `git ls-tree -r --name-only v1.0.0-rc.1` | 221 archivos ([lista](evidencias/scm/elementos-v1.0.0-rc.1.txt)) |
| La etiqueta es la rama congelada | `git diff v1.0.0-rc.1 origin/release/1.0.0` | Sin diferencias |
| Sin artefactos de compilación | Búsqueda de `bin/`, `obj/`, `node_modules/`, `dist/`, `TestResults/` | Ninguno |
| Sin secretos | Búsqueda de `.env`, certificados y contraseñas o claves con valor | Ninguno. Solo los valores de ejemplo de `.env.example` y el acceso de demostración documentado (RFC-019) |
| Cambios desde `v0.3.0` | `git diff --stat v0.3.0 v1.0.0-rc.1` | 20 archivos, todos de `docs/`, `database/seed/` y `.github/workflows/ci.yml`; ningún cambio funcional |
| Se construye y arranca | Run de `release.yml` sobre la etiqueta | Validación completa del CI (incluido `docker compose up` con los servicios `healthy`) e imágenes `sense/*:1.0.0-rc.1` construidas |

| Componente | Archivos |
|---|---|
| `backend/` | 56 |
| `frontend/` | 46 |
| `ai-agent/` | 13 |
| `database/` | 3 |
| `.github/` | 5 |
| `docs/` | 90 |
| `scripts/` y raíz | 8 |

`v1.0.0` se etiqueta sobre el merge de `release/1.0.0` en `main`. Entre la candidata y la versión
final solo entran este informe y el registro de la versión (documentación), lo que se comprueba
con `git diff --stat v1.0.0-rc.1 v1.0.0` al publicarla.

### 5.3 Auditoría de trazabilidad

[`scripts/auditoria-trazabilidad.sh`](../scripts/auditoria-trazabilidad.sh) revisa cada PR
integrado en `develop`, `main` y `release/*`. Se ejecutó dos veces:

| Comprobación | 2026-12-10 (`develop`) | 2026-12-11 (`v1.0.0-rc.1`) |
|---|---|---|
| PR integrados | 31 | 36 |
| El PR cita una RFC | 30 | 35 |
| El PR enlaza un Issue | 18 | 21 |
| La rama sigue la convención `tipo/SENSE-XX-descripcion` | 13 | 18 |

Salidas: [2026-12-10](evidencias/scm/auditoria-trazabilidad_2026-12-10.txt) ·
[2026-12-11](evidencias/scm/auditoria-trazabilidad_2026-12-11_v1.0.0-rc.1.txt).

Excepciones:

| PR o commits | Problema | Justificación o acción |
|---|---|---|
| #24 | Sin RFC | Agregó las RFC 009 a 019; es la propia documentación del proceso. Se justifica aquí |
| #9, #11, #15 a #25 | Ramas sin `SENSE-XX` | Anteriores a RFC-009 (2026-12-08), que fijó la convención |
| #32, #35, #57, #61 | Título automático (`Feature/...`, `Docs/...`) sin `[RFC-NNN]` | La RFC está en la descripción; no se usó el título preparado |
| #38, #53 | Sin Issue | RFC-015 se implementó sin Issue dedicado; la RFC lo registra como desviación |
| #60, #62 | Sin Issue enlazado en la descripción | Son de RFC-019 (#59) y RFC-017 (#40); el número de la rama y la RFC los relacionan |
| #60 | Integrado en `main` en lugar de `develop` | Ver sección 8. Su contenido entró en `develop` con el PR #61 |
| #61, #62 | Integrados sin una aprobación registrada | El autor los integró sin la revisión exigida por RFC-009; el CI estaba en verde |
| `32eca43` | Backend del dashboard (RFC-013) en `develop` sin PR | Se revisó después como parte del PR #51 (frontend); registrado aquí |
| `43044f3` a `e6c65c6` (6 commits) | Commits directos en `develop`, sin PR, con formato `fix(ai-agent): …` | Ajustes del prompt de RFC-015 y trazabilidad de RFC-013 y RFC-015, tras la validación con el modelo real. El CI los validó en `develop` |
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

Datos del 2026-12-11 sobre `v1.0.0-rc.1`, obtenidos de git y de la API de GitHub.

| Métrica | Valor |
|---|---|
| RFC | 19: 16 integradas, 2 que se cierran con `v1.0.0` y 1 retirada |
| Issues | 26 (abiertos: #7 y #8, resueltos; #40, #56 y #59, que se cierran con `v1.0.0`) |
| Pull Requests integrados | 36: Tomás 13, Elian 13, Rachel 10 |
| Commits en la candidata | 160: 114 de trabajo y 46 *merges* |
| Commits de trabajo por persona | Elian 44, Tomás 36, Rachel 34 |
| Ejecuciones de GitHub Actions | 107: CI 104 (93 verdes, 7 fallidas, 4 canceladas) y Release 3 (todas verdes) |
| Tiempo hasta el merge de un PR | Mediana 0,3 h · media 2,8 h |
| Pruebas automatizadas | 180, todas superadas sobre `v1.0.0-rc.1`; cobertura de líneas del backend 74,0 % |
| Elementos de configuración | 221 archivos en `v1.0.0-rc.1` |
| Versiones publicadas | `v0.1.0`, `v0.2.0`, `v0.3.0` y `v1.0.0-rc.1`; `v1.0.0` al integrar en `main` |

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
| El CI no se ejecutaba en `release/**` | Las correcciones del congelamiento habrían entrado sin validar | `ci.yml` se ejecuta con push y PR en `release/**` (PR #62) |
| PR #60 (RFC-019) integrado en `main` en lugar de `develop` | `main` volvió a adelantarse a `develop`, como con el PR #22 | El mismo contenido entró en `develop` con el PR #61. Se comprobó que integrar `release/1.0.0` en `main` no tiene conflictos y deja exactamente el contenido de la candidata; no hizo falta reescribir `main` |
| Títulos automáticos de PR y PR sin aprobación | Trazabilidad más difícil de seguir en GitHub | Registrados en la sección 5.3; la protección de ramas (RFC-007) exige la revisión |

## 9. Lecciones aprendidas y conclusiones

- **Escribir las RFC antes de implementar** ordenó la última semana: cada persona sabía qué
  le tocaba, de qué dependía y cuándo terminaba. Las RFC escritas después (RFC-005) sirvieron
  para regularizar, pero costaron más.
- **El CI pagó su coste pronto:** detectó el Compose vacío y el marcador de conflicto, y el
  fallo provocado de RFC-008 demostró que una prueba rota hace fallar el CI. `release.yml`
  reutiliza el mismo CI, así que ninguna versión se publicó sin validar.
- **La trazabilidad se pierde en los detalles:** prefijos de commit, ramas que siguen a otra
  rama, títulos automáticos, PR integrados en la rama equivocada. El script de auditoría los hace
  visibles, pero conviene ejecutarlo a mitad del proyecto y no solo al final.
- **La rama base de un PR hay que revisarla siempre.** Dos PR (#22 y #60) terminaron en `main`
  porque GitHub la propone por defecto. Proteger `main`, `develop` y `release/*` desde el
  primer día lo habría impedido, igual que los commits directos.
- **Las evidencias hay que capturarlas al terminar cada RFC.** Las que se dejaron para después
  (CI de RFC-007, capturas del asistente de RFC-015) son las que quedaron pendientes.
- **Probar con el modelo real encuentra defectos que las pruebas con un modelo simulado no ven:**
  el formato de los montos confundía al modelo y solo apareció al validar con `qwen2.5:3b`.
- **Versiones intermedias:** etiquetar `v0.2.0` y `v0.3.0` probó el workflow de release antes de
  la versión final y dejó un historial que se puede reconstruir con `git checkout`.

**Conclusión.** SENSE se entrega con sus cuatro actividades de SCM aplicadas: 19 RFC identifican
cada cambio, el control de cambios pasa por Issues, PR y CI, el estado se registra en dos líneas
base, cinco versiones y un CHANGELOG, y las auditorías funcional, física y de trazabilidad muestran
que la versión final contiene lo aprobado. Las desviaciones encontradas están registradas y
justificadas en este informe.

## Anexo: pendientes al cerrar el informe

Pendientes que no bloquean la versión final; cada uno tiene su responsable.

- [x] Issues de RFC-018 (#56) y RFC-019 (#59); trazabilidad de RFC-013 y RFC-015.
- [x] Etiquetas `v0.3.0` y `v1.0.0-rc.1`; auditoría física y métricas sobre la candidata.
- [x] Este informe en PDF: [`informe-final-scm.pdf`](informe-final-scm.pdf).
- [ ] `v1.0.0`, BL-002 y su registro en `develop` (RFC-017, Tomás).
- [ ] Tablas de trazabilidad dentro de RFC-003, 004 y 016 (Elian) y RFC-007 (Tomás).
- [ ] Capturas de RFC-007 (CI y protección de ramas) y del asistente desde `/asistente` (RFC-015, Rachel).
- [ ] Release manual de `v0.1.0` y aprobación de BL-001 en el Issue #40 (Rachel).
- [ ] Ensayo general de la demo sobre `v1.0.0` (RFC-019, los tres).
- [ ] Cerrar los Issues #7, #8, #40, #56 y #59.
