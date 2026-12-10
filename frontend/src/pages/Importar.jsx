import { useId, useState } from 'react'
import { api, ApiError } from '../api.js'
import './Importar.css'

const RUTA = '/api/importaciones/productos'
const MAXIMO_ERRORES_VISIBLES = 200

const plural = (n, singular, pluralTexto) => `${n} ${n === 1 ? singular : pluralTexto}`

function resumen({ nuevos, actualizados, categoriasNuevas }) {
  return (
    `${plural(nuevos, 'producto nuevo', 'productos nuevos')}, ` +
    `${plural(actualizados, 'producto por actualizar', 'productos por actualizar')} y ` +
    `${plural(categoriasNuevas, 'categoría nueva', 'categorías nuevas')}`
  )
}

/** Importación de productos desde CSV y Excel (RFC-014). */
export function Importar() {
  const idArchivo = useId()
  const [archivo, setArchivo] = useState(null)
  const [trabajando, setTrabajando] = useState(false)
  // null | { tipo: 'validado' | 'errores' | 'importado' | 'fallo', resultado?, errores?, mensaje? }
  const [estado, setEstado] = useState(null)

  const cambiarArchivo = (evento) => {
    setArchivo(evento.target.files?.[0] ?? null)
    // Un archivo distinto obliga a validar de nuevo.
    setEstado(null)
  }

  const enviar = async (validar) => {
    setTrabajando(true)
    const formulario = new FormData()
    formulario.append('archivo', archivo)
    try {
      const resultado = await api(`${RUTA}${validar ? '?validar=true' : ''}`, {
        metodo: 'POST',
        cuerpo: formulario,
      })
      if (resultado.errores.length > 0) {
        setEstado({ tipo: 'errores', errores: resultado.errores })
      } else {
        setEstado({ tipo: validar ? 'validado' : 'importado', resultado })
      }
    } catch (e) {
      const errores = e instanceof ApiError ? e.detalle?.errores : null
      setEstado(
        errores?.length
          ? { tipo: 'errores', errores }
          : { tipo: 'fallo', mensaje: e.message },
      )
    } finally {
      setTrabajando(false)
    }
  }

  return (
    <>
      <header className="pagina-cabecera">
        <div>
          <h1>Importar</h1>
          <p>Carga tus productos desde un archivo CSV o Excel.</p>
        </div>
      </header>

      <div className="ticks"></div>

      <section className="importar-seccion" aria-labelledby="importar-plantilla">
        <h2 id="importar-plantilla">1. Descarga la plantilla</h2>
        <p className="importar-nota">Llénala con tus productos y guárdala como CSV o Excel.</p>
        <div className="acciones-fila">
          <a className="boton boton-suave" href={`${RUTA}/plantilla?formato=csv`} download>
            Plantilla CSV
          </a>
          <a className="boton boton-suave" href={`${RUTA}/plantilla?formato=xlsx`} download>
            Plantilla Excel
          </a>
        </div>
        <ul className="importar-ayuda">
          <li>
            Obligatorias: <code>codigo</code>, <code>nombre</code> y <code>precio_venta</code>.
            Opcionales: <code>categoria</code>, <code>costo</code>, <code>cantidad</code> y{' '}
            <code>stock_minimo</code>.
          </li>
          <li>Los decimales llevan punto (12.50), sin separador de miles.</li>
          <li>
            Si un código ya existe, el producto se actualiza en vez de duplicarse. Las celdas
            vacías no borran los datos que ya tiene.
          </li>
          <li>Máximo 5 MB y 5 000 productos por archivo.</li>
        </ul>
      </section>

      <section className="importar-seccion" aria-labelledby="importar-archivo">
        <h2 id="importar-archivo">2. Sube tu archivo</h2>
        <div className="campo">
          <label htmlFor={idArchivo}>Archivo de productos</label>
          <input
            id={idArchivo}
            type="file"
            accept=".csv,.xlsx"
            onChange={cambiarArchivo}
            disabled={trabajando}
          />
        </div>
        <div className="acciones-fila">
          <button
            type="button"
            className="boton boton-suave"
            onClick={() => enviar(true)}
            disabled={!archivo || trabajando}
          >
            Validar
          </button>
          <button
            type="button"
            className="boton boton-principal"
            onClick={() => enviar(false)}
            disabled={estado?.tipo !== 'validado' || trabajando}
          >
            Importar
          </button>
        </div>
        <p className="importar-nota">
          Primero valida: así ves los errores antes de guardar. Importar solo se habilita cuando el
          archivo no tiene errores.
        </p>

        {estado?.tipo === 'validado' && (
          <p role="status" className="alerta alerta-ok">
            El archivo es válido: {resumen(estado.resultado)}. Todavía no se guardó nada.
          </p>
        )}
        {estado?.tipo === 'importado' && (
          <p role="status" className="alerta alerta-ok">
            Importación completa: {resumen(estado.resultado)}.
          </p>
        )}
        {estado?.tipo === 'fallo' && (
          <p role="alert" className="alerta">
            {estado.mensaje}
          </p>
        )}
        {estado?.tipo === 'errores' && <TablaErrores errores={estado.errores} />}
      </section>
    </>
  )
}

function TablaErrores({ errores }) {
  const visibles = errores.slice(0, MAXIMO_ERRORES_VISIBLES)
  return (
    <>
      <p role="alert" className="alerta">
        Se {errores.length === 1 ? 'encontró 1 error' : `encontraron ${errores.length} errores`}.
        No se guardó nada: corrige el archivo y vuelve a validarlo.
      </p>
      <div className="tabla-contenedor">
        <table className="tabla tabla-importacion">
          <caption className="solo-lectores">Errores del archivo</caption>
          <thead>
            <tr>
              <th scope="col">Fila</th>
              <th scope="col">Columna</th>
              <th scope="col">Mensaje</th>
            </tr>
          </thead>
          <tbody>
            {visibles.map((error, i) => (
              <tr key={i}>
                <td>{error.fila}</td>
                <td>{error.columna ?? '—'}</td>
                <td>{error.mensaje}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      {errores.length > visibles.length && (
        <p className="importar-nota">
          Se muestran los primeros {visibles.length} de {errores.length} errores.
        </p>
      )}
    </>
  )
}
