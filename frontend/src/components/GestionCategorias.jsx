import { useState } from 'react'
import { api } from '../api.js'
import { Campo } from './Campo.jsx'
import { Modal } from './Modal.jsx'

/** Crear, renombrar y eliminar las categorías del negocio. */
export function GestionCategorias({ categorias, onCambio, onCerrar }) {
  const [nuevo, setNuevo] = useState('')
  const [editando, setEditando] = useState(null) // { id, nombre }
  const [error, setError] = useState(null)
  const [ocupado, setOcupado] = useState(false)

  async function ejecutar(accion) {
    setError(null)
    setOcupado(true)
    try {
      await accion()
      await onCambio()
      return true
    } catch (e) {
      setError(e.message)
      return false
    } finally {
      setOcupado(false)
    }
  }

  async function crear(evento) {
    evento.preventDefault()
    const nombre = nuevo.trim()
    if (!nombre) {
      setError('Escribe el nombre de la categoría.')
      return
    }
    const creada = await ejecutar(() => api('/api/categorias', { metodo: 'POST', cuerpo: { nombre } }))
    if (creada) setNuevo('')
  }

  async function guardarNombre(evento) {
    evento.preventDefault()
    const nombre = editando.nombre.trim()
    if (!nombre) {
      setError('Escribe el nombre de la categoría.')
      return
    }
    const guardada = await ejecutar(() =>
      api(`/api/categorias/${editando.id}`, { metodo: 'PUT', cuerpo: { nombre } }),
    )
    if (guardada) setEditando(null)
  }

  const eliminar = (categoria) => {
    if (!window.confirm(`¿Eliminar la categoría «${categoria.nombre}»? Sus productos quedarán sin categoría.`)) {
      return
    }
    return ejecutar(() => api(`/api/categorias/${categoria.id}`, { metodo: 'DELETE' }))
  }

  return (
    <Modal titulo="Categorías" onCerrar={onCerrar}>
      {error && (
        <p className="alerta" role="alert">
          {error}
        </p>
      )}

      <form className="categoria-nueva" onSubmit={crear} noValidate>
        <Campo
          etiqueta="Nueva categoría"
          maxLength={100}
          value={nuevo}
          onChange={(e) => setNuevo(e.target.value)}
        />
        <button type="submit" className="boton boton-principal" disabled={ocupado}>
          Agregar
        </button>
      </form>

      {categorias.length === 0 ? (
        <p className="pagina-nota">Todavía no tienes categorías.</p>
      ) : (
        <ul className="lista-categorias">
          {categorias.map((categoria) => (
            <li key={categoria.id}>
              {editando?.id === categoria.id ? (
                <form className="categoria-edicion" onSubmit={guardarNombre} noValidate>
                  <Campo
                    etiqueta={`Nombre de ${categoria.nombre}`}
                    maxLength={100}
                    value={editando.nombre}
                    onChange={(e) => setEditando({ ...editando, nombre: e.target.value })}
                  />
                  <button type="submit" className="boton boton-principal" disabled={ocupado}>
                    Guardar
                  </button>
                  <button type="button" className="boton boton-suave" onClick={() => setEditando(null)}>
                    Cancelar
                  </button>
                </form>
              ) : (
                <>
                  <span>{categoria.nombre}</span>
                  <span className="acciones-fila">
                    <button
                      type="button"
                      className="boton boton-suave"
                      aria-label={`Renombrar ${categoria.nombre}`}
                      onClick={() => setEditando({ id: categoria.id, nombre: categoria.nombre })}
                    >
                      Renombrar
                    </button>
                    <button
                      type="button"
                      className="boton boton-peligro"
                      aria-label={`Eliminar categoría ${categoria.nombre}`}
                      disabled={ocupado}
                      onClick={() => eliminar(categoria)}
                    >
                      Eliminar
                    </button>
                  </span>
                </>
              )}
            </li>
          ))}
        </ul>
      )}

      <div className="modal-acciones">
        <button type="button" className="boton boton-suave" onClick={onCerrar}>
          Cerrar
        </button>
      </div>
    </Modal>
  )
}
