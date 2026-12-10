import '@testing-library/jest-dom/vitest'
import { cleanup, fireEvent, screen, waitFor, within } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { subtotalLinea } from '../formato.js'
import { respuestaJson, renderizarApp, USUARIO } from '../test/utilidades.jsx'

const ARROZ = { id: 10, codigo: 'ARR-1', nombre: 'Arroz Selecto', precioVenta: 150, cantidad: 20, stockMinimo: 5 }
const JUGO = { id: 11, codigo: null, nombre: 'Jugo de naranja', precioVenta: 80.5, cantidad: 3, stockMinimo: 3 }
const AGOTADO = { id: 12, codigo: 'AGU-1', nombre: 'Agua mineral', precioVenta: 25, cantidad: 0, stockMinimo: 12 }

function venta(id, total, lineas = 1) {
  return { id, fecha: `2026-02-${String(1 + (id % 28)).padStart(2, '0')}T15:30:00Z`, total, usuarioNombre: 'Ana Pérez', lineas }
}

/** Servidor falso en memoria de /api/productos y /api/ventas. */
function servidorFalso({ productos = [], ventas = [], rechazar = null } = {}) {
  const estado = { productos: structuredClone(productos), ventas, llamadas: [] }

  vi.stubGlobal(
    'fetch',
    vi.fn(async (url, opciones = {}) => {
      const metodo = opciones.method ?? 'GET'
      const cuerpo = opciones.body ? JSON.parse(opciones.body) : undefined
      estado.llamadas.push({ metodo, url, cuerpo })
      const [ruta, consulta = ''] = url.split('?')
      const parametros = new URLSearchParams(consulta)

      if (ruta === '/api/auth/yo') return respuestaJson(200, USUARIO)

      if (ruta === '/api/productos') {
        const buscar = (parametros.get('buscar') ?? '').toLowerCase()
        return respuestaJson(
          200,
          estado.productos.filter((p) => !buscar || p.nombre.toLowerCase().includes(buscar)),
        )
      }

      if (ruta === '/api/ventas' && metodo === 'POST') {
        if (rechazar) return respuestaJson(409, rechazar)
        const lineas = cuerpo.lineas.map((l) => {
          const producto = estado.productos.find((p) => p.id === l.productoId)
          producto.cantidad -= l.cantidad
          return {
            productoId: producto.id,
            productoNombre: producto.nombre,
            productoCodigo: producto.codigo,
            cantidad: l.cantidad,
            precioUnitario: producto.precioVenta,
            subtotal: subtotalLinea(l.cantidad, producto.precioVenta),
          }
        })
        return respuestaJson(201, {
          id: 99,
          fecha: '2026-03-01T12:00:00Z',
          total: lineas.reduce((s, l) => s + l.subtotal, 0),
          usuarioId: 1,
          usuarioNombre: 'Ana Pérez',
          lineas,
        })
      }

      if (ruta === '/api/ventas') {
        const pagina = Number(parametros.get('pagina') ?? 1)
        const tamano = Number(parametros.get('tamano') ?? 20)
        const totalPaginas = Math.ceil(estado.ventas.length / tamano)
        return respuestaJson(200, {
          items: estado.ventas.slice((pagina - 1) * tamano, pagina * tamano),
          pagina,
          tamanoPagina: tamano,
          totalVentas: estado.ventas.length,
          totalPaginas,
        })
      }

      const detalle = ruta.match(/^\/api\/ventas\/(\d+)$/)
      if (detalle) {
        return respuestaJson(200, {
          id: Number(detalle[1]),
          fecha: '2026-02-11T15:30:00Z',
          total: 300,
          usuarioId: 1,
          usuarioNombre: 'Ana Pérez',
          lineas: [
            { productoId: 10, productoNombre: 'Arroz Selecto', productoCodigo: 'ARR-1', cantidad: 2, precioUnitario: 150, subtotal: 300 },
          ],
        })
      }

      throw new Error(`Petición no esperada: ${metodo} ${url}`)
    }),
  )
  return estado
}

beforeEach(() => localStorage.setItem('sense.token', 'token-valido'))

afterEach(() => {
  cleanup()
  localStorage.clear()
  vi.unstubAllGlobals()
})

describe('subtotalLinea', () => {
  it('redondea a 2 decimales como la base de datos (mitad hacia arriba)', () => {
    expect(subtotalLinea(2.5, 33.33)).toBe(83.33)
    expect(subtotalLinea(3, 150)).toBe(450)
    expect(subtotalLinea('0.5', 10.01)).toBe(5.01)
  })
})

