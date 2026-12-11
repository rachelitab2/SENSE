import { useCallback, useEffect, useId, useState } from 'react'
import { api } from '../api.js'
import { GestionCategorias } from '../components/GestionCategorias.jsx'
import { Modal } from '../components/Modal.jsx'
import { ProductoFormulario } from '../components/ProductoFormulario.jsx'

const dinero = new Intl.NumberFormat('es-DO', { style: 'currency', currency: 'DOP' })
const cantidadFormato = new Intl.NumberFormat('es-DO', { maximumFractionDigits: 3 })

/** Productos, categorías e inventario del negocio (RFC-011). */
export function Productos() {
  const idCategoria = useId()
  const [productos, setProductos] = useState([])
  const [categorias, setCategorias] = useState([])
  const [buscar, setBuscar] = useState('')
  const [categoriaId, setCategoriaId] = useState('')
  const [cargando, setCargando] = useState(true)
  const [error, setError] = useState(null)
  const [version, setVersion] = useState(0)
  // Qué ventana está abierta: null | { tipo: 'producto', producto } | { tipo: 'categorias' } | { tipo: 'eliminar', producto }
  const [ventana, setVentana] = useState(null)
  const [errorEliminar, setErrorEliminar] = useState(null)

  const recargar = useCallback(() => setVersion((v) => v + 1), [])

  const cargarCategorias = useCallback(async () => {
    setCategorias(await api('/api/categorias'))
  }, [])

  useEffect(() => {
    let cancelado = false
    api('/api/categorias')
      .then((datos) => !cancelado && setCategorias(datos))
      .catch((e) => !cancelado && setError(e.message))
    return () => {
      cancelado = true
    }
  }, [])

  // Con texto de búsqueda se espera un momento para no consultar en cada tecla.
  useEffect(() => {
    let cancelado = false
    const temporizador = setTimeout(
      () => {
        const parametros = new URLSearchParams()
        if (buscar.trim()) parametros.set('buscar', buscar.trim())
        if (categoriaId) parametros.set('categoriaId', categoriaId)
        const consulta = parametros.toString()

        api(`/api/productos${consulta ? `?${consulta}` : ''}`)
          .then((datos) => {
            if (cancelado) return
            setProductos(datos)
            setError(null)
          })
          .catch((e) => !cancelado && setError(e.message))
          .finally(() => !cancelado && setCargando(false))
      },
      buscar ? 250 : 0,
    )
    return () => {
      cancelado = true
      clearTimeout(temporizador)
    }
  }, [buscar, categoriaId, version])

  const cerrar = useCallback(() => {
    setVentana(null)
    setErrorEliminar(null)
  }, [])

  async function guardado() {
    cerrar()
    recargar()
  }

  async function confirmarEliminar() {
    try {
      await api(`/api/productos/${ventana.producto.id}`, { metodo: 'DELETE' })
      cerrar()
      recargar()
    } catch (e) {
      setErrorEliminar(e.message)
    }
  }

  const hayFiltros = buscar.trim() !== '' || categoriaId !== ''

  return (
    <>
      <header className="pagina-cabecera pagina-cabecera-acciones">
        <div>
          <h1>Productos</h1>
          <p>Productos, categorías e inventario de tu negocio.</p>
        </div>
        <div className="acciones-fila">
          <button type="button" className="boton boton-suave" onClick={() => setVentana({ tipo: 'categorias' })}>
            Categorías
          </button>
          <button
            type="button"
            className="boton boton-principal"
            onClick={() => setVentana({ tipo: 'producto', producto: null })}
          >
            Nuevo producto
          </button>
        </div>
      </header>

      <div className="barra-herramientas">
        <div className="campo">
          <label htmlFor={`${idCategoria}-buscar`}>Buscar</label>
          <input
            id={`${idCategoria}-buscar`}
            type="search"
            placeholder="Nombre o código"
            value={buscar}
            onChange={(e) => setBuscar(e.target.value)}
          />
        </div>
        <div className="campo">
          <label htmlFor={idCategoria}>Categoría</label>
          <select id={idCategoria} value={categoriaId} onChange={(e) => setCategoriaId(e.target.value)}>
            <option value="">Todas</option>
            {categorias.map((categoria) => (
              <option key={categoria.id} value={categoria.id}>
                {categoria.nombre}
              </option>
            ))}
          </select>
        </div>
      </div>

      {error && (
        <p className="alerta alerta-pagina" role="alert">
          {error}
        </p>
      )}

      {cargando ? (
        <div className="cargando" role="status">
          Cargando productos…
        </div>
      ) : productos.length === 0 ? (
        <section className="pagina-vacia">
          <p>
            {hayFiltros
              ? 'No hay productos que coincidan con la búsqueda.'
              : 'Todavía no tienes productos. Agrega el primero con «Nuevo producto».'}
          </p>
        </section>
      ) : (
        <div className="tabla-contenedor">
          <table className="tabla">
            <thead>
              <tr>
                <th scope="col">Código</th>
                <th scope="col">Producto</th>
                <th scope="col">Categoría</th>
                <th scope="col" className="numero">
                  Precio
                </th>
                <th scope="col" className="numero">
                  Existencia
                </th>
                <th scope="col" className="numero">
                  Mínimo
                </th>
                <th scope="col">Estado</th>
                <th scope="col">
                  <span className="solo-lectores">Acciones</span>
                </th>
              </tr>
            </thead>
            <tbody>
              {productos.map((producto) => (
                <tr key={producto.id} className={producto.bajoStock ? 'fila-alerta' : undefined}>
                  <td>{producto.codigo ?? '—'}</td>
                  <th scope="row">{producto.nombre}</th>
                  <td>{producto.categoriaNombre ?? 'Sin categoría'}</td>
                  <td className="numero">{dinero.format(producto.precioVenta)}</td>
                  <td className="numero">{cantidadFormato.format(producto.cantidad)}</td>
                  <td className="numero">{cantidadFormato.format(producto.stockMinimo)}</td>
                  <td>
                    {producto.bajoStock ? (
                      <span className="insignia insignia-alerta">Bajo stock</span>
                    ) : (
                      <span className="insignia">Disponible</span>
                    )}
                  </td>
                  <td>
                    <span className="acciones-fila">
                      <button
                        type="button"
                        className="boton boton-suave"
                        aria-label={`Editar ${producto.nombre}`}
                        onClick={() => setVentana({ tipo: 'producto', producto })}
                      >
                        Editar
                      </button>
                      <button
                        type="button"
                        className="boton boton-peligro"
                        aria-label={`Eliminar ${producto.nombre}`}
                        onClick={() => setVentana({ tipo: 'eliminar', producto })}
                      >
                        Eliminar
                      </button>
                    </span>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {ventana?.tipo === 'producto' && (
        <Modal titulo={ventana.producto ? 'Editar producto' : 'Nuevo producto'} onCerrar={cerrar}>
          <ProductoFormulario
            producto={ventana.producto}
            categorias={categorias}
            onGuardado={guardado}
            onCancelar={cerrar}
          />
        </Modal>
      )}

      {ventana?.tipo === 'categorias' && (
        <GestionCategorias
          categorias={categorias}
          onCambio={async () => {
            await cargarCategorias()
            recargar()
          }}
          onCerrar={cerrar}
        />
      )}

      {ventana?.tipo === 'eliminar' && (
        <Modal titulo="Eliminar producto" onCerrar={cerrar}>
          {errorEliminar && (
            <p className="alerta" role="alert">
              {errorEliminar}
            </p>
          )}
          <p>
            ¿Eliminar «{ventana.producto.nombre}»? Si ya tiene ventas registradas, se dará de baja para
            conservar su historial.
          </p>
          <div className="modal-acciones">
            <button type="button" className="boton boton-suave" onClick={cerrar}>
              Cancelar
            </button>
            <button type="button" className="boton boton-peligro" onClick={confirmarEliminar}>
              Eliminar producto
            </button>
          </div>
        </Modal>
      )}
    </>
  )
}
