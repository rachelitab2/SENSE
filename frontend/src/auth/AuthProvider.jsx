import { useCallback, useEffect, useMemo, useState } from 'react'
import { api, EVENTO_SESION_EXPIRADA, guardarToken, leerToken } from '../api.js'
import { AuthContext } from './authContext.js'

/**
 * Guarda la sesión del usuario. Al cargar la página, si hay un token guardado,
 * lo valida con GET /api/auth/yo antes de mostrar las pantallas protegidas.
 */
export function AuthProvider({ children }) {
  const [usuario, setUsuario] = useState(null)
  // 'verificando' mientras se valida el token guardado; luego 'listo'.
  const [estado, setEstado] = useState(() => (leerToken() ? 'verificando' : 'listo'))

  useEffect(() => {
    if (estado !== 'verificando') return
    let cancelado = false

    api('/api/auth/yo')
      .then((datos) => !cancelado && setUsuario(datos))
      .catch(() => {
        if (!cancelado) {
          guardarToken(null)
          setUsuario(null)
        }
      })
      .finally(() => !cancelado && setEstado('listo'))

    return () => {
      cancelado = true
    }
  }, [estado])

  // La API respondió 401: el token caducó o ya no es válido.
  useEffect(() => {
    const alExpirar = () => setUsuario(null)
    window.addEventListener(EVENTO_SESION_EXPIRADA, alExpirar)
    return () => window.removeEventListener(EVENTO_SESION_EXPIRADA, alExpirar)
  }, [])

  const abrirSesion = useCallback((respuesta) => {
    guardarToken(respuesta.token)
    setUsuario(respuesta.usuario)
    return respuesta.usuario
  }, [])

  const iniciarSesion = useCallback(
    async (email, password) =>
      abrirSesion(await api('/api/auth/login', { metodo: 'POST', cuerpo: { email, password } })),
    [abrirSesion],
  )

  const registrar = useCallback(
    async (datos) => abrirSesion(await api('/api/auth/registro', { metodo: 'POST', cuerpo: datos })),
    [abrirSesion],
  )

  const cerrarSesion = useCallback(() => {
    guardarToken(null)
    setUsuario(null)
  }, [])

  const valor = useMemo(
    () => ({ estado, usuario, iniciarSesion, registrar, cerrarSesion }),
    [estado, usuario, iniciarSesion, registrar, cerrarSesion],
  )

  return <AuthContext.Provider value={valor}>{children}</AuthContext.Provider>
}
