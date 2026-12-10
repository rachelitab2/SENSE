# RFC-014: Importación de datos desde CSV y Excel

| Campo | Valor |
|---|---|
| **ID** | RFC-014 |
| **Estado** | Implementada e integrada |
| **Tipo** | Funcional |
| **Prioridad** | Media |
| **Tamaño estimado** | M |
| **Requisito que cubre** | Entrega 2: #1 Versión final funcional (MVP 3.5) |
| **Solicitante** | Equipo SENSE |
| **Responsable** | Elian |
| **Revisor** | Tomas |
| **Fecha** | 2026-12-05 |
| **Fecha objetivo** | 2026-12-10 |
| **Issue de implementación** | SENSE-45 (#45) |
| **Rama** | `feature/SENSE-45-importacion` → `develop` |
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

## Notas de implementación
### Backend
| Punto del alcance | Resultado |
|---|---|
| `POST /api/importaciones/productos` | Recibe el archivo en el campo `archivo` (multipart). Acepta `.csv` y `.xlsx` de hasta 5 MB (413 si lo supera) y hasta 5 000 productos. Cualquier otro formato, un archivo vacío o dañado responde 400 |
| Columnas | `codigo`, `nombre` y `precio_venta` son obligatorias; `categoria`, `costo`, `cantidad` y `stock_minimo` son opcionales. Se ignoran mayúsculas, el BOM de Excel y las columnas desconocidas |
| Validaciones | Columnas requeridas, números con punto decimal (la coma se rechaza con un mensaje que lo explica), valores ≥ 0, máximo de decimales (2 en precios, 3 en cantidades), rangos y largos del esquema, y códigos repetidos dentro del archivo. Se reúnen **todos** los errores, cada uno con fila, columna y mensaje |
| Modo `?validar=true` | Responde 200 con `guardado: false`, el resumen (`nuevos`, `actualizados`, `categoriasNuevas`) y los errores. No escribe nada |
| Importar | Con errores: 400 con la lista en `errores` y sin guardar nada. Sin errores: crea o actualiza (por `codigo`) en una sola transacción |
| Categorías | Las inexistentes se crean. Se comparan sin distinguir mayúsculas (`granos` usa la categoría `Granos`) |
| Reutilización | La importación vive en `ProductoRepository.ImportarLoteAsync`, junto al resto de operaciones de productos, y usa la misma conexión, el mismo esquema y la traducción de errores de RFC-011 |
| Plantilla | `GET /api/importaciones/productos/plantilla?formato=csv` o `xlsx`. Es pública (no lleva datos del negocio) para poder descargarla con un enlace. Se genera con el mismo listado de columnas que valida el importador, así no se desfasan. Copias en `docs/plantillas/` |
| Librerías | `CsvHelper` 33.1.0 (CSV) y `ClosedXML` (Excel) |
| Pruebas | 28 pruebas nuevas en `Sense.Api.Tests/ImportacionTests.cs` sobre PostgreSQL real |

Decisiones tomadas durante la implementación:
- **El código es obligatorio.** Es la clave para reimportar sin duplicar; una fila sin código no se podría emparejar con un producto existente.
- **Una celda vacía no borra datos.** Al actualizar un producto, una celda vacía conserva el valor actual (por ejemplo, un archivo solo con `codigo,nombre,precio_venta` no pone el inventario en cero). Al crear, toma el valor por defecto (0 o sin categoría).
- **Un producto dado de baja se reactiva** si su código reaparece en el archivo. El código sigue ocupado en la base (restricción única), así que la alternativa era un error.
- **El CSV acepta `,`, `;` y tabulador** como separador (Excel en español guarda con `;`), y UTF-8 con o sin BOM.
- **Cualquier fallo al leer el archivo es un 400**, no un 500: el contenido lo controla quien lo sube.
- **CsvHelper 33.1.0 y no la 34.x.** La 34 reescribió su API; se fijó la 33 por estabilidad.
- **Licencias.** ClosedXML es MIT; CsvHelper tiene licencia doble MS-PL / Apache-2.0 (no MIT, como decía el borrador de este RFC). Ambas permiten su uso en el proyecto.
- **Nginx** acepta cuerpos de hasta 6 MB en `/api/` (por defecto solo 1 MB), para que el límite de 5 MB lo aplique el backend y responda con un mensaje claro.

Límite conocido: un `.xlsx` es un zip que se descomprime en memoria. El límite de 5 MB acota el archivo subido, no su tamaño descomprimido; para el alcance de este proyecto se acepta.

### Frontend
| Punto del alcance | Resultado |
|---|---|
| Página Importar (`/importar`) | Enlaces a las plantillas CSV y Excel, selector de archivo, botón **Validar**, botón **Importar** y la tabla de errores (fila, columna, mensaje) |
| Flujo | Importar solo se habilita después de validar sin errores el archivo elegido; cambiar de archivo obliga a validar otra vez. El resultado muestra cuántos productos se crean y cuántos se actualizan |
| Errores | Se listan hasta 200 y se avisa si hay más. Los errores de formato del archivo (extensión, tamaño, archivo dañado) se muestran como mensaje |
| Cliente de la API | `api()` ahora envía `FormData` (subida de archivos) y `ApiError` conserva el cuerpo completo de la respuesta (`detalle`) |
| Pruebas | 9 pruebas de Vitest en `Importar.test.jsx` |

Verificación manual con `docker compose up -d --build database backend frontend`: un archivo con
tres errores (nombre vacío, coma decimal y código repetido) muestra cada uno con su fila y no
guarda nada; la plantilla Excel crea 3 productos y 2 categorías; reimportar un archivo con un
código existente y uno nuevo actualiza el existente (conserva su categoría y su mínimo) y crea el nuevo.

## Pruebas y criterios de aceptación
- [x] Importar la plantilla CSV crea los productos con su inventario.
- [x] Importar la plantilla Excel produce el mismo resultado.
- [x] Un archivo con errores muestra cada error con su fila y no guarda nada.
- [x] Reimportar el mismo archivo actualiza los productos en vez de duplicarlos.
- [x] Pruebas automatizadas en verde en el CI.

## Evidencia requerida
Capturas de la validación con errores y de la importación correcta, en `docs/evidencias/pruebas/`.

## Trazabilidad
| Elemento | Referencia |
|---|---|
| Issue | SENSE-45 (#45) |
| Pull Request | #46 |
| Commit de merge | `80c399a5338570955b04b629f73a20012b117524` |
| Ejecución de CI | Comprobaciones aprobadas en el PR #46; [run en `develop`](https://github.com/rachelitab2/SENSE/actions/runs/48461211488) en verde |
| Versión / etiqueta | `v0.3.0` (planificada en RFC-017) |

## Aprobación
| Rol | Nombre | Decisión | Fecha |
|---|---|---|---|
| Solicitante | | | |
| Revisor | Tomás | Aprobó el [PR #46](https://github.com/rachelitab2/SENSE/pull/46#pullrequestreview-6273037317) | 2026-12-10 |
