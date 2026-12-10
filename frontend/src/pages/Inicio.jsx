
import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../api.js'
import { useAuth } from '../auth/authContext.js'

const dinero = new Intl.NumberFormat('es-DO', {
  style: 'currency',
  currency: 'DOP',
  maximumFractionDigits: 2,
})

const numero = new Intl.NumberFormat('es-DO', {
  maximumFractionDigits: 2,
})

function fechaLocal(fecha) {
  const anio = fecha.getFullYear()
  const mes = String(fecha.getMonth() + 1).padStart(2, '0')
  const dia = String(fecha.getDate()).padStart(2, '0')
  return `${anio}-${mes}-${dia}`
}

function obtenerRangoFechas() {
  const hasta = new Date()
  const desde = new Date(hasta)
  desde.setDate(desde.getDate() - 29)

  return {
    desde: fechaLocal(desde),
    hasta: fechaLocal(hasta),
  }
}

function TarjetaIndicador({ titulo, valor, detalle }) {
  return (
    <article className="dashboard-indicador">
      <span className="dashboard-indicador-titulo">{titulo}</span>
      <strong className="dashboard-indicador-valor">{valor}</strong>
      <small className="dashboard-indicador-detalle">{detalle}</small>
    </article>
  )
}

function GraficoVentas({ datos }) {
  const ancho = 600
  const alto = 180
  const valores = datos.map((dia) => Number(dia.montoTotal))
  const maximo = Math.max(...valores, 1)

  const puntos = valores.map((valor, indice) => {
    const x = datos.length <= 1
      ? ancho / 2
      : (indice / (datos.length - 1)) * ancho
    const y = alto - 15 - (valor / maximo) * (alto - 30)
    return `${x},${y}`
  })

  const etiquetas = datos.filter((_, indice) =>
    indice % 7 === 0 || indice === datos.length - 1,
  )

  if (datos.length === 0) {
    return <p className="dashboard-vacio">No hay datos para mostrar.</p>
  }

  return (
    <div className="dashboard-grafico">
      <svg
        viewBox={`0 0 ${ancho} ${alto}`}
        role="img"
        aria-label="Gráfico de ventas por día de los últimos 30 días"
      >
        {[0.25, 0.5, 0.75, 1].map((nivel) => (
          <line
            key={nivel}
            x1="0"
            x2={ancho}
            y1={alto - 15 - nivel * (alto - 30)}
            y2={alto - 15 - nivel * (alto - 30)}
            className="dashboard-linea-guia"
          />
        ))}

        <polyline
          points={puntos.join(' ')}
          className="dashboard-linea"
        />
      </svg>

      <div className="dashboard-eje-fechas">
        {etiquetas.map((dia) => (
          <span key={dia.fecha}>
            {new Intl.DateTimeFormat('es-DO', {
              day: '2-digit',
              month: 'short',
              timeZone: 'UTC',
            }).format(new Date(`${dia.fecha}T12:00:00Z`))}
          </span>
        ))}
      </div>
    </div>
  )
}

