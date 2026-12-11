# RFC-019: Datos de demostración, presentación y demo

| Campo | Valor |
|---|---|
| **ID** | RFC-019 |
| **Estado** | En implementación |
| **Tipo** | Documentación · Funcional (datos) |
| **Prioridad** | Media |
| **Tamaño estimado** | M |
| **Requisito que cubre** | Entrega 2: #8 Presentación y demostración |
| **Solicitante** | Equipo SENSE |
| **Responsable** | Tomás (la demo la presentan los tres; reparto en el guion) |
| **Revisor** | Rachel |
| **Fecha** | 2026-12-05 |
| **Fecha objetivo** | 2026-12-11 (ensayo general) |
| **Issue de implementación** | SENSE-59 (#59) |
| **Rama** | `feature/SENSE-59-demo` → `develop` |
| **Depende de** | RFC-010 a RFC-015 (los datos); RFC-017 (se presenta `v1.0.0`) |
| **Línea base afectada** | BL-002 (v1.0.0) |

## Motivo
La entrega final incluye una presentación y una demostración. Para que la demo sea
reproducible hacen falta datos realistas que se carguen con un comando, un guion fijo y un
plan B por si el modelo de IA tarda o falla.

## Alcance
Incluido:
- **Datos de demo** en `database/seed/datos_demo.sql`. **No** van en `database/init/`, para que
  no se carguen en todas las instalaciones. Contenido: un negocio de ejemplo (por ejemplo, un
  colmado), un usuario propietario con contraseña documentada, unas 5 categorías, unos 30 productos
  (algunos bajo su mínimo) y unos 60 días de ventas. Se cargan con:
  `docker compose exec -T database psql -U sense -d sense < database/seed/datos_demo.sql`
  (documentado en `docs/instalacion.md`).
- Archivo `docs/plantillas/productos-demo.csv` para mostrar la importación en vivo.
- **Guion** (`docs/demo/guion.md`), de 10 a 15 minutos:
  1. Problema y solución (1 min).
  2. Arquitectura y contenedores (1 min).
  3. Clonar `v1.0.0` y levantar con `docker compose up` (o mostrarlo ya levantado).
  4. Login → Dashboard con alertas → crear un producto → registrar una venta → ver el dashboard actualizado.
  5. Importar el CSV con un error y luego corregido.
  6. Preguntas al asistente.
  7. SCM: una RFC → su Issue → su PR con la revisión → el run del CI → el CHANGELOG → el release `v1.0.0`.
  8. Lecciones aprendidas y preguntas.
- **Presentación**: diapositivas en `docs/presentacion/` (PDF exportado), siguiendo el guion.
- **Plan B**: video grabado de la demo completa y capturas de respuestas del asistente, por si
  el modelo es lento o falla. El modelo se descarga en el equipo de la demo el día anterior.
- **Ensayo general** con cronómetro, al menos un día antes, sobre la etiqueta `v1.0.0`.
- Reparto de quién presenta cada parte.

Fuera de alcance:
- Cambios funcionales. Si el ensayo encuentra errores, se abre una RFC o Issue de corrección sobre `release/1.0.0`.

## Elementos de configuración afectados
| Elemento | Ruta | Acción |
|---|---|---|
| Datos de demo | `database/seed/datos_demo.sql` | Nuevo |
| CSV de demo | `docs/plantillas/productos-demo.csv` | Nuevo |
| Guion | `docs/demo/guion.md` | Nuevo |
| Presentación | `docs/presentacion/` | Nuevo |

## Impacto
Los datos de demo también sirven para el reporte de pruebas manuales (RFC-018) y para verificar el dashboard (RFC-013).

## Riesgos
| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| El asistente tarda o falla en vivo | Alta | Alta | Modelo precargado, preguntas probadas y video de respaldo |
| Sin internet el día de la demo | Media | Alta | Imágenes y modelo descargados de antemano; todo funciona sin conexión |
| La contraseña de demo genera un hash incompatible | Media | Media | Generar el hash con el mismo `PasswordHasher` del backend (una prueba o un comando lo imprime) |

## Plan de implementación
1. Crear el Issue y la rama desde `develop`.
2. Escribir el script de datos cuando el esquema y la autenticación estén estables (después de RFC-010).
3. Escribir el guion y las diapositivas en paralelo.
4. Abrir el PR con `Closes #XX` y `RFC-019`.
5. Ensayar sobre `v1.0.0` y grabar el video de respaldo.

## Reversión
Revertir el PR. Los datos de demo no afectan a una instalación que no los cargue.

## Notas de implementación
### PR 1: datos de demo, CSV, guion y contenido de la presentación (2026-12-11)
| Punto del alcance | Resultado |
|---|---|
| Datos de demo | `database/seed/datos_demo.sql`: "Colmado La Esquina", propietaria `demo@sense.test`, 5 categorías, 30 productos (4 bajo su mínimo) y 603 ventas en 60 días que terminan hoy |
| CSV de demo | `docs/plantillas/productos-demo.csv` y `productos-demo-con-errores.csv` |
| Guion | `docs/demo/guion.md`: 8 partes en 12 minutos, quién presenta cada una, preparación, pestañas y plan B |
| Presentación | `docs/presentacion/diapositivas.md` (contenido), `presentacion.html` (fuente) y `SENSE-presentacion-final.pdf` (10 diapositivas, 16:9, exportado con Edge) |
| Documentación | `docs/instalacion.md` §4 y `database/README.md` |
| Evidencia | `docs/evidencias/demo.md`: prueba de los datos y plantilla del ensayo; capturas `pruebas/RFC-019_*` |

Decisiones tomadas durante la implementación:
- **Hash de la contraseña:** se generó con el formato v3 de `PasswordHasher` de ASP.NET Core
  (PBKDF2, HMAC-SHA512, 100 000 iteraciones) y se comprobó iniciando sesión con el backend.
- **Recargable:** el script borra primero el negocio de demostración (solo ese) y usa una semilla
  fija, así que se puede ejecutar antes de la demo para dejar los datos como al principio.
- **Fechas en la hora de Santo Domingo**, la misma que usa el dashboard; las ventas de hoy
  siempre quedan antes de la hora de carga.
- **Dos CSV** en vez de uno, para mostrar la importación rechazada y luego la correcta.

## Pruebas y criterios de aceptación
- [ ] Sobre una base recién creada, el script de datos se ejecuta sin errores y se puede iniciar sesión con el usuario documentado.
- [ ] El dashboard muestra ventas y al menos 3 alertas de bajo inventario.
- [ ] El guion se completa en el tiempo asignado durante el ensayo.
- [ ] El video de respaldo y el PDF de la presentación están en el repositorio o enlazados.

## Evidencia requerida
Nota del ensayo general (fecha, duración y problemas) en `docs/evidencias/demo.md`.

## Trazabilidad
| Elemento | Referencia |
|---|---|
| Issue | SENSE-59 (#59) |
| Pull Request | |
| Commit de merge | |
| Ejecución de CI | |
| Versión / etiqueta | |

## Aprobación
| Rol | Nombre | Decisión | Fecha |
|---|---|---|---|
| Solicitante | | | |
| Revisor | | | |
