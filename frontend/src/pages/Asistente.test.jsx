import '@testing-library/jest-dom/vitest'
import { cleanup, fireEvent, screen, waitFor } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { renderizarApp, respuestaJson, simularApi, USUARIO } from '../test/utilidades.jsx'

function servidorFalso(respuestaConsulta) {
  const llamadas = []
  const fetchSimulado = simularApi({
    'GET /api/auth/yo': () => respuestaJson(200, USUARIO),
    'POST /api/asistente/consultas': (opciones) => {
      llamadas.push(JSON.parse(opciones.body))
      return respuestaConsulta(opciones)
    },
  })
  return { fetchSimulado, llamadas }
}

async function abrirAsistente() {
  renderizarApp('/asistente')
  await screen.findByRole('heading', { name: 'Asistente' })
}

beforeEach(() => localStorage.setItem('sense.token', 'token-valido'))

afterEach(() => {
  cleanup()
  localStorage.clear()
  vi.unstubAllGlobals()
})

describe('Asistente (RFC-015)', () => {
  it('muestra las preguntas sugeridas y permite enviar una', async () => {
    const { llamadas } = servidorFalso(() =>
      respuestaJson(200, { respuesta: 'Hoy llevas RD$150.00 en ventas.' }))
    await abrirAsistente()

    fireEvent.click(screen.getByRole('button', { name: '¿Cómo van mis ventas hoy?' }))

    await screen.findByText('Hoy llevas RD$150.00 en ventas.')
    expect(llamadas).toHaveLength(1)
    expect(llamadas[0].pregunta).toBe('¿Cómo van mis ventas hoy?')
    // La pregunta del usuario también aparece en la conversación.
    expect(screen.getByText('¿Cómo van mis ventas hoy?')).toBeInTheDocument()
  })

  it('permite escribir una pregunta propia', async () => {
    const { llamadas } = servidorFalso(() =>
      respuestaJson(200, { respuesta: 'No tengo esa información.' }))
    await abrirAsistente()

    fireEvent.change(screen.getByLabelText('Tu pregunta'), {
      target: { value: '¿Cuánto vendí en diciembre?' },
    })
    fireEvent.click(screen.getByRole('button', { name: 'Preguntar' }))

    await screen.findByText('No tengo esa información.')
    expect(llamadas[0].pregunta).toBe('¿Cuánto vendí en diciembre?')
  })

  it('muestra el error del API como mensaje del asistente', async () => {
    servidorFalso(() =>
      respuestaJson(503, { title: 'Servicio no disponible', detail: 'El asistente de IA no está disponible.' }))
    await abrirAsistente()

    fireEvent.click(screen.getByRole('button', { name: '¿Qué productos tienen poco inventario?' }))

    await screen.findByText(/no está disponible/i)
    // El indicador de "pensando" desaparece tras la respuesta.
    await waitFor(() =>
      expect(screen.queryByText('Pensando…')).not.toBeInTheDocument())
  })
})
