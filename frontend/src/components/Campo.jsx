import { useId } from 'react'

/** Campo de formulario con etiqueta y mensaje de error accesible. */
export function Campo({ etiqueta, error, ayuda, ...props }) {
  const id = useId()
  const idMensaje = `${id}-mensaje`
  const mensaje = error ?? ayuda

  return (
    <div className="campo">
      <label htmlFor={id}>{etiqueta}</label>
      <input
        id={id}
        aria-invalid={error ? true : undefined}
        aria-describedby={mensaje ? idMensaje : undefined}
        {...props}
      />
      {mensaje && (
        <span id={idMensaje} className={error ? 'campo-error' : 'campo-ayuda'}>
          {mensaje}
        </span>
      )}
    </div>
  )
}