describe('Nueva venta', () => {
  async function abrirNuevaVenta(datos) {
    const servidor = servidorFalso(datos)
    renderizarApp('/ventas/nueva')
    await screen.findByRole('heading', { name: 'Nueva venta' })
    await screen.findByText('Arroz Selecto')
    return servidor
  }

  const cantidadDe = (nombre) => screen.getByLabelText(`Cantidad de ${nombre}`)

  it('arma la venta, calcula el total y la registra', async () => {
    const servidor = await abrirNuevaVenta({ productos: [ARROZ, JUGO] })

    fireEvent.click(screen.getByRole('button', { name: 'Agregar Arroz Selecto' }))
    fireEvent.click(screen.getByRole('button', { name: 'Agregar Jugo de naranja' }))
    fireEvent.change(cantidadDe('Arroz Selecto'), { target: { value: '3' } })
    fireEvent.change(cantidadDe('Jugo de naranja'), { target: { value: '2' } })

    // 3 × 150 + 2 × 80,50 = 611
    expect(screen.getByText(/Total:/)).toHaveTextContent('611.00')
    fireEvent.click(screen.getByRole('button', { name: 'Confirmar venta' }))

    expect(await screen.findByRole('heading', { name: 'Venta registrada' })).toBeInTheDocument()
    expect(screen.getByRole('status')).toHaveTextContent('611.00')
    const peticion = servidor.llamadas.find((l) => l.metodo === 'POST' && l.url === '/api/ventas')
    expect(peticion.cuerpo).toEqual({
      lineas: [
        { productoId: 10, cantidad: 3 },
        { productoId: 11, cantidad: 2 },
      ],
    })
    // El cuerpo no incluye precios: los decide el servidor.
    expect(JSON.stringify(peticion.cuerpo)).not.toMatch(/precio|total/i)
  })

  it('agregar dos veces el mismo producto suma la cantidad y se puede quitar', async () => {
    await abrirNuevaVenta({ productos: [ARROZ] })

    fireEvent.click(screen.getByRole('button', { name: 'Agregar Arroz Selecto' }))
    fireEvent.click(screen.getByRole('button', { name: 'Agregar Arroz Selecto' }))
    expect(cantidadDe('Arroz Selecto')).toHaveValue(2)

    fireEvent.click(screen.getByRole('button', { name: 'Quitar Arroz Selecto' }))
    expect(screen.getByText('Agrega productos para empezar la venta.')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Confirmar venta' })).toBeDisabled()
  })

  it('no permite agregar un producto agotado', async () => {
    await abrirNuevaVenta({ productos: [ARROZ, AGOTADO] })

    expect(screen.getByRole('button', { name: 'Agregar Agua mineral' })).toBeDisabled()
    expect(screen.getByRole('button', { name: 'Agregar Agua mineral' })).toHaveTextContent('Agotado')
  })

  it('avisa y bloquea la venta si la cantidad supera la existencia', async () => {
    await abrirNuevaVenta({ productos: [ARROZ, JUGO] })

    fireEvent.click(screen.getByRole('button', { name: 'Agregar Jugo de naranja' }))
    fireEvent.change(cantidadDe('Jugo de naranja'), { target: { value: '5' } })

    expect(screen.getByText('Solo hay 3 en existencia.')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Confirmar venta' })).toBeDisabled()

    fireEvent.change(cantidadDe('Jugo de naranja'), { target: { value: '3' } })
    expect(screen.getByRole('button', { name: 'Confirmar venta' })).toBeEnabled()
  })

  it('bloquea la venta con una cantidad vacía o cero', async () => {
    await abrirNuevaVenta({ productos: [ARROZ] })

    fireEvent.click(screen.getByRole('button', { name: 'Agregar Arroz Selecto' }))
    fireEvent.change(cantidadDe('Arroz Selecto'), { target: { value: '0' } })

    expect(screen.getByText('Escribe una cantidad válida.')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Confirmar venta' })).toBeDisabled()
  })

  it('muestra el error del servidor cuando no hay stock y conserva la venta', async () => {
    await abrirNuevaVenta({
      productos: [ARROZ],
      rechazar: { title: 'Stock insuficiente', detail: 'No hay existencias suficientes de «Arroz Selecto»: disponibles 1, solicitadas 2.' },
    })

    fireEvent.click(screen.getByRole('button', { name: 'Agregar Arroz Selecto' }))
    fireEvent.click(screen.getByRole('button', { name: 'Confirmar venta' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('No hay existencias suficientes de «Arroz Selecto»')
    expect(cantidadDe('Arroz Selecto')).toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: 'Venta registrada' })).not.toBeInTheDocument()
  })

  it('busca productos por nombre', async () => {
    const servidor = await abrirNuevaVenta({ productos: [ARROZ, JUGO] })

    fireEvent.change(screen.getByLabelText('Buscar producto'), { target: { value: 'jugo' } })

    await waitFor(() => expect(screen.queryByText('Arroz Selecto')).not.toBeInTheDocument())
    expect(screen.getByText('Jugo de naranja')).toBeInTheDocument()
    expect(servidor.llamadas.some((l) => l.url === '/api/productos?buscar=jugo')).toBe(true)
  })

  it('después de registrar permite empezar otra venta', async () => {
    await abrirNuevaVenta({ productos: [ARROZ] })
    fireEvent.click(screen.getByRole('button', { name: 'Agregar Arroz Selecto' }))
    fireEvent.click(screen.getByRole('button', { name: 'Confirmar venta' }))
    await screen.findByRole('heading', { name: 'Venta registrada' })

    fireEvent.click(screen.getByRole('button', { name: 'Registrar otra venta' }))

    expect(await screen.findByRole('heading', { name: 'Nueva venta' })).toBeInTheDocument()
    expect(screen.getByText('Agrega productos para empezar la venta.')).toBeInTheDocument()
  })
})

describe('Historial de ventas', () => {
  async function abrirHistorial(datos) {
    const servidor = servidorFalso(datos)
    renderizarApp('/ventas')
    await screen.findByRole('heading', { name: 'Ventas' })
    return servidor
  }

  it('lista las ventas con su total', async () => {
    await abrirHistorial({ ventas: [venta(2, 611, 2), venta(1, 300)] })

    const filas = await screen.findAllByRole('row')
    // Encabezado + 2 ventas.
    expect(filas).toHaveLength(3)
    expect(within(filas[1]).getByText('611.00', { exact: false })).toBeInTheDocument()
    expect(within(filas[1]).getByText('Ana Pérez')).toBeInTheDocument()
    expect(screen.getByText(/2 ventas/)).toBeInTheDocument()
  })

  it('muestra un mensaje cuando no hay ventas', async () => {
    await abrirHistorial({ ventas: [] })

    expect(await screen.findByText(/Todavía no has registrado ventas/)).toBeInTheDocument()
  })

  it('filtra por fechas enviando el día completo en hora local', async () => {
    const servidor = await abrirHistorial({ ventas: [venta(1, 300)] })
    await screen.findAllByRole('row')

    fireEvent.change(screen.getByLabelText('Desde'), { target: { value: '2026-02-01' } })
    await waitFor(() => expect(servidor.llamadas.some((l) => l.url.includes('desde='))).toBe(true))
    fireEvent.change(screen.getByLabelText('Hasta'), { target: { value: '2026-02-28' } })

    const esperada = new URLSearchParams({
      pagina: '1',
      tamano: '20',
      desde: new Date('2026-02-01T00:00:00').toISOString(),
      hasta: new Date('2026-02-28T23:59:59.999').toISOString(),
    })
    await waitFor(() => expect(servidor.llamadas.some((l) => l.url === `/api/ventas?${esperada}`)).toBe(true))
    expect(screen.getByRole('button', { name: 'Quitar filtros' })).toBeInTheDocument()
  })

  it('avisa cuando el rango de fechas está al revés', async () => {
    await abrirHistorial({ ventas: [venta(1, 300)] })

    fireEvent.change(screen.getByLabelText('Hasta'), { target: { value: '2026-01-01' } })
    fireEvent.change(screen.getByLabelText('Desde'), { target: { value: '2026-02-01' } })

    expect(await screen.findByRole('alert')).toHaveTextContent('no puede ser posterior')
  })

  it('pagina el historial', async () => {
    const ventas = Array.from({ length: 25 }, (_, i) => venta(i + 1, 100 + i))
    const servidor = await abrirHistorial({ ventas })
    await screen.findAllByRole('row')
    expect(screen.getByText(/Página 1 de 2/)).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Anterior' })).toBeDisabled()

    fireEvent.click(screen.getByRole('button', { name: 'Siguiente' }))

    expect(await screen.findByText(/Página 2 de 2/)).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Siguiente' })).toBeDisabled()
    expect(servidor.llamadas.some((l) => l.url === '/api/ventas?pagina=2&tamano=20')).toBe(true)
  })

  it('muestra el detalle de una venta', async () => {
    await abrirHistorial({ ventas: [venta(1, 300)] })

    fireEvent.click(await screen.findByRole('button', { name: 'Ver detalle de la venta 1' }))

    const detalle = await screen.findByRole('dialog', { name: 'Detalle de la venta' })
    expect(within(detalle).getByText(/Arroz Selecto/)).toBeInTheDocument()
    expect(within(detalle).getByText(/Total:/)).toHaveTextContent('300.00')
    fireEvent.click(within(detalle).getByRole('button', { name: 'Cerrar' }))
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
  })
})
