# RFC-014: Importación de datos desde CSV y Excel

| Campo | Valor |
|---|---|
| **ID** | RFC-014 |
| **Estado** | Propuesta |
| **Tipo** | Funcional |
| **Prioridad** | Media |
| **Tamaño estimado** | M |
| **Requisito que cubre** | Entrega 2: #1 Versión final funcional (MVP 3.5) |
| **Solicitante** | Equipo SENSE |
| **Responsable** | Elian |
| **Revisor** | Tomas |
| **Fecha** | 2026-12-05 |
| **Fecha objetivo** | 2026-12-10 |
| **Issue de implementación** | _Por crear_ |
| **Rama** | `feature/SENSE-XX-importacion` → `develop` |
| **Depende de** | RFC-011 |
| **Línea base afectada** | BL-002 (v1.0.0) |

## Motivo
El MVP (§3.5) exige importar archivos CSV y Excel, validarlos antes de guardar y mostrar
los errores. Es uno de sus criterios de aceptación: "se pueda incorporar información
mediante los mecanismos previstos".

## Alcance
Incluido:
- Backend:
  - `POST /api/importaciones/productos` (multipart, `.csv` o `.xlsx`, máximo 5 MB).
  - Columnas: `codigo, nombre, categoria, precio_venta, costo, cantidad, stock_minimo`.
    Las categorías inexistentes se crean.
  - Modo `?validar=true`: devuelve el resumen y los errores por fila sin guardar nada.
  - Sin ese modo: si hay algún error, no se guarda nada (400 con la lista de errores). Si no hay
    errores, se insertan o actualizan (por `codigo`) en una sola transacción.
  - Validaciones: columnas requeridas, tipos numéricos, valores ≥ 0, códigos duplicados dentro del archivo.
  - Librerías: `CsvHelper` (CSV) y `ClosedXML` (Excel). Ambas tienen licencia MIT.
  - Reutiliza el servicio de productos de RFC-011.
- Frontend: página Importar con selector de archivo, botón Validar, tabla de errores
  (fila, columna, mensaje), botón Importar y enlace para descargar la plantilla.
- Plantillas de ejemplo: `docs/plantillas/productos.csv` y `docs/plantillas/productos.xlsx`.
- Pruebas: archivo válido, archivo con errores (no guarda nada), columnas faltantes, Excel válido y archivo demasiado grande.

Fuera de alcance:
- Importar ventas históricas (se puede proponer en otra RFC si sobra tiempo).
- Mapear columnas con nombres distintos.

## Elementos de configuración afectados
| Elemento | Ruta | Acción |
|---|---|---|
| Controlador | `backend/Sense.Api/Controllers/ImportacionesController.cs` | Nuevo |
| Servicio de importación | `backend/Sense.Api/Importacion/` | Nuevo |
| Dependencias | `backend/Sense.Api/Sense.Api.csproj` | Modificado (CsvHelper, ClosedXML) |
| Página | `frontend/src/pages/Importar.jsx` | Nuevo |
| Plantillas | `docs/plantillas/` | Nuevo |
| Pruebas | `backend/Sense.Api.Tests/ImportacionTests.cs` y archivos de prueba | Nuevo |

## Impacto
Permite cargar rápido los datos de la demostración (RFC-019).

## Riesgos
| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| Archivo con formato de número regional (coma decimal) | Alta | Media | Usar `CultureInfo.InvariantCulture` y documentarlo en la plantilla |
| Archivo grande que bloquea el servidor | Baja | Media | Límite de 5 MB |
| Excel con fórmulas | Baja | Baja | Leer el valor calculado de la celda |

## Plan de implementación
1. Crear el Issue y la rama desde `develop` (después de RFC-011).
2. Implementar el servicio de validación con pruebas.
3. Implementar el endpoint y la página.
4. Abrir el PR con `Closes #XX` y `RFC-014`.

## Reversión
Revertir el PR.

## Pruebas y criterios de aceptación
- [ ] Importar la plantilla CSV crea los productos con su inventario.
- [ ] Importar la plantilla Excel produce el mismo resultado.
- [ ] Un archivo con errores muestra cada error con su fila y no guarda nada.
- [ ] Reimportar el mismo archivo actualiza los productos en vez de duplicarlos.
- [ ] Pruebas automatizadas en verde en el CI.

## Evidencia requerida
Capturas de la validación con errores y de la importación correcta, en `docs/evidencias/pruebas/`.

## Trazabilidad
| Elemento | Referencia |
|---|---|
| Issue | |
| Pull Request | |
| Commit de merge | |
| Ejecución de CI | |
| Versión / etiqueta | |

## Aprobación
| Rol | Nombre | Decisión | Fecha |
|---|---|---|---|
| Solicitante | | | |
| Revisor | | | |
