import { render } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { vi } from 'vitest'
import App from '../App.jsx'
import { AuthProvider } from '../auth/AuthProvider.jsx'

export const USUARIO = {
  id: 1,
  nombre: 'Ana Pérez',
  email: 'ana@ejemplo.com',
  rol: 'propietario',
  negocio: { id: 7, nombre: 'Colmado Ana' },
}

/** Respuesta JSON como la que devuelve fetch. */
export function respuestaJson(status, cuerpo) {
  return new Response(cuerpo === undefined ? null : JSON.stringify(cuerpo), {
    status,
    headers: { 'Content-Type': status >= 400 ? 'application/problem+json' : 'application/json' },
  })
}

/**
 * Sustituye fetch por un simulador. `rutas` asocia "MÉTODO /ruta" con una función
 * que recibe las opciones de la petición y devuelve una Response.
 */
export function simularApi(rutas) {
  const fetchSimulado = vi.fn(async (url, opciones = {}) => {
    const clave = `${opciones.method ?? 'GET'} ${url}`
    const manejador = rutas[clave]
    if (!manejador) throw new Error(`Petición no esperada: ${clave}`)
    return manejador(opciones)
  })
  vi.stubGlobal('fetch', fetchSimulado)
  return fetchSimulado
}

/** Renderiza la aplicación completa en la ruta indicada. */
export function renderizarApp(ruta = '/') {
  return render(
    <MemoryRouter initialEntries={[ruta]}>
      <AuthProvider>
        <App />
      </AuthProvider>
    </MemoryRouter>,
  )
}
