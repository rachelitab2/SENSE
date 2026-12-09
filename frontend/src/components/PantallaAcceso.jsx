import { MarcaSense } from './Iconos.jsx'

/** Marco común de las pantallas de inicio de sesión y registro. */
export function PantallaAcceso({ titulo, descripcion, children, pie }) {
  return (
    <div className="acceso">
      <section className="acceso-panel">
        <div className="acceso-marca">
          <MarcaSense />
          <span>SENSE</span>
        </div>
        <h1>{titulo}</h1>
        <p className="acceso-descripcion">{descripcion}</p>
        {children}
      </section>
      <div className="ticks"></div>
      <footer className="acceso-pie">{pie}</footer>
    </div>
  )
}
