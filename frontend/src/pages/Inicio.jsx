import { Link } from 'react-router-dom'
import { useAuth } from '../auth/authContext.js'
import { IconoAsistente, IconoImportar, IconoProductos, IconoVentas } from '../components/Iconos.jsx'

const MODULOS = [
  {
    ruta: '/productos',
    titulo: 'Productos',
    texto: 'Registra tus productos, categorías y existencias.',
    Icono: IconoProductos,
  },
  {
    ruta: '/ventas',
    titulo: 'Ventas',
    texto: 'Registra cada venta y consulta su historial.',
    Icono: IconoVentas,
  },
  {
    ruta: '/importar',
    titulo: 'Importar',
    texto: 'Carga tus datos desde archivos CSV o Excel.',
    Icono: IconoImportar,
  },
  {
    ruta: '/asistente',
    titulo: 'Asistente',
    texto: 'Pregunta sobre tu negocio en lenguaje natural.',
    Icono: IconoAsistente,
  },
]

/** Dashboard inicial. Los indicadores reales llegan con RFC-013. */
export function Inicio() {
  const { usuario } = useAuth()
  const nombre = usuario.nombre.split(' ')[0]

  return (
    <>
      <header className="pagina-cabecera">
        <h1>Hola, {nombre}</h1>
        <p>Este es el resumen de {usuario.negocio.nombre}.</p>
      </header>

      <div className="ticks"></div>

      <section className="modulos" aria-label="Módulos">
        {MODULOS.map(({ ruta, titulo, texto, Icono }) => (
          <Link key={ruta} to={ruta} className="modulo">
            <Icono />
            <h2>{titulo}</h2>
            <p>{texto}</p>
          </Link>
        ))}
      </section>

      <div className="ticks"></div>

      <section className="pagina-nota">
        <p>
          Los indicadores del negocio aparecerán aquí cuando registres productos y ventas.
        </p>
      </section>
    </>
  )
}
