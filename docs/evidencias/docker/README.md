# Evidencias de Docker — RFC-006

Evidencia requerida por [RFC-006](../../RFC/RFC-006-contenedorizacion.md). El detalle de los
servicios está en [docs/docker-compose.md](../../docker-compose.md).

Nombre de cada archivo: `RFC-006_<descripcion>_<AAAA-MM-DD>.<png|txt>`.

| Evidencia | Comando | Archivo | Estado |
|---|---|---|---|
| Configuración válida | `docker compose config -q` | [RFC-006_compose-config_2026-12-09.txt](RFC-006_compose-config_2026-12-09.txt) | Completado |
| Imágenes construidas | `docker compose build frontend backend` | [RFC-006_build_2026-12-09.txt](RFC-006_build_2026-12-09.txt) | Completado |
| Servicios en estado *healthy* | `docker compose up -d --build` y `docker compose ps` | [RFC-006_compose-ps_2026-12-09.txt](RFC-006_compose-ps_2026-12-09.txt) | Completado |
| Backend conectado a PostgreSQL | `curl http://localhost:5000/api/health/database` → `{"status":"ok"}` | [RFC-006_health-database_2026-12-09.txt](RFC-006_health-database_2026-12-09.txt) | Completado |
| Revisión del historial de la imagen (sin credenciales visibles) | `docker history --no-trunc sense/backend:dev` | [RFC-006_image-history_2026-12-09.txt](RFC-006_image-history_2026-12-09.txt) | Completado |
| Job `docker` del CI en verde con la prueba del backend | CI #8 — commit `ef363ba` | [Ver ejecución](https://github.com/rachelitab2/SENSE/actions/runs/47956269350) | Completado |

Pasos desde un clon limpio:

```bash
cp .env.example .env
docker compose up -d --build
docker compose ps
curl http://localhost:5000/api/health/database
docker compose down
```
