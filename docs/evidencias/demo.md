# Ensayo general de la demostración — SENSE

RFC: RFC-019 · Guion: [`docs/demo/guion.md`](../demo/guion.md)

## Preparación de los datos (2026-12-11)

Prueba de `database/seed/datos_demo.sql` con un PostgreSQL local, el esquema
`database/init/001_esquema.sql` y el backend de `develop`:

| Comprobación | Resultado |
|---|---|
| Carga sobre una base recién creada | ✅ 30 productos y 603 ventas en 60 días |
| Segunda carga seguida (recargar antes de la demo) | ✅ Borra el negocio anterior y lo vuelve a crear con los mismos datos |
| Carga con la sesión en UTC (como en el contenedor) | ✅ Ventas entre las 8:00 y las 19:00 de Santo Domingo; 6 hoy, ninguna en el futuro |
| Login con `demo@sense.test` | ✅ El backend acepta el hash generado para la contraseña documentada |
| Dashboard | ✅ Ventas de hoy y del mes, gráfica de 30 días, más vendidos y 4 alertas de bajo inventario |
| `productos-demo-con-errores.csv` | ✅ 3 errores por fila (nombre vacío, precio negativo, cantidad "quince"); no se guarda nada |
| `productos-demo.csv` | ✅ 4 productos nuevos, 1 actualizado y 1 categoría nueva; desaparece la alerta del aceite |

Capturas: [dashboard 1](pruebas/RFC-019_dashboard-datos-demo-1_2026-12-11.jpg) ·
[dashboard 2](pruebas/RFC-019_dashboard-datos-demo-2_2026-12-11.jpg)

## Ensayo general

_Se completa después del ensayo sobre `v1.0.0`._

| Dato | Valor |
|---|---|
| Fecha y hora | |
| Equipo usado | |
| Versión | `v1.0.0` |
| Duración total | |
| Participantes | Tomás, Rachel, Elian |

| Parte del guion | Tiempo previsto | Tiempo real | Problemas |
|---|---|---|---|
| 1. Problema y solución | 1:00 | | |
| 2. Arquitectura y contenedores | 1:00 | | |
| 3. Instalación con una etiqueta | 0:30 | | |
| 4. Flujo principal | 3:30 | | |
| 5. Importación | 1:30 | | |
| 6. Asistente | 1:30 | | |
| 7. Gestión de configuración | 2:30 | | |
| 8. Lecciones y preguntas | 0:30 | | |

**Plan B:** video de respaldo grabado: ☐ · Capturas del asistente desde `/asistente`: ☐

**Correcciones después del ensayo:**
