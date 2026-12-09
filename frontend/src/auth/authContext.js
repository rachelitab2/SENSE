import { createContext, useContext } from 'react'

export const AuthContext = createContext(null)

/** Sesión actual: { estado, usuario, iniciarSesion, registrar, cerrarSesion }. */
export function useAuth() {
  const contexto = useContext(AuthContext)
  if (!contexto) {
    throw new Error('useAuth debe usarse dentro de <AuthProvider>.')
  }
  return contexto
}
