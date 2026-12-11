import '@testing-library/jest-dom/vitest'
import { cleanup, fireEvent, screen, waitFor, within } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { respuestaJson, renderizarApp, USUARIO } from '../test/utilidades.jsx'

/** Servidor falso en memoria: imita los endpoints de /api/productos y /api/categorias. */
function servidorFalso({ productos = [], categorias = [] } = {}) {
  const estado = {
    productos: structuredClone(productos),
    categorias: structuredClone(categorias),
    llamadas: [],
    siguienteId: 100,
  }

  const conCategoria = (p) => ({
    ...p,
    categoriaNombre: estado.categorias.find((c) => c.id === p.categoriaId)?.nombre ?? null,
    bajoStock: p.cantidad <= p.stockMinimo,
  })

  const fetchSimulado = vi.fn(async (url, opciones = {}) => {
    const metodo = opciones.method ?? 'GET'
    const cuerpo = opciones.body ? JSON.parse(opciones.body) : undefined
    estado.llamadas.push({ metodo, url, cuerpo })
    const [ruta, consulta = ''] = url.split('?')
    const parametros = new URLSearchParams(consulta)

    if (ruta === '/api/auth/yo') return respuestaJson(200, USUARIO)

    if (ruta === '/api/categorias') {
      if (metodo === 'GET') return respuestaJson(200, estado.categorias)
      if (estado.categorias.some((c) => c.nombre === cuerpo.nombre)) {
        return respuestaJson(409, { detail: 'Ya existe una categoría con ese nombre.' })
      }
      const nueva = { id: estado.siguienteId++, nombre: cuerpo.nombre }
      estado.categorias.push(nueva)
      return respuestaJson(201, nueva)
    }

    let coincidencia = ruta.match(/^\/api\/categorias\/(\d+)$/)
    if (coincidencia) {
      const id = Number(coincidencia[1])
      if (metodo === 'PUT') {
        const categoria = estado.categorias.find((c) => c.id === id)
        categoria.nombre = cuerpo.nombre
        return respuestaJson(200, categoria)
      }
      estado.categorias = estado.categorias.filter((c) => c.id !== id)
      estado.productos.forEach((p) => {
        if (p.categoriaId === id) p.categoriaId = null
      })
      return respuestaJson(204)
    }

    if (ruta === '/api/productos') {
      if (metodo === 'GET') {
        const buscar = (parametros.get('buscar') ?? '').toLowerCase()
        const categoriaId = parametros.get('categoriaId')
        const lista = estado.productos
          .filter(
            (p) =>
              !buscar ||
              p.nombre.toLowerCase().includes(buscar) ||
              (p.codigo ?? '').toLowerCase().includes(buscar),
          )
          .filter((p) => !categoriaId || p.categoriaId === Number(categoriaId))
        return respuestaJson(200, lista.map(conCategoria))
      }
      if (cuerpo.codigo && estado.productos.some((p) => p.codigo === cuerpo.codigo)) {
        return respuestaJson(409, { title: 'Código en uso', detail: 'Ya existe un producto con ese código en tu negocio.' })
      }
      const nuevo = {
        id: estado.siguienteId++,
        codigo: cuerpo.codigo,
        nombre: cuerpo.nombre,
        categoriaId: cuerpo.categoriaId,
        precioVenta: cuerpo.precioVenta,
        costo: cuerpo.costo,
        activo: true,
        cantidad: cuerpo.cantidadInicial,
        stockMinimo: cuerpo.stockMinimo,
      }
      estado.productos.push(nuevo)
      return respuestaJson(201, conCategoria(nuevo))
    }

    coincidencia = ruta.match(/^\/api\/productos\/(\d+)(\/inventario)?$/)
    if (coincidencia) {
      const producto = estado.productos.find((p) => p.id === Number(coincidencia[1]))
      if (metodo === 'DELETE') {
        estado.productos = estado.productos.filter((p) => p !== producto)
        return respuestaJson(204)
      }
      if (coincidencia[2]) {
        producto.cantidad = cuerpo.cantidad
        producto.stockMinimo = cuerpo.stockMinimo
      } else {
        Object.assign(producto, cuerpo)
      }
      return respuestaJson(200, conCategoria(producto))
    }

    throw new Error(`Petición no esperada: ${metodo} ${url}`)
  })

  vi.stubGlobal('fetch', fetchSimulado)
  return estado
}

