# Alcance del MVP — SENSE

## 1. Propósito

Definir las funcionalidades y los límites de la primera versión funcional de SENSE (Producto Mínimo Viable o MVP).

El objetivo es desarrollar una versión inicial que permita centralizar información de pequeños negocios, gestionar operaciones básicas y realizar consultas mediante un asistente inteligente.

## 2. Usuarios objetivo

Propietarios o responsables de pequeños negocios que necesitan organizar su información comercial y consultar datos relevantes para apoyar sus decisiones.

## 3. Funcionalidades incluidas

### 3.1 Gestión de usuarios y negocios
- Registro e inicio de sesión.
- Asociación de usuarios con un negocio.
- Acceso a la información correspondiente al negocio autorizado.

### 3.2 Dashboard
- Visualización de indicadores generales.
- Resumen de ventas.
- Información básica del inventario.
- Alertas de productos con existencias bajas.

### 3.3 Gestión de productos e inventario
- Registrar, consultar, modificar y eliminar productos.
- Organizar productos por categorías.
- Registrar precios y cantidades disponibles.
- Establecer niveles mínimos de existencias.

### 3.4 Gestión de ventas
- Registrar ventas.
- Consultar el historial de transacciones.
- Visualizar información básica sobre las ventas realizadas.

### 3.5 Incorporación de datos
- Registrar información manualmente.
- Importar archivos CSV y Excel.
- Validar los archivos antes de guardar sus datos.
- Mostrar errores de importación para facilitar su corrección.

### 3.6 Asistente inteligente
- Recibir preguntas relacionadas con el negocio.
- Consultar información disponible y autorizada.
- Generar respuestas utilizando el modelo de IA configurado.
- Proporcionar información basada en los datos existentes.

### 3.7 Reportes y alertas
- Mostrar indicadores básicos de actividad comercial.
- Identificar productos con bajo inventario.
- Presentar resúmenes de información disponible.

## 4. Funcionalidades fuera del MVP

Las siguientes funcionalidades no forman parte de la primera versión:

- Integraciones automáticas con sistemas externos de ventas o puntos de venta.
- Aplicación móvil.
- Predicción avanzada de demanda.
- Facturación electrónica.
- Integraciones bancarias.
- Gestión avanzada de múltiples sucursales.
- Sistema avanzado de búsqueda semántica y recuperación documental.

Estas funcionalidades podrán evaluarse en futuras versiones.

## 5. Requisitos técnicos

El MVP utilizará las siguientes tecnologías:

| Componente | Tecnología |
|---|---|
| Interfaz | React, JavaScript y CSS |
| Backend | C# y ASP.NET Core |
| Base de datos | PostgreSQL |
| Inteligencia artificial | Ollama y DeepSeek |
| Contenedores | Docker y Docker Compose |
| Control de versiones | Git y GitHub |
| Integración continua | GitHub Actions |

## 6. Criterios iniciales de aceptación

Se considerará que el MVP cumple su propósito cuando:

- El usuario pueda acceder a la plataforma.
- Se puedan registrar y consultar productos.
- Se puedan registrar ventas.
- Se pueda incorporar información mediante los mecanismos previstos.
- El dashboard muestre información registrada.
- El asistente pueda responder consultas utilizando información disponible del negocio.
- Los componentes principales puedan ejecutarse mediante Docker Compose.

## 7. Restricciones

- El desarrollo se realizará de forma incremental.
- Las funcionalidades deberán ajustarse al alcance acordado por el equipo.
- Los cambios que afecten el alcance deberán documentarse y revisarse.
- La información de cada negocio deberá mantenerse separada y protegida.

## 8. Estado del documento

Documento inicial de alcance del MVP. Su contenido podrá modificarse mediante el proceso de gestión de cambios del proyecto.
