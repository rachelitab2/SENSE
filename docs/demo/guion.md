# Guion de la demostración — SENSE

RFC: RFC-019 · Duración objetivo: **12 minutos** (máximo 15) · Versión que se presenta: `v1.0.0`

## Antes de la presentación (el día anterior)

| # | Tarea | Comando o comprobación |
|---|---|---|
| 1 | Clonar la versión final en el equipo de la demo | `git clone https://github.com/rachelitab2/SENSE.git && cd SENSE && git checkout v1.0.0` |
| 2 | Crear `.env` con un `JWT_SECRET` propio | `cp .env.example .env` (ver `docs/instalacion.md`, paso 2) |
| 3 | Construir y arrancar | `docker compose up -d --build`; los servicios deben quedar `healthy` |
| 4 | Descargar el modelo (sin internet el día de la demo no se puede) | `docker compose exec ollama ollama pull qwen2.5:3b` |
| 5 | Cargar los datos de demostración | `docker compose exec -T database psql -U sense -d sense -v ON_ERROR_STOP=1 < database/seed/datos_demo.sql` |
| 6 | Calentar el modelo con una pregunta, para que la primera respuesta en vivo no tarde | Preguntar en `/asistente`: "¿Cuánto vendí hoy?" |
| 7 | Abrir las pestañas de la sección 7 | Ver "Pestañas preparadas" |
| 8 | Comprobar el plan B | Video y capturas en el equipo, sin depender de internet |

**El día de la demo**, 30 minutos antes: volver a ejecutar el paso 5. Las ventas de "hoy" se
calculan con la hora de la carga, y las pruebas del ensayo pueden haber cambiado productos e inventario.

## Acceso de demostración

| Dato | Valor |
|---|---|
| URL | http://localhost:3000 |
| Correo | `demo@sense.test` |
| Contraseña | `SenseDemo2026!` (solo existe en los datos de demostración) |
| Negocio | Colmado La Esquina: 30 productos, 60 días de ventas, 4 productos bajo su mínimo |

## Guion

| # | Parte | Tiempo | Presenta | Qué se muestra |
|---|---|---|---|---|
| 1 | Problema y solución | 1:00 | Tomás | Diapositivas 1 a 3 |
| 2 | Arquitectura y contenedores | 1:00 | Elian | Diapositiva 4; `docker compose ps` con los 5 servicios `healthy` |
| 3 | Instalación con una etiqueta | 0:30 | Elian | Diapositiva 5; comandos ya ejecutados (no se construye en vivo) |
| 4 | Flujo principal | 3:30 | Rachel | Login → dashboard → producto → venta → dashboard |
| 5 | Importación | 1:30 | Elian | CSV con errores y CSV correcto |
| 6 | Asistente | 1:30 | Rachel | Dos o tres preguntas |
| 7 | Gestión de configuración | 2:30 | Tomás | RFC → Issue → PR → CI → CHANGELOG → Release |
| 8 | Lecciones aprendidas y preguntas | 0:30 + preguntas | Tomás | Diapositivas 9 y 10 |

### 4. Flujo principal (Rachel, 3:30)

1. Iniciar sesión con el acceso de demostración.
2. **Dashboard:** leer las ventas de hoy y del mes, la gráfica de 30 días, los más vendidos y
   las **4 alertas de bajo inventario** (aceite, cloro, jugo y papel higiénico).
3. **Productos → Nuevo producto:** `Pan de agua (unidad)`, código `PAN-02`, categoría
   *Granos y despensa*, precio 10, costo 6, cantidad 3, stock mínimo 10.
   Decir: "queda por debajo del mínimo a propósito".
4. **Ventas → Nueva venta:** 2 × `Arroz selecto 5 lb` + 1 × `Leche entera 1 L` + 2 × `Pan de agua`.
   Registrar y mostrar el mensaje de confirmación.
5. Volver al **Dashboard:** subieron las ventas de hoy y aparece una **quinta alerta** (el pan).

### 5. Importación (Elian, 1:30)

1. **Importar** → subir `docs/plantillas/productos-demo-con-errores.csv`.
   SENSE marca 3 errores por fila (nombre vacío, precio negativo, cantidad "quince") y **no guarda nada**.
2. Subir `docs/plantillas/productos-demo.csv`: 4 productos nuevos, 1 actualizado y una
   categoría nueva (*Panadería*).
3. El aceite se repuso (24 unidades): desaparece su alerta.

### 6. Asistente (Rachel, 1:30)

Preguntas probadas (ver `docs/evidencias/pruebas/RFC-015-validacion.md`):

1. "¿Cuánto vendí este mes?"
2. "¿Hay productos bajo el stock mínimo?"
3. "¿Cuánto gasté en proveedores este mes?" → responde que **no tiene esa información**: no inventa datos.

Si tarda más de 20 segundos, pasar al plan B (capturas) sin esperar.

### 7. Gestión de configuración (Tomás, 2:30)

Se sigue un cambio real de punta a punta, **RFC-012 (ventas)**:

1. `docs/RFC/RFC-012-ventas.md`: motivo, alcance, riesgos y criterios de aceptación.
2. Issue **#42** (SENSE-42): la autorización.
3. PR **#44**: plantilla, revisión de otro integrante y los checks del CI en verde.
4. Pestaña **Actions**: el job de pruebas del backend con PostgreSQL real.
5. `CHANGELOG.md`, sección `[0.3.0]`: la entrada cita RFC-012 y #44.
6. **Releases**: `v1.0.0`, creado por `release.yml`, con las notas y el build.
7. Cerrar con el informe (`docs/informe-final-scm.md`): 31 PR auditados, líneas base y métricas.

### Pestañas preparadas

1. La aplicación: http://localhost:3000
2. https://github.com/rachelitab2/SENSE/blob/v1.0.0/docs/RFC/RFC-012-ventas.md
3. https://github.com/rachelitab2/SENSE/issues/42
4. https://github.com/rachelitab2/SENSE/pull/44
5. https://github.com/rachelitab2/SENSE/actions
6. https://github.com/rachelitab2/SENSE/blob/v1.0.0/CHANGELOG.md
7. https://github.com/rachelitab2/SENSE/releases/tag/v1.0.0

## Plan B

| Si falla… | Se hace |
|---|---|
| El asistente tarda o no responde | Mostrar las capturas de `docs/evidencias/pruebas/RFC-015_*` y seguir |
| Docker o la aplicación | Reproducir el video de la demo completa (grabado en el ensayo) |
| Internet (parte de GitHub) | Capturas de `docs/evidencias/release/` y del CI, y el informe en PDF |
| Una venta o producto queda mal en vivo | Seguir con el guion; se recarga la demo al terminar (paso 5) |

## Después del ensayo

Registrar la fecha, la duración por parte y los problemas en
[`docs/evidencias/demo.md`](../evidencias/demo.md), y corregir el guion si una parte se pasa de tiempo.