const GRANOS = { id: 1, nombre: 'Granos' }
const BEBIDAS = { id: 2, nombre: 'Bebidas' }
const ARROZ = {
  id: 10, codigo: 'ARR-1', nombre: 'Arroz Selecto', categoriaId: 1,
  precioVenta: 150, costo: 100, activo: true, cantidad: 20, stockMinimo: 5,
}
const JUGO = {
  id: 11, codigo: 'JUG-1', nombre: 'Jugo de naranja', categoriaId: 2,
  precioVenta: 80, costo: 50, activo: true, cantidad: 3, stockMinimo: 3,
}

beforeEach(() => localStorage.setItem('sense.token', 'token-valido'))

afterEach(() => {
  cleanup()
  localStorage.clear()
  vi.unstubAllGlobals()
  vi.restoreAllMocks()
})

function escribir(etiqueta, valor) {
  fireEvent.change(screen.getByLabelText(etiqueta), { target: { value: valor } })
}

async function abrirProductos(datos) {
  const servidor = servidorFalso(datos)
  renderizarApp('/productos')
  await screen.findByRole('heading', { name: 'Productos' })
  return servidor
}

describe('Página Productos', () => {
  it('lista los productos y marca los que tienen poca existencia', async () => {
    await abrirProductos({ productos: [ARROZ, JUGO], categorias: [GRANOS, BEBIDAS] })

    const filaArroz = (await screen.findByRole('row', { name: /Arroz Selecto/ }))
    const filaJugo = screen.getByRole('row', { name: /Jugo de naranja/ })

    expect(within(filaArroz).getByText('Granos')).toBeInTheDocument()
    expect(within(filaArroz).getByText('Disponible')).toBeInTheDocument()
    expect(within(filaArroz).queryByText('Bajo stock')).not.toBeInTheDocument()
    // 3 de existencia con mínimo 3: cantidad menor o igual al mínimo.
    expect(within(filaJugo).getByText('Bajo stock')).toBeInTheDocument()
  })

  it('muestra un mensaje cuando todavía no hay productos', async () => {
    await abrirProductos()

    expect(await screen.findByText(/Todavía no tienes productos/)).toBeInTheDocument()
  })

  it('busca por nombre o código y filtra por categoría', async () => {
    const servidor = await abrirProductos({ productos: [ARROZ, JUGO], categorias: [GRANOS, BEBIDAS] })
    await screen.findByRole('row', { name: /Arroz Selecto/ })

    escribir('Buscar', 'jug')
    await waitFor(() => expect(screen.queryByRole('row', { name: /Arroz Selecto/ })).not.toBeInTheDocument())
    expect(screen.getByRole('row', { name: /Jugo de naranja/ })).toBeInTheDocument()
    expect(servidor.llamadas.some((l) => l.url === '/api/productos?buscar=jug')).toBe(true)

    escribir('Buscar', '')
    escribir('Categoría', '1')
    await waitFor(() => expect(screen.queryByRole('row', { name: /Jugo de naranja/ })).not.toBeInTheDocument())
    expect(screen.getByRole('row', { name: /Arroz Selecto/ })).toBeInTheDocument()
    expect(servidor.llamadas.some((l) => l.url === '/api/productos?categoriaId=1')).toBe(true)
  })

  it('crea un producto con su cantidad inicial y stock mínimo', async () => {
    const servidor = await abrirProductos({ categorias: [GRANOS] })
    await screen.findByText(/Todavía no tienes productos/)

    fireEvent.click(screen.getByRole('button', { name: 'Nuevo producto' }))
    const formulario = screen.getByRole('dialog', { name: 'Nuevo producto' })
    fireEvent.change(within(formulario).getByLabelText('Nombre'), { target: { value: '  Habichuelas ' } })
    fireEvent.change(within(formulario).getByLabelText('Código'), { target: { value: 'HAB-1' } })
    fireEvent.change(within(formulario).getByLabelText('Categoría'), { target: { value: '1' } })
    fireEvent.change(within(formulario).getByLabelText('Precio de venta'), { target: { value: '95.5' } })
    fireEvent.change(within(formulario).getByLabelText('Cantidad inicial'), { target: { value: '12' } })
    fireEvent.change(within(formulario).getByLabelText('Stock mínimo'), { target: { value: '4' } })
    fireEvent.click(within(formulario).getByRole('button', { name: 'Guardar' }))

    expect(await screen.findByRole('row', { name: /Habichuelas/ })).toBeInTheDocument()
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
    const peticion = servidor.llamadas.find((l) => l.metodo === 'POST' && l.url === '/api/productos')
    expect(peticion.cuerpo).toEqual({
      nombre: 'Habichuelas',
      codigo: 'HAB-1',
      categoriaId: 1,
      precioVenta: 95.5,
      costo: null,
      cantidadInicial: 12,
      stockMinimo: 4,
    })
  })

  it('valida el formulario sin llamar a la API', async () => {
    const servidor = await abrirProductos()
    await screen.findByText(/Todavía no tienes productos/)

    fireEvent.click(screen.getByRole('button', { name: 'Nuevo producto' }))
    escribir('Precio de venta', '-5')
    fireEvent.click(screen.getByRole('button', { name: 'Guardar' }))

    expect(await screen.findByText('Escribe el nombre del producto.')).toBeInTheDocument()
    expect(screen.getByText('Escribe un precio válido (0 o más).')).toBeInTheDocument()
    expect(servidor.llamadas.some((l) => l.metodo === 'POST')).toBe(false)
  })

  it('muestra un error claro cuando el código ya existe', async () => {
    await abrirProductos({ productos: [ARROZ], categorias: [GRANOS] })
    await screen.findByRole('row', { name: /Arroz Selecto/ })

    fireEvent.click(screen.getByRole('button', { name: 'Nuevo producto' }))
    escribir('Nombre', 'Otro arroz')
    escribir('Código', 'ARR-1')
    escribir('Precio de venta', '10')
    fireEvent.click(screen.getByRole('button', { name: 'Guardar' }))

    expect(await screen.findByText('Ya existe un producto con ese código en tu negocio.')).toBeInTheDocument()
    expect(screen.getByRole('dialog', { name: 'Nuevo producto' })).toBeInTheDocument()
  })

  it('edita un producto y ajusta su inventario', async () => {
    const servidor = await abrirProductos({ productos: [ARROZ], categorias: [GRANOS] })

    fireEvent.click(await screen.findByRole('button', { name: 'Editar Arroz Selecto' }))
    const formulario = screen.getByRole('dialog', { name: 'Editar producto' })
    expect(within(formulario).getByLabelText('Nombre')).toHaveValue('Arroz Selecto')
    fireEvent.change(within(formulario).getByLabelText('Precio de venta'), { target: { value: '175' } })
    fireEvent.change(within(formulario).getByLabelText('Cantidad en existencia'), { target: { value: '5' } })
    fireEvent.click(within(formulario).getByRole('button', { name: 'Guardar' }))

    const fila = await screen.findByRole('row', { name: /Arroz Selecto/ })
    await waitFor(() => expect(within(fila).getByText('Bajo stock')).toBeInTheDocument())
    expect(servidor.llamadas.find((l) => l.metodo === 'PUT' && l.url === '/api/productos/10').cuerpo.precioVenta).toBe(175)
    expect(servidor.llamadas.find((l) => l.url === '/api/productos/10/inventario').cuerpo).toEqual({
      cantidad: 5,
      stockMinimo: 5,
    })
  })

  it('pide confirmación antes de eliminar y permite cancelar', async () => {
    const servidor = await abrirProductos({ productos: [ARROZ] })

    fireEvent.click(await screen.findByRole('button', { name: 'Eliminar Arroz Selecto' }))
    const confirmacion = screen.getByRole('dialog', { name: 'Eliminar producto' })
    fireEvent.click(within(confirmacion).getByRole('button', { name: 'Cancelar' }))

    expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
    expect(servidor.llamadas.some((l) => l.metodo === 'DELETE')).toBe(false)

    fireEvent.click(screen.getByRole('button', { name: 'Eliminar Arroz Selecto' }))
    fireEvent.click(screen.getByRole('button', { name: 'Eliminar producto' }))

    await waitFor(() => expect(screen.queryByRole('row', { name: /Arroz Selecto/ })).not.toBeInTheDocument())
    expect(servidor.llamadas.some((l) => l.metodo === 'DELETE' && l.url === '/api/productos/10')).toBe(true)
  })

  it('el Escape cierra la ventana abierta', async () => {
    await abrirProductos()
    await screen.findByText(/Todavía no tienes productos/)

    fireEvent.click(screen.getByRole('button', { name: 'Nuevo producto' }))
    expect(screen.getByRole('dialog')).toBeInTheDocument()
    fireEvent.keyDown(document, { key: 'Escape' })

    expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
  })
})

