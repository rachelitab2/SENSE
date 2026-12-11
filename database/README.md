# Base de datos

PostgreSQL 17. El esquema está en [`init/001_esquema.sql`](init/001_esquema.sql) y su documentación, con el
diagrama entidad-relación, en [`docs/modelo-datos.md`](../docs/modelo-datos.md).

## Cómo se aplica

Con Docker Compose, la carpeta `init/` se monta en `/docker-entrypoint-initdb.d`: PostgreSQL ejecuta sus scripts
**solo la primera vez**, cuando el volumen `postgres-data` está vacío. No hay migraciones: el esquema es un único
script SQL y el backend accede con Dapper.

> Si cambias el script y quieres aplicarlo, hay que recrear el volumen. **Esto borra todos los datos:**
>
> ```bash
> docker compose down -v
> docker compose up -d --build
> ```

## Datos de demostración

[`seed/datos_demo.sql`](seed/datos_demo.sql) carga el negocio de ejemplo de la demo (RFC-019). No está en
`init/`, así que **no** se carga automáticamente:

```bash
docker compose exec -T database psql -U sense -d sense -v ON_ERROR_STOP=1 < database/seed/datos_demo.sql
```

El acceso de demostración y el contenido están en [`docs/instalacion.md`](../docs/instalacion.md#4-datos-de-demostración).

Sobre una base de datos vacía fuera de Docker, consulta la sección «Cómo aplicar el esquema» de
[`docs/modelo-datos.md`](../docs/modelo-datos.md).

## Conexión

| Dato | Valor por defecto |
|---|---|
| Servidor | `localhost`, puerto `5432` (`POSTGRES_PORT`; solo accesible desde tu equipo) |
| Base de datos y usuario | `sense` (`POSTGRES_DB`, `POSTGRES_USER`) |
| Contraseña | La de `POSTGRES_PASSWORD` en tu `.env` |

Para abrir una consola SQL:

```bash
docker compose exec database psql -U sense -d sense
```

Las variables están descritas en [`docs/configuracion.md`](../docs/configuracion.md).
