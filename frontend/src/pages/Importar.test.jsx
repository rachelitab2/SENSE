import '@testing-library/jest-dom/vitest'
import { cleanup, fireEvent, screen, waitFor, within } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { respuestaJson, renderizarApp, USUARIO } from '../test/utilidades.jsx'

const RESUMEN = { guardado: false, totalFilas: 3, nuevos: 2, actualizados: 1, categoriasNuevas: 1, errores: [] }
const ERRORES = [
  { fila: 3, columna: 'nombre', mensaje: 'El nombre es obligatorio.' },
  { fila: 4, columna: 'precio_venta', mensaje: '«abc» no es un número.' },
]

/** Servidor falso de /api/importaciones/productos: `respuestas` decide qué devuelve cada llamada. */
function servidorFalso(respuestas) {
  const llamadas = []
  vi.stubGlobal(
    'fetch',
    vi.fn(async (url, opciones = {}) => {
      llamadas.push({ url, metodo: opciones.method ?? 'GET', cuerpo: opciones.body, cabeceras: opciones.headers })
      if (url === '/api/auth/yo') return respuestaJson(200, USUARIO)
      if (url.startsWith('/api/importaciones/productos')) {
        const validar = url.includes('validar=true')
        return respuestas(validar)
      }
      throw new Error(`Petición no esperada: ${url}`)
    }),
  )
  return llamadas
}

const archivoCsv = (nombre = 'productos.csv') =>
  new File(['codigo,nombre,precio_venta\nA-1,Arroz,100'], nombre, { type: 'text/csv' })

async function abrirImportar() {
  renderizarApp('/importar')
  await screen.findByRole('heading', { name: 'Importar' })
}

const elegirArchivo = (archivo) =>
  fireEvent.change(screen.getByLabelText('Archivo de productos'), { target: { files: [archivo] } })

beforeEach(() => localStorage.setItem('sense.token', 'token-valido'))

afterEach(() => {
  cleanup()
  localStorage.clear()
  vi.unstubAllGlobals()
})