describe('Categorías', () => {
  it('crea una categoría y avisa si el nombre se repite', async () => {
    const servidor = await abrirProductos({ categorias: [GRANOS] })
    await screen.findByText(/Todavía no tienes productos/)

    fireEvent.click(screen.getByRole('button', { name: 'Categorías' }))
    const ventana = screen.getByRole('dialog', { name: 'Categorías' })
    fireEvent.change(within(ventana).getByLabelText('Nueva categoría'), { target: { value: 'Lácteos' } })
    fireEvent.click(within(ventana).getByRole('button', { name: 'Agregar' }))

    expect(await within(ventana).findByText('Lácteos')).toBeInTheDocument()
    expect(servidor.categorias.map((c) => c.nombre)).toEqual(['Granos', 'Lácteos'])

    fireEvent.change(within(ventana).getByLabelText('Nueva categoría'), { target: { value: 'Granos' } })
    fireEvent.click(within(ventana).getByRole('button', { name: 'Agregar' }))
    expect(await within(ventana).findByRole('alert')).toHaveTextContent('Ya existe una categoría con ese nombre.')
  })

  it('renombra y elimina una categoría', async () => {
    const servidor = await abrirProductos({ productos: [ARROZ], categorias: [GRANOS] })
    await screen.findByRole('row', { name: /Arroz Selecto/ })
    vi.spyOn(window, 'confirm').mockReturnValue(true)

    fireEvent.click(screen.getByRole('button', { name: 'Categorías' }))
    const ventana = screen.getByRole('dialog', { name: 'Categorías' })
    fireEvent.click(within(ventana).getByRole('button', { name: 'Renombrar Granos' }))
    fireEvent.change(within(ventana).getByLabelText('Nombre de Granos'), { target: { value: 'Cereales' } })
    fireEvent.click(within(ventana).getByRole('button', { name: 'Guardar' }))

    expect(await within(ventana).findByText('Cereales')).toBeInTheDocument()

    fireEvent.click(within(ventana).getByRole('button', { name: 'Eliminar categoría Cereales' }))

    await waitFor(() => expect(servidor.categorias).toHaveLength(0))
    expect(await within(ventana).findByText('Todavía no tienes categorías.')).toBeInTheDocument()
    expect(window.confirm).toHaveBeenCalledOnce()
  })
})
