import '@testing-library/jest-dom/vitest'
import { cleanup, fireEvent, screen, within } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { respuestaJson, renderizarApp, simularApi, USUARIO } from './test/utilidades.jsx'

beforeEach(() => localStorage.clear())

afterEach(() => {
  cleanup()
  vi.unstubAllGlobals()
})

function escribir(etiqueta, valor) {
  fireEvent.change(screen.getByLabelText(etiqueta), { target: { value: valor } })
}

describe('Rutas protegidas', () => {
  it('sin sesión, el dashboard redirige al inicio de sesión', async () => {
    simularApi({})

    renderizarApp('/productos')

    expect(await screen.findByRole('heading', { name: 'Inicia sesión' })).toBeInTheDocument()
  })

  it('con un token válido muestra el layout con el negocio del usuario', async () => {
    localStorage.setItem('sense.token', 'token-valido')
    const fetch = simularApi({ 'GET /api/auth/yo': () => respuestaJson(200, USUARIO) })

    renderizarApp('/')

    expect(await screen.findByRole('heading', { name: 'Hola, Ana' })).toBeInTheDocument()
    const menu = screen.getByRole('complementary')
    expect(within(menu).getByText('Colmado Ana')).toBeInTheDocument()
    expect(within(menu).getByRole('link', { name: 'Dashboard' })).toHaveClass('active')
    expect(fetch.mock.calls[0][1].headers.Authorization).toBe('Bearer token-valido')
  })

  it('con un token caducado vuelve al inicio de sesión y lo borra', async () => {
    localStorage.setItem('sense.token', 'token-caducado')
    simularApi({ 'GET /api/auth/yo': () => respuestaJson(401) })

    renderizarApp('/')

    expect(await screen.findByRole('heading', { name: 'Inicia sesión' })).toBeInTheDocument()
    expect(localStorage.getItem('sense.token')).toBeNull()
  })

  it('cerrar sesión borra el token y vuelve al inicio de sesión', async () => {
    localStorage.setItem('sense.token', 'token-valido')
    simularApi({ 'GET /api/auth/yo': () => respuestaJson(200, USUARIO) })
    renderizarApp('/')

    fireEvent.click(await screen.findByRole('button', { name: 'Cerrar sesión' }))

    expect(await screen.findByRole('heading', { name: 'Inicia sesión' })).toBeInTheDocument()
    expect(localStorage.getItem('sense.token')).toBeNull()
  })
})

describe('Inicio de sesión', () => {
  it('con credenciales correctas guarda el token y abre la ruta pedida', async () => {
    const fetch = simularApi({
      'POST /api/auth/login': () =>
        respuestaJson(200, { token: 'token-nuevo', expiraEn: '2026-12-10T00:00:00Z', usuario: USUARIO }),
    })
    renderizarApp('/ventas')

    escribir('Correo electrónico', ' ana@ejemplo.com ')
    escribir('Contraseña', 'Clave-Segura-123')
    fireEvent.click(await screen.findByRole('button', { name: 'Entrar' }))

    expect(await screen.findByRole('heading', { name: 'Ventas' })).toBeInTheDocument()
    expect(localStorage.getItem('sense.token')).toBe('token-nuevo')
    expect(JSON.parse(fetch.mock.calls[0][1].body)).toEqual({
      email: 'ana@ejemplo.com',
      password: 'Clave-Segura-123',
    })
  })

  it('con una contraseña incorrecta muestra el mensaje de la API', async () => {
    simularApi({
      'POST /api/auth/login': () =>
        respuestaJson(401, {
          title: 'Credenciales incorrectas',
          detail: 'El correo o la contraseña no son correctos.',
        }),
    })
    renderizarApp('/login')

    escribir('Correo electrónico', 'ana@ejemplo.com')
    escribir('Contraseña', 'incorrecta')
    fireEvent.click(screen.getByRole('button', { name: 'Entrar' }))

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'El correo o la contraseña no son correctos.',
    )
    expect(screen.getByRole('heading', { name: 'Inicia sesión' })).toBeInTheDocument()
    expect(localStorage.getItem('sense.token')).toBeNull()
  })

  it('sin conexión con el servidor muestra un aviso', async () => {
    vi.stubGlobal('fetch', vi.fn().mockRejectedValue(new TypeError('Failed to fetch')))
    renderizarApp('/login')

    escribir('Correo electrónico', 'ana@ejemplo.com')
    escribir('Contraseña', 'Clave-Segura-123')
    fireEvent.click(screen.getByRole('button', { name: 'Entrar' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('No hay conexión con el servidor.')
  })
})

describe('Registro', () => {
  it('valida los campos antes de llamar a la API', async () => {
    const fetch = simularApi({})
    renderizarApp('/registro')

    escribir('Correo electrónico', 'no-es-un-correo')
    escribir('Contraseña', 'corta')
    fireEvent.click(screen.getByRole('button', { name: 'Crear cuenta' }))

    expect(await screen.findByText('Escribe el nombre del negocio.')).toBeInTheDocument()
    expect(screen.getByText('Escribe tu nombre.')).toBeInTheDocument()
    expect(screen.getByText('Escribe un correo válido.')).toBeInTheDocument()
    expect(screen.getByText('Usa al menos 8 caracteres.')).toBeInTheDocument()
    expect(screen.getByLabelText('Correo electrónico')).toHaveAttribute('aria-invalid', 'true')
    expect(fetch).not.toHaveBeenCalled()
  })

  it('con datos válidos crea la cuenta y entra al dashboard', async () => {
    const fetch = simularApi({
      'POST /api/auth/registro': () =>
        respuestaJson(201, { token: 'token-nuevo', expiraEn: '2026-12-10T00:00:00Z', usuario: USUARIO }),
    })
    renderizarApp('/registro')

    escribir('Nombre del negocio', 'Colmado Ana')
    escribir('Tu nombre', 'Ana Pérez')
    escribir('Correo electrónico', 'ana@ejemplo.com')
    escribir('Contraseña', 'Clave-Segura-123')
    fireEvent.click(screen.getByRole('button', { name: 'Crear cuenta' }))

    expect(await screen.findByRole('heading', { name: 'Hola, Ana' })).toBeInTheDocument()
    expect(JSON.parse(fetch.mock.calls[0][1].body)).toEqual({
      nombreNegocio: 'Colmado Ana',
      nombre: 'Ana Pérez',
      email: 'ana@ejemplo.com',
      password: 'Clave-Segura-123',
    })
  })

  it('con un correo en uso muestra el error junto al campo', async () => {
    simularApi({
      'POST /api/auth/registro': () =>
        respuestaJson(409, { title: 'Correo en uso', detail: 'Ya existe una cuenta con ese correo.' }),
    })
    renderizarApp('/registro')

    escribir('Nombre del negocio', 'Colmado Ana')
    escribir('Tu nombre', 'Ana Pérez')
    escribir('Correo electrónico', 'ana@ejemplo.com')
    escribir('Contraseña', 'Clave-Segura-123')
    fireEvent.click(screen.getByRole('button', { name: 'Crear cuenta' }))

    expect(await screen.findByText('Ya existe una cuenta con ese correo.')).toBeInTheDocument()
    expect(screen.getByLabelText('Correo electrónico')).toHaveAttribute('aria-invalid', 'true')
  })
})
