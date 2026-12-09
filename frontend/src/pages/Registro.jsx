import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/authContext.js'
import { Campo } from '../components/Campo.jsx'
import { PantallaAcceso } from '../components/PantallaAcceso.jsx'

const VACIO = { nombreNegocio: '', nombre: '', email: '', password: '' }

// La API devuelve los errores por campo con el nombre en PascalCase.
const CAMPOS_API = {
  NombreNegocio: 'nombreNegocio',
  Nombre: 'nombre',
  Email: 'email',
  Password: 'password',
}

function validar(datos) {
  const errores = {}
  if (!datos.nombreNegocio.trim()) errores.nombreNegocio = 'Escribe el nombre del negocio.'
  if (!datos.nombre.trim()) errores.nombre = 'Escribe tu nombre.'
  if (!/^\S+@\S+\.\S+$/.test(datos.email.trim())) errores.email = 'Escribe un correo válido.'
  if (datos.password.length < 8) errores.password = 'Usa al menos 8 caracteres.'
  return errores
}

export function Registro() {
  const { registrar } = useAuth()
  const navegar = useNavigate()
  const [datos, setDatos] = useState(VACIO)
  const [errores, setErrores] = useState({})
  const [error, setError] = useState(null)
  const [enviando, setEnviando] = useState(false)

  const cambiar = (campo) => (evento) => {
    setDatos((anterior) => ({ ...anterior, [campo]: evento.target.value }))
    setErrores((anterior) => ({ ...anterior, [campo]: undefined }))
  }

  async function enviar(evento) {
    evento.preventDefault()
    setError(null)

    const encontrados = validar(datos)
    setErrores(encontrados)
    if (Object.keys(encontrados).length > 0) return

    setEnviando(true)
    try {
      await registrar({
        nombreNegocio: datos.nombreNegocio.trim(),
        nombre: datos.nombre.trim(),
        email: datos.email.trim(),
        password: datos.password,
      })
      navegar('/', { replace: true })
    } catch (e) {
      const porCampo = {}
      for (const [campo, mensajes] of Object.entries(e.errores ?? {})) {
        if (CAMPOS_API[campo]) porCampo[CAMPOS_API[campo]] = mensajes[0]
      }
      if (e.status === 409) porCampo.email = e.message
      setErrores(porCampo)
      if (Object.keys(porCampo).length === 0) setError(e.message)
      setEnviando(false)
    }
  }

  return (
    <PantallaAcceso
      titulo="Registra tu negocio"
      descripcion="Crea la cuenta de tu negocio. Serás su propietario."
      pie={
        <>
          ¿Ya tienes cuenta? <Link to="/login">Inicia sesión</Link>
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
          etiqueta="Nombre del negocio"
          autoComplete="organization"
          required
          value={datos.nombreNegocio}
          onChange={cambiar('nombreNegocio')}
          error={errores.nombreNegocio}
        />
        <Campo
          etiqueta="Tu nombre"
          autoComplete="name"
          required
          value={datos.nombre}
          onChange={cambiar('nombre')}
          error={errores.nombre}
        />
        <Campo
          etiqueta="Correo electrónico"
          type="email"
          autoComplete="email"
          required
          value={datos.email}
          onChange={cambiar('email')}
          error={errores.email}
        />
        <Campo
          etiqueta="Contraseña"
          type="password"
          autoComplete="new-password"
          required
          minLength={8}
          value={datos.password}
          onChange={cambiar('password')}
          error={errores.password}
          ayuda="Mínimo 8 caracteres."
        />
        <button type="submit" className="boton boton-principal" disabled={enviando}>
          {enviando ? 'Creando cuenta…' : 'Crear cuenta'}
        </button>
      </form>
    </PantallaAcceso>
  )
}
