import { useState } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/authContext.js'
import { Campo } from '../components/Campo.jsx'
import { PantallaAcceso } from '../components/PantallaAcceso.jsx'

export function Login() {
  const { iniciarSesion } = useAuth()
  const navegar = useNavigate()
  const ubicacion = useLocation()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState(null)
  const [enviando, setEnviando] = useState(false)

  async function enviar(evento) {
    evento.preventDefault()
    setError(null)
    setEnviando(true)
    try {
      await iniciarSesion(email.trim(), password)
      navegar(ubicacion.state?.desde ?? '/', { replace: true })
    } catch (e) {
      setError(e.message)
      setEnviando(false)
    }
  }

  return (
    <PantallaAcceso
      titulo="Inicia sesión"
      descripcion="Consulta la información de tu negocio."
      pie={
        <>
          ¿Todavía no tienes cuenta? <Link to="/registro">Registra tu negocio</Link>
        </>
      }
    >
      <form className="formulario" onSubmit={enviar} noValidate>
        {error && (
          <p className="alerta" role="alert">
            {error}
          </p>
        )}
        <Campo
          etiqueta="Correo electrónico"
          type="email"
          autoComplete="email"
          required
          value={email}
          onChange={(e) => setEmail(e.target.value)}
        />
        <Campo
          etiqueta="Contraseña"
          type="password"
          autoComplete="current-password"
          required
          value={password}
          onChange={(e) => setPassword(e.target.value)}
        />
        <button type="submit" className="boton boton-principal" disabled={enviando}>
          {enviando ? 'Entrando…' : 'Entrar'}
        </button>
      </form>
    </PantallaAcceso>
  )
}
