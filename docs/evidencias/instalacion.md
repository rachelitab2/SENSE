# Evidencia: prueba de instalación en limpio (RFC-016)

> **Estado: prueba práctica realizada; validación independiente pendiente.**
>
> Se realizó una instalación de SENSE en una carpeta nueva y se verificó el funcionamiento de los servicios y las operaciones principales. La prueba recibió asistencia durante el proceso, por lo que no se considera una validación realizada exclusivamente siguiendo la guía de instalación.

## 1. Datos de la prueba

| Dato | Valor |
|---|---|
| Quién la hizo | Rachel |
| Fecha | 10/12/2026 |
| Equipo y sistema operativo | Windows (versión y especificaciones del equipo pendientes) |
| Versión de Docker Desktop | 4.102.0 |
| Commit probado (`git rev-parse --short HEAD`) | `7b350ed` |
| Tiempo total, desde `git clone` hasta ver la aplicación | No cronometrado |
| Tiempo de descarga del modelo de IA | No cronometrado |

## 2. Lista de comprobación

| Paso | Resultado | Notas |
|---|---|---|
| `git clone` y copiar `.env.example` a `.env` | Sí | Se clonó el repositorio en una carpeta nueva y se configuró el archivo `.env`. |
| `docker compose up -d --build` termina sin errores | Sí, después de ajustes | Se construyeron las imágenes y se levantaron los servicios. Fue necesario ajustar localmente el archivo Compose para aislar los recursos Docker. |
| `docker compose ps` muestra los servicios como `healthy` | Sí | Los cinco servicios quedaron saludables: frontend, backend, AI Agent, PostgreSQL y Ollama. |
| Se descarga el modelo (`ollama pull qwen2.5:3b`) | Sí | La descarga del modelo se completó correctamente. |
| La aplicación muestra la pantalla de inicio de sesión | Sí, con puerto alternativo | Se accedió mediante `http://localhost:3100` en lugar del puerto predeterminado 3000, para evitar conflictos con otros servicios. |
| Se puede registrar un negocio e iniciar sesión | Sí | Se registró el negocio SUPERDONAS y se inició sesión correctamente. |
| Se crea un producto y se registra una venta | Sí | Se creó un producto y se registró una venta de 7 unidades por RD$805.00. El inventario se descontó correctamente. |
| Se importa la plantilla CSV de `docs/plantillas/` | Sí | Se importaron tres productos de prueba y aparecieron correctamente en el catálogo. |

## 3. Problemas encontrados y observaciones

| Problema | Cómo se resolvió | ¿Hay que corregir la guía? |
|---|---|---|
| El archivo Compose utilizaba nombres fijos para la red y los volúmenes, provocando que la instalación de prueba compartiera recursos Docker con otra instalación de SENSE. | Se detuvieron y eliminaron únicamente los contenedores correspondientes a la prueba. Posteriormente, se modificó localmente el archivo Compose para generar recursos independientes y se recrearon los servicios. | Sí. Conviene documentar cómo aislar los recursos de Docker Compose cuando existen varias instalaciones de SENSE. También se debe evaluar la incorporación del ajuste al Compose del repositorio. |
| Los puertos predeterminados podían entrar en conflicto con servicios que ya estaban activos en el equipo. | Se utilizaron los puertos alternativos 3100, 5100, 5101, 11435 y 5433 durante la prueba. | Sí. Conviene explicar cómo modificar los puertos mediante el archivo `.env` y cómo acceder a la aplicación utilizando el puerto configurado. |

## 4. Conclusión

La instalación práctica de SENSE se completó satisfactoriamente después de resolver los problemas encontrados durante el proceso.

Se verificó el funcionamiento de los cinco servicios, la descarga del modelo de IA, el registro e inicio de sesión, la creación de productos, el registro de ventas con actualización del inventario y la importación de productos mediante CSV.

Durante la prueba se identificaron dos aspectos que requieren atención: el aislamiento de los recursos Docker entre distintas instalaciones y la configuración de puertos alternativos cuando existen conflictos en el equipo.

Los ajustes realizados en el archivo Compose fueron locales y no deben considerarse incorporados al repositorio hasta que se revisen y se integren formalmente.

La prueba recibió asistencia durante su ejecución. Por tanto, queda pendiente una validación independiente en la que otra persona siga exclusivamente los pasos documentados en `docs/instalacion.md`, sin asistencia externa, tal como exige RFC-016.

**Commit probado:** `7b350ed`

**Resultado:** funcionamiento práctico satisfactorio, con observaciones pendientes de revisión y validación independiente.

**Estado de RFC-016:** validación independiente pendiente.

---

## 5. Seguimiento (correcciones a raíz de esta prueba)

| Hallazgo | Corrección |
|---|---|
| Red y volúmenes con nombre fijo: dos copias compartían datos | `docker-compose.yml` usa ahora `${COMPOSE_PROJECT_NAME:-sense}` en la red y los volúmenes. Por defecto los nombres no cambian (`sense-network`, `sense-postgres-data`, `sense-ollama-data`). Documentado en `docs/instalacion.md` y `docs/configuracion.md` |
| Puertos por defecto en conflicto | `docs/instalacion.md` explica cómo cambiarlos en `.env` y cómo entrar por el puerto elegido (con un ejemplo completo) |

La validación independiente (otra persona, sin asistencia, solo con `docs/instalacion.md`) sigue pendiente; ahora
debería hacerse con estas correcciones ya integradas.
