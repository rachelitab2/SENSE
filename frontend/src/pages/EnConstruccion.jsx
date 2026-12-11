import { Link } from 'react-router-dom'

/** Pantalla de una sección que todavía no está implementada (la trae su RFC). */
export function EnConstruccion({ titulo, descripcion, rfc }) {
  return (
    <>
      <header className="pagina-cabecera">
        <h1>{titulo}</h1>
        <p>{descripcion}</p>
      </header>

      <div className="ticks"></div>

      <section className="pagina-vacia">
        <span className="etiqueta">En construcción · {rfc}</span>
        <p>Esta sección estará disponible en una próxima versión de SENSE.</p>
        <Link to="/" className="boton boton-suave">
          Volver al dashboard
        </Link>
      </section>
    </>
  )
}
