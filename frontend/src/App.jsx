import { Route, Routes } from 'react-router-dom'
import './App.css'
import { Layout } from './components/Layout.jsx'
import { RutaProtegida, SoloInvitados } from './components/RutaProtegida.jsx'
import { EnConstruccion } from './pages/EnConstruccion.jsx'
import { Inicio } from './pages/Inicio.jsx'
import { Login } from './pages/Login.jsx'
import { NoEncontrada } from './pages/NoEncontrada.jsx'
import { Registro } from './pages/Registro.jsx'

function App() {
  return (
    <Routes>
      <Route element={<SoloInvitados />}>
        <Route path="/login" element={<Login />} />
        <Route path="/registro" element={<Registro />} />
      </Route>

      <Route element={<RutaProtegida />}>
        <Route element={<Layout />}>
          <Route index element={<Inicio />} />
          <Route
            path="productos"
            element={
              <EnConstruccion
                titulo="Productos"
                descripcion="Productos, categorías e inventario."
                rfc="RFC-011"
              />
            }
          />
          <Route
            path="ventas"
            element={
              <EnConstruccion
                titulo="Ventas"
                descripcion="Registro e historial de ventas."
                rfc="RFC-012"
              />
            }
          />
          <Route
            path="importar"
            element={
              <EnConstruccion
                titulo="Importar"
                descripcion="Importación de datos desde CSV y Excel."
                rfc="RFC-014"
              />
            }
          />
          <Route
            path="asistente"
            element={
              <EnConstruccion
                titulo="Asistente"
                descripcion="Consultas sobre tu negocio con inteligencia artificial."
                rfc="RFC-015"
              />
            }
          />
        </Route>
      </Route>

      <Route path="*" element={<NoEncontrada />} />
    </Routes>
  )
}

export default App
