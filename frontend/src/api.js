// Cliente de la API de SENSE (RFC-010).
// Usa rutas relativas /api/...: en Docker las atiende el proxy de Nginx (RFC-005)
// y con `npm run dev` el proxy de Vite (vite.config.js).

const CLAVE_TOKEN = 'sense.token'

/** Evento que se emite cuando la API responde 401 a una petición con token. */
export const EVENTO_SESION_EXPIRADA = 'sense:sesion-expirada'

export function leerToken() {
  try {
    return localStorage.getItem(CLAVE_TOKEN)
  } catch {
    return null
  }
}

export function guardarToken(token) {
  try {
    if (token) {
      localStorage.setItem(CLAVE_TOKEN, token)
    } else {
      localStorage.removeItem(CLAVE_TOKEN)
    }
  } catch {
    // Sin almacenamiento disponible (modo privado): la sesión dura lo que la pestaña.
  }
}

/** Error de la API con el mensaje listo para mostrar y los errores por campo. */
export class ApiError extends Error {
  constructor(status, mensaje, errores = {}, detalle = null) {
    super(mensaje)
    this.name = 'ApiError'
    this.status = status
    this.errores = errores
    // Cuerpo completo de la respuesta (ProblemDetails), por si trae campos propios como `errores`.
    this.detalle = detalle
  }
}

// Convierte una respuesta ProblemDetails (application/problem+json) en ApiError.
async function crearError(respuesta) {
  let problema = null
  try {
    problema = await respuesta.json()
  } catch {
    // Respuesta sin cuerpo JSON.
  }

  const errores = problema?.errors ?? {}
  const primerError = Object.values(errores).flat()[0]
  const mensaje =
    problema?.detail ??
    primerError ??
    problema?.title ??
    (respuesta.status >= 500
      ? 'El servidor no está disponible. Inténtalo de nuevo en unos minutos.'
      : 'No se pudo completar la solicitud.')

  return new ApiError(respuesta.status, mensaje, errores, problema)
}

/**
 * Llama a la API. Agrega el token si existe y lanza ApiError si la respuesta no es 2xx.
 * Un 401 con token significa que la sesión ya no es válida: se borra y se avisa a la app.
 */
export async function api(ruta, { metodo = 'GET', cuerpo } = {}) {
  const token = leerToken()
  const cabeceras = { Accept: 'application/json' }
  // Un FormData (subida de archivos) lo envía el navegador con su propio Content-Type y frontera.
  const esFormulario = cuerpo instanceof FormData
  if (cuerpo !== undefined && !esFormulario) cabeceras['Content-Type'] = 'application/json'
  if (token) cabeceras.Authorization = `Bearer ${token}`

  let respuesta
  try {
    respuesta = await fetch(ruta, {
      method: metodo,
      headers: cabeceras,
      body: cuerpo === undefined ? undefined : esFormulario ? cuerpo : JSON.stringify(cuerpo),
    })
  } catch {
    throw new ApiError(0, 'No hay conexión con el servidor.')
  }

  if (respuesta.status === 401 && token) {
    guardarToken(null)
    window.dispatchEvent(new Event(EVENTO_SESION_EXPIRADA))
  }

  if (!respuesta.ok) {
    throw await crearError(respuesta)
  }

  return respuesta.status === 204 ? null : respuesta.json()
}