/** Dashboard de indicadores, reportes y alertas (RFC-013). */
export function Inicio() {
  const { usuario } = useAuth()
  const [resumen, setResumen] = useState(null)
  const [ventas, setVentas] = useState([])
  const [productos, setProductos] = useState([])
  const [alertas, setAlertas] = useState([])
  const [cargando, setCargando] = useState(true)
  const [error, setError] = useState(null)

  useEffect(() => {
    let cancelado = false
    const { desde, hasta } = obtenerRangoFechas()

    async function cargarDashboard() {
      try {
        const [datosResumen, datosVentas, datosProductos, datosAlertas] =
          await Promise.all([
            api('/api/dashboard/resumen'),
            api(`/api/reportes/ventas-por-dia?desde=${desde}&hasta=${hasta}`),
            api(`/api/reportes/productos-mas-vendidos?desde=${desde}&hasta=${hasta}&limite=5`),
            api('/api/alertas/bajo-inventario'),
          ])

        if (cancelado) return

        setResumen(datosResumen)
        setVentas(datosVentas)
        setProductos(datosProductos)
        setAlertas(datosAlertas)
        setError(null)
      } catch (e) {
        if (!cancelado) setError(e.message)
      } finally {
        if (!cancelado) setCargando(false)
      }
    }

    cargarDashboard()

    return () => {
      cancelado = true
    }
  }, [])

  const nombre = usuario.nombre.split(' ')[0]

  return (
    <>
      <header className="pagina-cabecera">
        <h1>Hola, {nombre}</h1>
        <p>Este es el resumen de {usuario.negocio.nombre}.</p>
      </header>

      {error && (
        <p className="alerta alerta-pagina" role="alert">
          {error}
        </p>
      )}

      {cargando ? (
        <div className="cargando" role="status">
          Cargando dashboard…
        </div>
      ) : resumen ? (
        <div className="dashboard">
          <section className="dashboard-indicadores" aria-label="Indicadores del negocio">
            <TarjetaIndicador
              titulo="Ventas de hoy"
              valor={dinero.format(resumen.ventasHoyMonto)}
              detalle={`${numero.format(resumen.ventasHoyCantidad)} ventas`}
            />
            <TarjetaIndicador
              titulo="Ventas del mes"
              valor={dinero.format(resumen.ventasMesMonto)}
              detalle={`${numero.format(resumen.ventasMesCantidad)} ventas`}
            />
            <TarjetaIndicador
              titulo="Productos activos"
              valor={numero.format(resumen.productosActivos)}
              detalle="En tu catálogo"
            />
            <TarjetaIndicador
              titulo="Valor del inventario"
              valor={dinero.format(resumen.valorInventario)}
              detalle="Según costo y existencia"
            />
            <TarjetaIndicador
              titulo="Bajo inventario"
              valor={numero.format(resumen.productosBajoMinimo)}
              detalle="Productos que requieren atención"
            />
          </section>

          <section className="dashboard-panel" aria-labelledby="titulo-ventas">
            <div className="dashboard-panel-cabecera">
              <div>
                <h2 id="titulo-ventas">Ventas por día</h2>
                <p>Actividad de los últimos 30 días</p>
              </div>
            </div>
            <GraficoVentas datos={ventas} />
          </section>

          <div className="dashboard-columnas">
            <section className="dashboard-panel" aria-labelledby="titulo-productos">
              <div className="dashboard-panel-cabecera">
                <div>
                  <h2 id="titulo-productos">Productos más vendidos</h2>
                  <p>Los cinco con mayor cantidad vendida</p>
                </div>
              </div>

              {productos.length === 0 ? (
                <p className="dashboard-vacio">Todavía no hay ventas registradas.</p>
              ) : (
                <ol className="dashboard-lista">
                  {productos.map((producto, indice) => (
                    <li key={producto.productoId}>
                      <span className="dashboard-posicion">{indice + 1}</span>
                      <span className="dashboard-producto-nombre">{producto.nombre}</span>
                      <strong>{numero.format(producto.cantidadVendida)}</strong>
                    </li>
                  ))}
                </ol>
              )}
            </section>

            <section className="dashboard-panel" aria-labelledby="titulo-alertas">
              <div className="dashboard-panel-cabecera">
                <div>
                  <h2 id="titulo-alertas">Alertas de inventario</h2>
                  <p>{alertas.length} productos requieren atención</p>
                </div>
                <Link to="/productos">Ver productos</Link>
              </div>

              {alertas.length === 0 ? (
                <p className="dashboard-vacio">No tienes alertas de inventario.</p>
              ) : (
                <ul className="dashboard-lista dashboard-alertas">
                  {alertas.map((producto) => (
                    <li key={producto.id}>
                      <span className="dashboard-producto-nombre">
                        {producto.nombre}
                      </span>
                      <span className="insignia insignia-alerta">
                        {numero.format(producto.cantidad)} / {numero.format(producto.stockMinimo)}
                      </span>
                    </li>
                  ))}
                </ul>
              )}
            </section>
          </div>
        </div>
      ) : null}
    </>
  )
}
