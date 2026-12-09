import { NavLink, Outlet } from 'react-router-dom'
import { useAuth } from '../auth/authContext.js'
import {
  IconoAsistente,
  IconoDashboard,
  IconoImportar,
  IconoProductos,
  IconoSalir,
  IconoVentas,
  MarcaSense,
} from './Iconos.jsx'

const SECCIONES = [
  { ruta: '/', texto: 'Dashboard', Icono: IconoDashboard },
  { ruta: '/productos', texto: 'Productos', Icono: IconoProductos },
  { ruta: '/ventas', texto: 'Ventas', Icono: IconoVentas },
  { ruta: '/importar', texto: 'Importar', Icono: IconoImportar },
  { ruta: '/asistente', texto: 'Asistente', Icono: IconoAsistente },
]

/** Estructura de la aplicación con sesión iniciada: menú lateral y contenido. */
export function Layout() {
  const { usuario, cerrarSesion } = useAuth()

  return (
    <div className="app">
      <aside className="menu">
        <div className="menu-cabecera">
          <MarcaSense />
          <div>
            <span className="menu-producto">SENSE</span>
            <span className="menu-negocio" title={usuario.negocio.nombre}>
              {usuario.negocio.nombre}
            </span>
          </div>
        </div>

        <nav aria-label="Secciones">
          <ul className="menu-enlaces">
            {SECCIONES.map(({ ruta, texto, Icono }) => (
              <li key={ruta}>
                <NavLink to={ruta} end={ruta === '/'} className="menu-enlace">
                  <Icono />
                  {texto}
                </NavLink>
              </li>
            ))}
          </ul>
        </nav>

        <div className="menu-usuario">
          <div className="menu-usuario-datos">
            <span className="menu-usuario-nombre">{usuario.nombre}</span>
            <span className="menu-usuario-email">{usuario.email}</span>
          </div>
          <button type="button" className="boton boton-suave" onClick={cerrarSesion}>
            <IconoSalir />
            Cerrar sesión
          </button>
        </div>
      </aside>

      <main className="contenido">
        <Outlet />
      </main>
    </div>
  )
}
