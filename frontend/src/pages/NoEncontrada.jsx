import { Link } from 'react-router-dom'

export function NoEncontrada() {
  return (
    <div className="acceso">
      <section className="acceso-panel">
        <h1>Página no encontrada</h1>
        <p className="acceso-descripcion">La dirección que buscas no existe.</p>
        <Link to="/" className="boton boton-suave">
          Ir al inicio
        </Link>
      </section>
    </div>
  )
}
