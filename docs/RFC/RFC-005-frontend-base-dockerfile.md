# RFC-005: Frontend base y su Dockerfile (regularización)

| Campo | Valor |
|---|---|
| **ID** | RFC-005 |
| **Estado** | Implementada e integrada (regularización) |
| **Tipo** | Regularización |
| **Prioridad** | Alta |
| **Tamaño estimado** | S |
| **Requisito que cubre** | Entrega 1: #1 Dockerfile, #3 Archivo de dependencias |
| **Solicitante** | Equipo SENSE |
| **Responsable** | Rachel |
| **Revisor** | Elian |
| **Fecha** | 2026-12-05 |
| **Fecha objetivo** | 2026-12-06 |
| **Issue de implementación** | #12 / SENSE-10 |
| **Rama** | `feature/frontend-nginx-rfc006` → `develop` |
| **Depende de** | RFC-009 (convenciones) |
| **Línea base afectada** | BL-002 (v1.0.0) |

## Motivo
`frontend/` (React 19, Vite 8, ESLint y un `Dockerfile` multi-etapa con Nginx) ya está
en `develop`, pero ninguna RFC lo autorizó. Eso rompe la trazabilidad: hay elementos de
configuración en el repositorio sin una solicitud de cambio asociada.

Además hay dos problemas técnicos que conviene resolver ahora:
- El `Dockerfile` usa `node:25-alpine` y el workflow de CI usa Node 24, así que cada uno
  compila con una versión distinta.
- Nginx usa su configuración por defecto. Cuando el frontend tenga rutas (React Router,
  RFC-010), recargar `/productos` devolverá 404. Tampoco hay forma de que el frontend
  llegue al backend sin problemas de CORS.

## Alcance
Incluido:
- Documentar en esta RFC lo que ya existe en `frontend/`.
- Fijar la misma versión de Node (24 LTS) en el `Dockerfile` y en el CI.
- Agregar `frontend/nginx.conf` con:
  - `try_files $uri /index.html;` para que las rutas de la SPA funcionen al recargar.
  - `location /api/` con `proxy_pass` hacia `http://backend:8080`, usando
    `resolver 127.0.0.11` y una variable para que Nginx arranque aunque el backend no esté levantado.
- Copiar `nginx.conf` en la etapa final del `Dockerfile`.
- Actualizar `frontend/README.MD` con los comandos `dev`, `lint`, `build` y Docker.

Fuera de alcance:
- Pantallas de la aplicación (RFC-010 a RFC-015).
- Pruebas del frontend (RFC-008).

## Elementos de configuración afectados
| Elemento | Ruta | Acción |
|---|---|---|
| Dockerfile del frontend | `frontend/Dockerfile` | Modificado |
| Configuración de Nginx | `frontend/nginx.conf` | Nuevo |
| Dependencias | `frontend/package.json`, `frontend/package-lock.json` | Sin cambios (se documentan) |
| README del componente | `frontend/README.MD` | Modificado |

## Impacto
Todo el trabajo de frontend posterior se apoya en esta base. El proxy `/api` permite
que el frontend llame al backend con rutas relativas, sin configurar CORS ni URLs por entorno.

## Riesgos
| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| Nginx no arranca si no resuelve `backend` | Media | Alta | Usar `resolver 127.0.0.11 valid=10s;` y `set $backend http://backend:8080;` |
| Cambiar la versión de Node rompe el build | Baja | Media | El CI compila en el mismo PR |

## Plan de implementación
1. Crear el Issue y la rama desde `develop`.
2. Cambiar `FROM node:25-alpine` por `FROM node:24-alpine`.
3. Crear `nginx.conf` y agregar `COPY nginx.conf /etc/nginx/conf.d/default.conf` en la etapa final.
4. Probar con `docker compose up -d --build frontend` y abrir `http://localhost:3000/cualquier-ruta`.
5. Abrir el PR con `Closes #XX` y `RFC-005`.

## Reversión
Revertir el PR. El frontend vuelve a la configuración por defecto de Nginx.

## Pruebas y criterios de aceptación
- [ ] `docker compose build frontend` termina sin errores.
- [ ] `http://localhost:3000/` y `http://localhost:3000/ruta-inexistente` responden 200 con `index.html`.
- [ ] Con el backend levantado, `http://localhost:3000/api/health` responde `{"status":"ok"}`.
- [ ] Sin el backend, el contenedor del frontend sigue arrancando y sano.
- [ ] El `Dockerfile` y el CI usan la misma versión de Node.
- [ ] El pipeline de CI pasa en el PR.

## Evidencia requerida
Captura de `docker compose ps` con el frontend `healthy` y de `/api/health` respondiendo
a través del puerto 3000, en `docs/evidencias/docker/`.

## Trazabilidad
| Elemento | Referencia |
|---|---|
| Issue | #12 / SENSE-10 |
| Pull Request | #25 |
| Commit de merge | `abba8ac0afc26c1b7ff410823d241b49b6c2ff31` |
| Ejecución de CI | 8/8 comprobaciones aprobadas en PR #25 |
| Versión / etiqueta | Pendiente; no existe etiqueta Git |

## Aprobación
| Rol | Nombre | Decisión | Fecha |
|---|---|---|---|
| Solicitante | | | |
| Revisor | | | |
