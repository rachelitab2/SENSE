# Evidencias de Docker — RFC-006

Evidencia requerida por [RFC-006](../../RFC/RFC-006-contenedorizacion.md). El detalle de los
servicios está en [docs/docker-compose.md](../../docker-compose.md).

Nombre de cada archivo: `RFC-006_<descripcion>_<AAAA-MM-DD>.<png|txt>`.

| Evidencia | Comando | Archivo | Estado |
|---|---|---|---|
| Configuración válida | `docker compose config -q` | [RFC-006_compose-config_2026-12-09.txt](RFC-006_compose-config_2026-12-09.txt) | Completado |
| Imágenes construidas | `docker compose build frontend backend` | `RFC-006_build_<fecha>.txt` | Pendiente |
| Servicios en estado *healthy* | `docker compose up -d --build` y `docker compose ps` | `RFC-006_compose-ps_<fecha>.png` | Pendiente |
| Backend conectado a PostgreSQL | `curl http://localhost:5000/api/health/database` → `{"status":"ok"}` | `RFC-006_health-database_<fecha>.png` | Pendiente |
| Sin cadena de conexión en la imagen | `docker history --no-trunc sense/backend:dev \| grep -i password` (sin resultados) | `RFC-006_imagen-sin-secretos_<fecha>.txt` | Pendiente |
| Job `docker` del CI en verde con la prueba del backend | — | Enlace al run | Pendiente |

Pasos desde un clon limpio:

```bash
cp .env.example .env
docker compose up -d --build
docker compose ps
curl http://localhost:5000/api/health/database
docker compose down
```
