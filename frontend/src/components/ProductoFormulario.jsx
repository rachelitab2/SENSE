import { useId, useState } from 'react'
import { api } from '../api.js'
import { Campo } from './Campo.jsx'

// La API devuelve los errores por campo con el nombre en PascalCase.
const CAMPOS_API = {
  Nombre: 'nombre',
  Codigo: 'codigo',
  PrecioVenta: 'precioVenta',
  Costo: 'costo',
  CantidadInicial: 'cantidad',
  StockMinimo: 'stockMinimo',
}

const aTexto = (valor) => (valor === null || valor === undefined ? '' : String(valor))

function datosIniciales(producto) {
  return {
    nombre: producto?.nombre ?? '',
    codigo: producto?.codigo ?? '',
    categoriaId: aTexto(producto?.categoriaId),
    precioVenta: aTexto(producto?.precioVenta),
    costo: aTexto(producto?.costo),
    cantidad: aTexto(producto?.cantidad),
    stockMinimo: aTexto(producto?.stockMinimo),
  }
}

const esNumeroValido = (texto) => texto !== '' && Number.isFinite(Number(texto)) && Number(texto) >= 0

function validar(datos) {
  const errores = {}
  if (!datos.nombre.trim()) errores.nombre = 'Escribe el nombre del producto.'
  if (!esNumeroValido(datos.precioVenta)) errores.precioVenta = 'Escribe un precio válido (0 o más).'
  if (datos.costo !== '' && !esNumeroValido(datos.costo)) errores.costo = 'El costo debe ser 0 o más.'
  if (datos.cantidad !== '' && !esNumeroValido(datos.cantidad)) errores.cantidad = 'La cantidad debe ser 0 o más.'
  if (datos.stockMinimo !== '' && !esNumeroValido(datos.stockMinimo)) {
    errores.stockMinimo = 'El mínimo debe ser 0 o más.'
  }
  return errores
}

/** Formulario para crear o editar un producto (con su cantidad y stock mínimo). */
export function ProductoFormulario({ producto, categorias, onGuardado, onCancelar }) {
  const idCategoria = useId()
  const [datos, setDatos] = useState(() => datosIniciales(producto))
  const [errores, setErrores] = useState({})
  const [error, setError] = useState(null)
  const [enviando, setEnviando] = useState(false)

  const cambiar = (campo) => (evento) => {
    setDatos((anterior) => ({ ...anterior, [campo]: evento.target.value }))
    setErrores((anterior) => ({ ...anterior, [campo]: undefined }))
  }

  async function enviar(evento) {
    evento.preventDefault()
    setError(null)

    const encontrados = validar(datos)
    setErrores(encontrados)
    if (Object.keys(encontrados).length > 0) return

    const cantidad = datos.cantidad === '' ? 0 : Number(datos.cantidad)
    const stockMinimo = datos.stockMinimo === '' ? 0 : Number(datos.stockMinimo)
    const base = {
      nombre: datos.nombre.trim(),
      codigo: datos.codigo.trim() || null,
      categoriaId: datos.categoriaId ? Number(datos.categoriaId) : null,
      precioVenta: Number(datos.precioVenta),
      costo: datos.costo === '' ? null : Number(datos.costo),
    }

    setEnviando(true)
    try {
      if (!producto) {
        await api('/api/productos', {
          metodo: 'POST',
          cuerpo: { ...base, cantidadInicial: cantidad, stockMinimo },
        })
      } else {
        await api(`/api/productos/${producto.id}`, { metodo: 'PUT', cuerpo: base })
        if (cantidad !== producto.cantidad || stockMinimo !== producto.stockMinimo) {
          await api(`/api/productos/${producto.id}/inventario`, {
            metodo: 'PUT',
            cuerpo: { cantidad, stockMinimo },
          })
        }
      }
      await onGuardado()
    } catch (e) {
      const porCampo = {}
      for (const [campo, mensajes] of Object.entries(e.errores ?? {})) {
        if (CAMPOS_API[campo]) porCampo[CAMPOS_API[campo]] = mensajes[0]
      }
      if (e.status === 409) porCampo.codigo = e.message
      setErrores(porCampo)
      if (Object.keys(porCampo).length === 0) setError(e.message)
      setEnviando(false)
    }
  }

  return (
    <form className="formulario" onSubmit={enviar} noValidate>
      {error && (
        <p className="alerta" role="alert">
          {error}
        </p>
      )}
      <Campo
        etiqueta="Nombre"
        required
        maxLength={150}
        value={datos.nombre}
        onChange={cambiar('nombre')}
        error={errores.nombre}
      />
      <div className="campos-fila">
        <Campo
          etiqueta="Código"
          maxLength={50}
          value={datos.codigo}
          onChange={cambiar('codigo')}
          error={errores.codigo}
          ayuda="Opcional. No se puede repetir."
        />
        <div className="campo">
          <label htmlFor={idCategoria}>Categoría</label>
          <select id={idCategoria} value={datos.categoriaId} onChange={cambiar('categoriaId')}>
            <option value="">Sin categoría</option>
            {categorias.map((categoria) => (
              <option key={categoria.id} value={categoria.id}>
                {categoria.nombre}
              </option>
            ))}
          </select>
        </div>
      </div>
      <div className="campos-fila">
        <Campo
          etiqueta="Precio de venta"
          type="number"
          inputMode="decimal"
          step="any"
          min="0"
          required
          value={datos.precioVenta}
          onChange={cambiar('precioVenta')}
          error={errores.precioVenta}
        />
        <Campo
          etiqueta="Costo"
          type="number"
          inputMode="decimal"
          step="any"
          min="0"
          value={datos.costo}
          onChange={cambiar('costo')}
          error={errores.costo}
          ayuda="Opcional."
        />
      </div>
      <div className="campos-fila">
        <Campo
          etiqueta={producto ? 'Cantidad en existencia' : 'Cantidad inicial'}
          type="number"
          inputMode="decimal"
          step="any"
          min="0"
          value={datos.cantidad}
          onChange={cambiar('cantidad')}
          error={errores.cantidad}
        />
        <Campo
          etiqueta="Stock mínimo"
          type="number"
          inputMode="decimal"
          step="any"
          min="0"
          value={datos.stockMinimo}
          onChange={cambiar('stockMinimo')}
          error={errores.stockMinimo}
          ayuda="Avisa cuando la cantidad llegue a este valor."
        />
      </div>
      <div className="modal-acciones">
        <button type="button" className="boton boton-suave" onClick={onCancelar}>
          Cancelar
        </button>
        <button type="submit" className="boton boton-principal" disabled={enviando}>
          {enviando ? 'Guardando…' : 'Guardar'}
        </button>
      </div>
    </form>
  )
}
