import { useRef, useState } from 'react'
import { api } from '../api.js'
import './Asistente.css'

const SUGERIDAS = [
  '¿Cómo van mis ventas hoy?',
  '¿Qué productos tienen poco inventario?',
  '¿Cuáles son mis productos más vendidos?',
]

function Burbuja({ mensaje }) {
  return (
    <li className={`asistente-mensaje asistente-${mensaje.rol}`}>
      <span className="asistente-rol">
        {mensaje.rol === 'usuario' ? 'Tú' : 'SENSE'}
      </span>
      <p className={mensaje.error ? 'asistente-error' : undefined}>{mensaje.texto}</p>
    </li>
  )
}

/** Asistente de IA del negocio (RFC-015). Historial en memoria, sin persistencia. */
export function Asistente() {
  const [mensajes, setMensajes] = useState([])
  const [entrada, setEntrada] = useState('')
  const [enviando, setEnviando] = useState(false)
  const fin = useRef(null)

  async function enviar(pregunta) {
    const texto = pregunta.trim()
    if (!texto || enviando) return

    setMensajes((prev) => [...prev, { rol: 'usuario', texto }])
    setEntrada('')
    setEnviando(true)

    try {
      const { respuesta } = await api('/api/asistente/consultas', {
        metodo: 'POST',
        cuerpo: { pregunta: texto },
      })
      setMensajes((prev) => [...prev, { rol: 'asistente', texto: respuesta }])
    } catch (e) {
      setMensajes((prev) => [
        ...prev,
        { rol: 'asistente', texto: e.message, error: true },
      ])
    } finally {
      setEnviando(false)
      requestAnimationFrame(() => fin.current?.scrollIntoView?.({ block: 'end' }))
    }
  }

  return (
    <>
      <header className="pagina-cabecera">
        <h1>Asistente</h1>
        <p>Pregunta sobre tu negocio en lenguaje natural.</p>
      </header>

      <section className="asistente" aria-label="Conversación con el asistente">
        {mensajes.length === 0 && (
          <div className="asistente-vacio">
            <p>Respondo usando los datos de tu negocio: ventas, productos e inventario.</p>
            <div className="asistente-sugeridas">
              {SUGERIDAS.map((sugerida) => (
                <button
                  key={sugerida}
                  type="button"
                  className="boton boton-suave"
                  onClick={() => enviar(sugerida)}
                >
                  {sugerida}
                </button>
              ))}
            </div>
          </div>
        )}

        <ol className="asistente-mensajes">
          {mensajes.map((mensaje, indice) => (
            <Burbuja key={indice} mensaje={mensaje} />
          ))}
          {enviando && (
            <li className="asistente-mensaje asistente-asistente" aria-live="polite">
              <span className="asistente-rol">SENSE</span>
              <p className="asistente-pensando">Pensando…</p>
            </li>
          )}
        </ol>
        <div ref={fin} />

        <form
          className="asistente-formulario"
          onSubmit={(e) => {
            e.preventDefault()
            enviar(entrada)
          }}
        >
          <label className="solo-lectores" htmlFor="asistente-pregunta">
            Tu pregunta
          </label>
          <input
            id="asistente-pregunta"
            className="asistente-entrada"
            type="text"
            value={entrada}
            onChange={(e) => setEntrada(e.target.value)}
            placeholder="Escribe tu pregunta…"
            maxLength={1000}
            disabled={enviando}
          />
          <button
            type="submit"
            className="boton boton-principal"
            disabled={enviando || !entrada.trim()}
          >
            Preguntar
          </button>
        </form>
      </section>
    </>
  )
}