describe('Importar', () => {
  it('ofrece las plantillas CSV y Excel para descargar', async () => {
    servidorFalso(() => respuestaJson(200, RESUMEN))
    await abrirImportar()

    expect(screen.getByRole('link', { name: 'Plantilla CSV' })).toHaveAttribute(
      'href',
      '/api/importaciones/productos/plantilla?formato=csv',
    )
    expect(screen.getByRole('link', { name: 'Plantilla Excel' })).toHaveAttribute(
      'href',
      '/api/importaciones/productos/plantilla?formato=xlsx',
    )
  })

  it('no deja validar ni importar hasta elegir un archivo', async () => {
    servidorFalso(() => respuestaJson(200, RESUMEN))
    await abrirImportar()

    expect(screen.getByRole('button', { name: 'Validar' })).toBeDisabled()
    expect(screen.getByRole('button', { name: 'Importar' })).toBeDisabled()
  })

  it('valida el archivo, muestra el resumen y entonces habilita Importar', async () => {
    const llamadas = servidorFalso(() => respuestaJson(200, RESUMEN))
    await abrirImportar()
    elegirArchivo(archivoCsv())

    fireEvent.click(screen.getByRole('button', { name: 'Validar' }))

    const aviso = await screen.findByRole('status')
    expect(aviso).toHaveTextContent('El archivo es válido')
    expect(aviso).toHaveTextContent('2 productos nuevos, 1 producto por actualizar y 1 categoría nueva')
    expect(aviso).toHaveTextContent('Todavía no se guardó nada')
    expect(screen.getByRole('button', { name: 'Importar' })).toBeEnabled()

    const peticion = llamadas.find((l) => l.metodo === 'POST')
    expect(peticion.url).toBe('/api/importaciones/productos?validar=true')
    // Se envía como formulario, sin forzar Content-Type: lo pone el navegador con su frontera.
    expect(peticion.cuerpo).toBeInstanceOf(FormData)
    expect(peticion.cuerpo.get('archivo').name).toBe('productos.csv')
    expect(peticion.cabeceras['Content-Type']).toBeUndefined()
    expect(peticion.cabeceras.Authorization).toBe('Bearer token-valido')
  })

  it('importa y muestra el resultado', async () => {
    const llamadas = servidorFalso((validar) =>
      respuestaJson(200, { ...RESUMEN, guardado: !validar }),
    )
    await abrirImportar()
    elegirArchivo(archivoCsv())
    fireEvent.click(screen.getByRole('button', { name: 'Validar' }))
    await screen.findByText(/El archivo es válido/)

    fireEvent.click(screen.getByRole('button', { name: 'Importar' }))

    expect(await screen.findByText(/Importación completa/)).toHaveTextContent('2 productos nuevos')
    expect(llamadas.filter((l) => l.metodo === 'POST').map((l) => l.url)).toEqual([
      '/api/importaciones/productos?validar=true',
      '/api/importaciones/productos',
    ])
    expect(screen.getByRole('button', { name: 'Importar' })).toBeDisabled()
  })

  it('muestra cada error con su fila y columna y no deja importar', async () => {
    servidorFalso(() => respuestaJson(200, { ...RESUMEN, errores: ERRORES }))
    await abrirImportar()
    elegirArchivo(archivoCsv())

    fireEvent.click(screen.getByRole('button', { name: 'Validar' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Se encontraron 2 errores. No se guardó nada')
    const filas = screen.getAllByRole('row')
    expect(filas).toHaveLength(3) // encabezado + 2 errores
    expect(within(filas[1]).getByText('3')).toBeInTheDocument()
    expect(within(filas[1]).getByText('nombre')).toBeInTheDocument()
    expect(within(filas[2]).getByText('«abc» no es un número.')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Importar' })).toBeDisabled()
  })

  it('un error de formato del archivo (400 sin lista) se muestra como mensaje', async () => {
    servidorFalso(() =>
      respuestaJson(400, { title: 'Archivo no válido', detail: 'El archivo debe ser .csv o .xlsx.' }),
    )
    await abrirImportar()
    elegirArchivo(archivoCsv('productos.txt'))

    fireEvent.click(screen.getByRole('button', { name: 'Validar' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('El archivo debe ser .csv o .xlsx.')
    expect(screen.getByRole('button', { name: 'Importar' })).toBeDisabled()
  })

  it('si al importar el servidor devuelve errores de filas, los lista', async () => {
    servidorFalso((validar) =>
      validar
        ? respuestaJson(200, RESUMEN)
        : respuestaJson(400, { title: 'El archivo tiene errores', errores: ERRORES }),
    )
    await abrirImportar()
    elegirArchivo(archivoCsv())
    fireEvent.click(screen.getByRole('button', { name: 'Validar' }))
    await screen.findByText(/El archivo es válido/)

    fireEvent.click(screen.getByRole('button', { name: 'Importar' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Se encontraron 2 errores')
    expect(screen.getAllByRole('row')).toHaveLength(3)
  })

  it('cambiar de archivo borra el resultado y obliga a validar otra vez', async () => {
    servidorFalso(() => respuestaJson(200, RESUMEN))
    await abrirImportar()
    elegirArchivo(archivoCsv())
    fireEvent.click(screen.getByRole('button', { name: 'Validar' }))
    await screen.findByText(/El archivo es válido/)

    elegirArchivo(archivoCsv('otro.csv'))

    await waitFor(() => expect(screen.queryByRole('status')).not.toBeInTheDocument())
    expect(screen.getByRole('button', { name: 'Importar' })).toBeDisabled()
  })

  it('limita la tabla a los primeros 200 errores y lo avisa', async () => {
    const muchos = Array.from({ length: 250 }, (_, i) => ({ fila: i + 2, columna: 'nombre', mensaje: 'Falta.' }))
    servidorFalso(() => respuestaJson(200, { ...RESUMEN, errores: muchos }))
    await abrirImportar()
    elegirArchivo(archivoCsv())

    fireEvent.click(screen.getByRole('button', { name: 'Validar' }))

    expect(await screen.findByText('Se muestran los primeros 200 de 250 errores.')).toBeInTheDocument()
    expect(screen.getAllByRole('row')).toHaveLength(201)
  })
})
