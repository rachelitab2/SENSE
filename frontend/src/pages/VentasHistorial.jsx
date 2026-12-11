import { useCallback, useEffect, useId, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../api.js'
import { Modal } from '../components/Modal.jsx'
import { cantidadFormato, dinero, fechaHora } from '../formato.js'

const TAMANO = 20

// Las fechas del filtro son días del calendario local: se convierten al inicio y al final de ese día.
const inicioDelDia = (dia) => new Date(`${dia}T00:00:00`).toISOString()
const finDelDia = (dia) => new Date(`${dia}T23:59:59.999`).toISOString()

/** Historial de ventas con filtro de fechas, paginación y detalle (RFC-012). */
export function VentasHistorial() {
  const idDesde = useId()
  const idHasta = useId()
  const [desde, setDesde] = useState('')
  const [hasta, setHasta] = useState('')
  const [pagina, setPagina] = useState(1)
  const [datos, setDatos] = useState(null)
  const [error, setError] = useState(null)
  const [detalle, setDetalle] = useState(null) // { cargando } | { venta } | { error }

  useEffect(() => {
    let cancelado = false
    const parametros = new URLSearchParams({ pagina: String(pagina), tamano: String(TAMANO) })
    if (desde) parametros.set('desde', inicioDelDia(desde))
    if (hasta) parametros.set('hasta', finDelDia(hasta))

    api(`/api/ventas?${parametros}`)
      .then((respuesta) => {
        if (cancelado) return
        setDatos(respuesta)
        setError(null)
      })
      .catch((e) => !cancelado && setError(e.message))
    return () => {
      cancelado = true
    }
  }, [desde, hasta, pagina])

  const cambiarFiltro = (poner) => (evento) => {
    poner(evento.target.value)
    setPagina(1)
  }

  const limpiar = () => {
    setDesde('')
    setHasta('')
    setPagina(1)
  }

  async function verDetalle(id) {
    setDetalle({ cargando: true })
    try {
      setDetalle({ venta: await api(`/api/ventas/${id}`) })
    } catch (e) {
      setDetalle({ error: e.message })
    }
  }

  const cerrar = useCallback(() => setDetalle(null), [])
  const hayFiltros = desde !== '' || hasta !== ''
  const rangoInvalido = desde !== '' && hasta !== '' && desde > hasta

  return (
    <>
      <header className="pagina-cabecera pagina-cabecera-acciones">
        <div>
          <h1>Ventas</h1>
          <p>Historial de las ventas de tu negocio.</p>
        </div>
        <Link to="/ventas/nueva" className="boton boton-principal">
          Nueva venta
        </Link>
      </header>

      <div className="barra-herramientas">
        <div className="campo">
          <label htmlFor={idDesde}>Desde</label>
          <input id={idDesde} type="date" value={desde} max={hasta || undefined} onChange={cambiarFiltro(setDesde)} />
        </div>
        <div className="campo">
          <label htmlFor={idHasta}>Hasta</label>
          <input id={idHasta} type="date" value={hasta} min={desde || undefined} onChange={cambiarFiltro(setHasta)} />
        </div>
        {hayFiltros && (
          <button type="button" className="boton boton-suave boton-alineado" onClick={limpiar}>
            Quitar filtros
          </button>
        )}
      </div>

      {rangoInvalido && (
        <p className="alerta alerta-pagina" role="alert">
          La fecha «Desde» no puede ser posterior a «Hasta».
        </p>
      )}
      {error && !rangoInvalido && (
        <p className="alerta alerta-pagina" role="alert">
          {error}
        </p>
      )}

      {!datos ? (
        <div className="cargando" role="status">
          Cargando ventas…
        </div>
      ) : datos.items.length === 0 ? (
        <section className="pagina-vacia">
          <p>
            {hayFiltros
              ? 'No hay ventas en ese rango de fechas.'
              : 'Todavía no has registrado ventas. Empieza con «Nueva venta».'}
          </p>
        </section>
      ) : (
        <>
          <div className="tabla-contenedor">
            <table className="tabla">
              <thead>
                <tr>
                  <th scope="col">Fecha</th>
                  <th scope="col">Atendió</th>
                  <th scope="col" className="numero">
                    Productos
                  </th>
                  <th scope="col" className="numero">
                    Total
                  </th>
                  <th scope="col">
                    <span className="solo-lectores">Acciones</span>
                  </th>
                </tr>
              </thead>
              <tbody>
                {datos.items.map((venta) => (
                  <tr key={venta.id}>
                    <th scope="row">{fechaHora.format(new Date(venta.fecha))}</th>
                    <td>{venta.usuarioNombre}</td>
                    <td className="numero">{venta.lineas}</td>
                    <td className="numero">{dinero.format(venta.total)}</td>
                    <td>
                      <button
                        type="button"
                        className="boton boton-suave"
                        aria-label={`Ver detalle de la venta ${venta.id}`}
                        onClick={() => verDetalle(venta.id)}
                      >
                        Ver detalle
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <nav className="paginacion" aria-label="Paginación">
            <span>
              Página {datos.pagina} de {datos.totalPaginas} · {datos.totalVentas}{' '}
              {datos.totalVentas === 1 ? 'venta' : 'ventas'}
            </span>
            <span className="acciones-fila">
              <button
                type="button"
                className="boton boton-suave"
                disabled={pagina <= 1}
                onClick={() => setPagina((p) => p - 1)}
              >
                Anterior
              </button>
              <button
                type="button"
                className="boton boton-suave"
                disabled={pagina >= datos.totalPaginas}
                onClick={() => setPagina((p) => p + 1)}
              >
                Siguiente
              </button>
            </span>
          </nav>
        </>
      )}

      {detalle && (
        <Modal titulo="Detalle de la venta" onCerrar={cerrar}>
          {detalle.cargando && (
            <p className="cargando" role="status">
              Cargando detalle…
            </p>
          )}
          {detalle.error && (
            <p className="alerta" role="alert">
              {detalle.error}
            </p>
          )}
          {detalle.venta && (
            <>
              <p>
                {fechaHora.format(new Date(detalle.venta.fecha))} · Atendió: {detalle.venta.usuarioNombre}
              </p>
              <ul className="venta-resumen">
                {detalle.venta.lineas.map((linea) => (
                  <li key={linea.productoId}>
                    <span>
                      {cantidadFormato.format(linea.cantidad)} × {linea.productoNombre}
                      <small className="linea-precio">{dinero.format(linea.precioUnitario)} c/u</small>
                    </span>
                    <span>{dinero.format(linea.subtotal)}</span>
                  </li>
                ))}
              </ul>
              <p className="venta-total">
                Total: <strong>{dinero.format(detalle.venta.total)}</strong>
              </p>
            </>
          )}
          <div className="modal-acciones">
            <button type="button" className="boton boton-suave" onClick={cerrar}>
              Cerrar
            </button>
          </div>
        </Modal>
      )}
    </>
  )
}
