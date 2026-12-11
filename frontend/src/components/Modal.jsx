import { useEffect, useId, useRef } from 'react'

/** Ventana emergente accesible: se cierra con Escape o al pulsar fuera de ella. */
export function Modal({ titulo, onCerrar, children }) {
  const idTitulo = useId()
  const ventana = useRef(null)
  // Siempre la última función, sin volver a montar el efecto en cada render.
  const alCerrar = useRef(onCerrar)
  useEffect(() => {
    alCerrar.current = onCerrar
  })

  useEffect(() => {
    const anterior = document.activeElement
    ventana.current?.focus()
    const alTeclear = (evento) => {
      if (evento.key === 'Escape') alCerrar.current()
    }
    document.addEventListener('keydown', alTeclear)
    return () => {
      document.removeEventListener('keydown', alTeclear)
      anterior?.focus?.()
    }
  }, [])

  return (
    <div
      className="modal-fondo"
      onMouseDown={(evento) => {
        if (evento.target === evento.currentTarget) onCerrar()
      }}
    >
      <div
        className="modal"
        role="dialog"
        aria-modal="true"
        aria-labelledby={idTitulo}
        tabIndex={-1}
        ref={ventana}
      >
        <h2 id={idTitulo}>{titulo}</h2>
        {children}
      </div>
    </div>
  )
}
