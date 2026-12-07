# RFC-013: Dashboard, reportes y alertas de inventario

| Campo | Valor |
|---|---|
| **ID** | RFC-013 |
| **Estado** | Propuesta |
| **Tipo** | Funcional |
| **Prioridad** | Media |
| **Tamaño estimado** | M |
| **Requisito que cubre** | Entrega 2: #1 Versión final funcional (MVP 3.2 y 3.7) |
| **Solicitante** | Equipo SENSE |
| **Responsable** | Rachel |
| **Revisor** | Elian |
| **Fecha** | 2026-12-05 |
| **Fecha objetivo** | 2026-12-10 |
| **Issue de implementación** | _Por crear_ |
| **Rama** | `feature/SENSE-XX-dashboard` → `develop` |
| **Depende de** | RFC-011, RFC-012 |
| **Línea base afectada** | BL-002 (v1.0.0) |

## Motivo
El MVP (§3.2 y §3.7) exige un dashboard con indicadores, resumen de ventas, información
de inventario y alertas de productos con existencias bajas. Uno de los criterios de
aceptación del MVP es que "el dashboard muestre información registrada".

## Alcance
Incluido:
- Backend:
  - `GET /api/dashboard/resumen`: ventas de hoy y del mes (monto y cantidad), número de
    productos activos, valor del inventario (cantidad × costo) y cantidad de productos bajo mínimo.
  - `GET /api/reportes/ventas-por-dia?desde=&hasta=`: serie diaria de ventas.
  - `GET /api/reportes/productos-mas-vendidos?desde=&hasta=&limite=5`.
  - `GET /api/alertas/bajo-inventario`: productos con `cantidad <= stock_minimo`.
- Frontend:
  - Página Dashboard (inicio tras el login): tarjetas de indicadores, gráfico de ventas de
    los últimos 30 días, top de productos y lista de alertas con enlace al producto.
  - Indicador del número de alertas en el menú.
- Pruebas: cálculos del resumen con datos conocidos y la regla de bajo inventario.

Fuera de alcance:
- Exportar reportes a PDF o Excel.
- Notificaciones por correo.
- Predicción de demanda (fuera del MVP).

## Elementos de configuración afectados
| Elemento | Ruta | Acción |
|---|---|---|
| Controladores | `backend/Sense.Api/Controllers/DashboardController.cs`, `ReportesController.cs` | Nuevo |
| Páginas | `frontend/src/pages/Dashboard.jsx` | Nuevo |
| Dependencias del frontend | `frontend/package.json` | Modificado (librería de gráficos, si se usa) |
| Pruebas | `backend/Sense.Api.Tests/DashboardTests.cs` | Nuevo |

## Impacto
El asistente (RFC-015) puede reutilizar el servicio de resumen como contexto para el modelo.

## Riesgos
| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| Consultas lentas con muchos datos | Baja | Baja | Índices `ix_ventas_fecha` e `ix_detalle_producto` ya existen |
| Una dependencia de gráficos pesada | Media | Baja | Usar una librería ligera o barras con CSS |

## Plan de implementación
1. Crear el Issue y la rama desde `develop` (después de RFC-012).
2. Implementar los endpoints con pruebas.
3. Implementar el Dashboard.
4. Abrir el PR con `Closes #XX` y `RFC-013`.

## Reversión
Revertir el PR.

## Pruebas y criterios de aceptación
- [ ] Tras registrar ventas, el dashboard refleja los nuevos totales.
- [ ] Un producto bajo su mínimo aparece en las alertas; al reponerlo, desaparece.
- [ ] Los indicadores coinciden con un cálculo manual sobre los datos de demo (RFC-019).
- [ ] Pruebas automatizadas en verde en el CI.

## Evidencia requerida
Captura del dashboard con datos y de las alertas, en `docs/evidencias/pruebas/`.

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
