import { useCallback, useEffect, useId, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../api.js'
import { cantidadFormato, dinero, subtotalLinea } from '../formato.js'

const MAXIMO_RESULTADOS = 8

const cantidadValida = (texto) => texto !== '' && Number.isFinite(Number(texto)) && Number(texto) >= 0.001

/** Registro de una venta: buscar productos, armar las líneas y confirmar (RFC-012). */
export function NuevaVenta() {
  const idBuscar = useId()
  const [buscar, setBuscar] = useState('')
  const [resultados, setResultados] = useState([])
  const [cargando, setCargando] = useState(true)
  const [version, setVersion] = useState(0)
  const [lineas, setLineas] = useState([]) // [{ producto, cantidad: '1' }]
  const [error, setError] = useState(null)
  const [enviando, setEnviando] = useState(false)
  const [registrada, setRegistrada] = useState(null)

  // Con texto de búsqueda se espera un momento para no consultar en cada tecla.
  useEffect(() => {
    let cancelado = false
    const temporizador = setTimeout(
      () => {
        const consulta = buscar.trim() ? `?buscar=${encodeURIComponent(buscar.trim())}` : ''
        api(`/api/productos${consulta}`)
          .then((datos) => !cancelado && setResultados(datos))
          .catch((e) => !cancelado && setError(e.message))
          .finally(() => !cancelado && setCargando(false))
      },
      buscar ? 250 : 0,
    )
    return () => {
      cancelado = true
      clearTimeout(temporizador)
    }
  }, [buscar, version])

  const agregar = useCallback((producto) => {
    setError(null)
    setLineas((actuales) => {
      const existente = actuales.find((l) => l.producto.id === producto.id)
      if (!existente) return [...actuales, { producto, cantidad: '1' }]
      return actuales.map((l) =>
        l.producto.id === producto.id ? { ...l, cantidad: String(Number(l.cantidad || 0) + 1) } : l,
      )
    })
  }, [])

  const cambiarCantidad = (id, cantidad) =>
    setLineas((actuales) => actuales.map((l) => (l.producto.id === id ? { ...l, cantidad } : l)))

  const quitar = (id) => setLineas((actuales) => actuales.filter((l) => l.producto.id !== id))

  const sinStock = (linea) => cantidadValida(linea.cantidad) && Number(linea.cantidad) > linea.producto.cantidad
  const lineaInvalida = (linea) => !cantidadValida(linea.cantidad)
  const total = lineas.reduce(
    (suma, l) => (lineaInvalida(l) ? suma : suma + Math.round(subtotalLinea(l.cantidad, l.producto.precioVenta) * 100)),
    0,
  ) / 100
  const puedeConfirmar = lineas.length > 0 && !lineas.some((l) => lineaInvalida(l) || sinStock(l)) && !enviando

  async function confirmar() {
    setError(null)
    setEnviando(true)
    try {
      const venta = await api('/api/ventas', {
        metodo: 'POST',
        cuerpo: { lineas: lineas.map((l) => ({ productoId: l.producto.id, cantidad: Number(l.cantidad) })) },
      })
      setRegistrada(venta)
      setLineas([])
      setVersion((v) => v + 1)
    } catch (e) {
      setError(e.message)
      // Las existencias pueden haber cambiado: se recargan para mostrar las vigentes.
      setVersion((v) => v + 1)
    } finally {
      setEnviando(false)
    }
  }

  function otraVenta() {
    setRegistrada(null)
    setError(null)
    setBuscar('')
  }

  if (registrada) {
    return (
      <>
        <header className="pagina-cabecera">
          <h1>Venta registrada</h1>
          <p>El inventario ya se descontó.</p>
        </header>
        <section className="venta-exito" role="status">
          <p className="venta-total">
            Total: <strong>{dinero.format(registrada.total)}</strong>
          </p>
          <ul className="venta-resumen">
            {registrada.lineas.map((linea) => (
              <li key={linea.productoId}>
                <span>
                  {cantidadFormato.format(linea.cantidad)} × {linea.productoNombre}
                </span>
                <span>{dinero.format(linea.subtotal)}</span>
              </li>
            ))}
          </ul>
          <div className="acciones-fila">
            <button type="button" className="boton boton-principal" onClick={otraVenta}>
              Registrar otra venta
            </button>
            <Link to="/ventas" className="boton boton-suave">
              Ver historial
            </Link>
          </div>
        </section>
      </>
    )
  }

  return (
    <>
      <header className="pagina-cabecera pagina-cabecera-acciones">
        <div>
          <h1>Nueva venta</h1>
          <p>Busca los productos, ajusta las cantidades y confirma.</p>
        </div>
        <Link to="/ventas" className="boton boton-suave">
          Ver historial
        </Link>
      </header>

      {error && (
        <p className="alerta alerta-pagina" role="alert">
          {error}
        </p>
      )}

      <div className="venta-disposicion">
        <section className="venta-panel" aria-label="Productos">
          <div className="campo">
            <label htmlFor={idBuscar}>Buscar producto</label>
            <input
              id={idBuscar}
              type="search"
              placeholder="Nombre o código"
              value={buscar}
              onChange={(e) => setBuscar(e.target.value)}
            />
          </div>
          {cargando ? (
            <p className="cargando" role="status">
              Cargando productos…
            </p>
          ) : resultados.length === 0 ? (
            <p className="venta-vacio">
              {buscar.trim() ? 'No hay productos que coincidan.' : 'Todavía no tienes productos registrados.'}
            </p>
          ) : (
            <ul className="resultados">
              {resultados.slice(0, MAXIMO_RESULTADOS).map((producto) => (
                <li key={producto.id}>
                  <span className="resultado-datos">
                    <strong>{producto.nombre}</strong>
                    <small>
                      {producto.codigo ? `${producto.codigo} · ` : ''}
                      {dinero.format(producto.precioVenta)} · {cantidadFormato.format(producto.cantidad)} en existencia
                    </small>
                  </span>
                  <button
                    type="button"
                    className="boton boton-suave"
                    aria-label={`Agregar ${producto.nombre}`}
                    disabled={producto.cantidad <= 0}
                    onClick={() => agregar(producto)}
                  >
                    {producto.cantidad <= 0 ? 'Agotado' : 'Agregar'}
                  </button>
                </li>
              ))}
            </ul>
          )}
        </section>

        <section className="venta-panel" aria-label="Venta actual">
          <h2>Venta actual</h2>
          {lineas.length === 0 ? (
            <p className="venta-vacio">Agrega productos para empezar la venta.</p>
          ) : (
            <table className="tabla tabla-compacta">
              <thead>
                <tr>
                  <th scope="col">Producto</th>
                  <th scope="col">Cantidad</th>
                  <th scope="col" className="numero">
                    Subtotal
                  </th>
                  <th scope="col">
                    <span className="solo-lectores">Quitar</span>
                  </th>
                </tr>
              </thead>
              <tbody>
                {lineas.map((linea) => (
                  <tr key={linea.producto.id}>
                    <th scope="row">
                      {linea.producto.nombre}
                      <small className="linea-precio">{dinero.format(linea.producto.precioVenta)} c/u</small>
                    </th>
                    <td>
                      <input
                        className="entrada-cantidad"
                        type="number"
                        inputMode="decimal"
                        step="any"
                        min="0"
                        aria-label={`Cantidad de ${linea.producto.nombre}`}
                        aria-invalid={lineaInvalida(linea) || sinStock(linea) ? true : undefined}
                        value={linea.cantidad}
                        onChange={(e) => cambiarCantidad(linea.producto.id, e.target.value)}
                      />
                      {sinStock(linea) && (
                        <small className="campo-error">
                          Solo hay {cantidadFormato.format(linea.producto.cantidad)} en existencia.
                        </small>
                      )}
                      {lineaInvalida(linea) && <small className="campo-error">Escribe una cantidad válida.</small>}
                    </td>
                    <td className="numero">
                      {lineaInvalida(linea) ? '—' : dinero.format(subtotalLinea(linea.cantidad, linea.producto.precioVenta))}
                    </td>
                    <td>
                      <button
                        type="button"
                        className="boton boton-peligro"
                        aria-label={`Quitar ${linea.producto.nombre}`}
                        onClick={() => quitar(linea.producto.id)}
                      >
                        Quitar
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}

          <div className="venta-pie">
            <p className="venta-total">
              Total: <strong>{dinero.format(total)}</strong>
            </p>
            <button type="button" className="boton boton-principal" disabled={!puedeConfirmar} onClick={confirmar}>
              {enviando ? 'Registrando…' : 'Confirmar venta'}
            </button>
          </div>
        </section>
      </div>
    </>
  )
}
