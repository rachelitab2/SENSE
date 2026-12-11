import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { useAuth } from '../auth/authContext.js'

/** Muestra las rutas hijas solo con sesión iniciada; si no, redirige a /login. */
export function RutaProtegida() {
  const { estado, usuario } = useAuth()
  const ubicacion = useLocation()

  if (estado === 'verificando') {
    return (
      <div className="cargando" role="status">
        Cargando tu sesión…
      </div>
    )
  }

  if (!usuario) {
    // Se guarda la ruta pedida para volver a ella después de iniciar sesión.
    return <Navigate to="/login" replace state={{ desde: ubicacion.pathname }} />
  }

  return <Outlet />
}

/** Login y registro: si ya hay sesión, lleva al dashboard. */

/** Login y registro: si ya hay sesión, lleva a la ruta solicitada o al dashboard. */
export function SoloInvitados() {
  const { estado, usuario } = useAuth()
  const ubicacion = useLocation()

  if (estado === 'verificando') {
    return (
      <div className="cargando" role="status">
        Cargando tu sesión…
      </div>
    )
  }

  return usuario
    ? <Navigate to={ubicacion.state?.desde ?? '/'} replace />
    : <Outlet />
}

