import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { api, ApiError, EVENTO_SESION_EXPIRADA } from './api.js'

function respuesta(status, cuerpo) {
  return new Response(cuerpo === undefined ? null : JSON.stringify(cuerpo), { status })
}

beforeEach(() => localStorage.clear())
afterEach(() => vi.unstubAllGlobals())

describe('api', () => {
  it('envía el token y el cuerpo en JSON', async () => {
    localStorage.setItem('sense.token', 'abc')
    const fetch = vi.fn().mockResolvedValue(respuesta(200, { ok: true }))
    vi.stubGlobal('fetch', fetch)

    const datos = await api('/api/prueba', { metodo: 'POST', cuerpo: { a: 1 } })

    expect(datos).toEqual({ ok: true })
    const [url, opciones] = fetch.mock.calls[0]
    expect(url).toBe('/api/prueba')
    expect(opciones.method).toBe('POST')
    expect(opciones.headers.Authorization).toBe('Bearer abc')
    expect(opciones.headers['Content-Type']).toBe('application/json')
    expect(opciones.body).toBe('{"a":1}')
  })

  it('sin token no envía la cabecera Authorization', async () => {
    const fetch = vi.fn().mockResolvedValue(respuesta(200, {}))
    vi.stubGlobal('fetch', fetch)

    await api('/api/prueba')

    expect(fetch.mock.calls[0][1].headers.Authorization).toBeUndefined()
  })

  it('un 401 con token borra la sesión y avisa a la aplicación', async () => {
    localStorage.setItem('sense.token', 'caducado')
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(respuesta(401)))
    const alExpirar = vi.fn()
    window.addEventListener(EVENTO_SESION_EXPIRADA, alExpirar)

    await expect(api('/api/auth/yo')).rejects.toBeInstanceOf(ApiError)

    expect(localStorage.getItem('sense.token')).toBeNull()
    expect(alExpirar).toHaveBeenCalledOnce()
    window.removeEventListener(EVENTO_SESION_EXPIRADA, alExpirar)
  })

  it('convierte los errores de validación en errores por campo', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue(
        respuesta(400, {
          title: 'One or more validation errors occurred.',
          errors: { Email: ['The Email field is not a valid e-mail address.'] },
        }),
      ),
    )

    const error = await api('/api/auth/registro', { metodo: 'POST', cuerpo: {} }).catch((e) => e)

    expect(error.status).toBe(400)
    expect(error.errores.Email).toHaveLength(1)
    expect(error.message).toBe('The Email field is not a valid e-mail address.')
  })

  it('un 503 sin cuerpo da un mensaje comprensible', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(respuesta(503)))

    const error = await api('/api/auth/login', { metodo: 'POST', cuerpo: {} }).catch((e) => e)

    expect(error.message).toMatch(/no está disponible/)
  })
})
