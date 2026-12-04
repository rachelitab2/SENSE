# Arquitectura del sistema SENSE

## 1. Descripción general

SENSE utilizará una arquitectura organizada en componentes independientes, con el propósito de separar la interfaz de usuario, la lógica de negocio, el procesamiento de consultas mediante inteligencia artificial y el almacenamiento de información.

La comunicación entre los componentes se realizará mediante servicios y API.

## 2. Arquitectura propuesta

El sistema estará compuesto por cuatro componentes principales:

### 2.1 Frontend

**Tecnologías:** React, JavaScript y CSS.

Será la interfaz web mediante la cual los usuarios podrán interactuar con SENSE.

Responsabilidades:
- Presentar el dashboard.
- Permitir la gestión de productos e inventario.
- Mostrar información de ventas.
- Facilitar la incorporación de datos.
- Proporcionar la interfaz del asistente inteligente.

### 2.2 Backend

**Tecnología:** C# con ASP.NET Core Web API.

Será responsable de la lógica principal del sistema y de gestionar las solicitudes realizadas desde el frontend.

Responsabilidades:
- Gestionar usuarios y negocios.
- Procesar operaciones comerciales.
- Administrar productos, inventario y ventas.
- Validar y almacenar información.
- Comunicarse con la base de datos.
- Gestionar la comunicación con el servicio de inteligencia artificial.

### 2.3 Servicio de inteligencia artificial

**Tecnologías previstas:** C#, ASP.NET Core, Ollama y DeepSeek.

Este componente gestionará las consultas realizadas por los usuarios al asistente inteligente.

Responsabilidades:
- Recibir las preguntas de los usuarios.
- Obtener información relevante del negocio.
- Utilizar el modelo de inteligencia artificial configurado.
- Generar respuestas basadas en la información disponible.
- Devolver las respuestas al backend.

Las respuestas deberán basarse en los datos disponibles y autorizados del negocio, evitando presentar información no respaldada por las fuentes consultadas.

### 2.4 Base de datos

**Tecnología:** PostgreSQL.

Será responsable del almacenamiento persistente de la información del sistema.

Se contempla almacenar:
- Usuarios y negocios.
- Productos y categorías.
- Inventario y existencias.
- Ventas y transacciones.
- Gastos y otros registros operativos.
- Información necesaria para mantener el historial de operaciones.

## 3. Comunicación entre componentes

El flujo general de comunicación será:

1. El usuario interactúa con el frontend.
2. El frontend envía solicitudes al backend mediante API.
3. El backend valida las solicitudes y ejecuta la lógica correspondiente.
4. Cuando se requiere información, el backend consulta PostgreSQL.
5. Cuando el usuario realiza una consulta al asistente, el backend se comunica con el servicio de inteligencia artificial.
6. El servicio de IA utiliza el contexto autorizado del negocio y procesa la consulta.
7. La respuesta regresa al frontend para mostrarse al usuario.

## 4. Incorporación de información

SENSE contempla dos mecanismos iniciales para incorporar información:

- **Registro manual:** el usuario introduce directamente los datos de su negocio.
- **Importación de archivos:** el usuario podrá cargar archivos CSV o Excel.

Antes de guardar la información importada, el sistema deberá validar su estructura, los campos requeridos y los tipos de datos.

La información registrada servirá como fuente para las funcionalidades de gestión y las consultas del asistente inteligente.

## 5. Contenedorización

Se utilizará Docker y Docker Compose para organizar los componentes del sistema en contenedores independientes.

Contenedores previstos:

| Contenedor | Responsabilidad |
|---|---|
| frontend | Interfaz web de SENSE |
| backend | API y lógica de negocio |
| ai-agent | Procesamiento de consultas de IA |
| database | Almacenamiento PostgreSQL |

## 6. Consideraciones de seguridad

- Validar los datos recibidos desde el frontend.
- Proteger las operaciones mediante autenticación y autorización.
- Restringir el acceso a la información de cada negocio.
- Evitar exponer credenciales y claves de servicios.
- Utilizar variables de entorno para la configuración.
- Controlar los permisos de acceso a la información utilizada por el asistente inteligente.

## 7. Gestión de configuración

La arquitectura y sus cambios estarán sujetos a las prácticas de Gestión de Configuración de Software (SCM).

Se utilizarán:
- Git y GitHub para el control de versiones.
- Ramas para organizar el desarrollo.
- Issues para registrar y asignar tareas.
- Pull Requests para revisar e integrar cambios.
- RFC para documentar solicitudes de cambio.
- GitHub Actions para automatizar validaciones.

## 8. Estado de la arquitectura

Esta arquitectura representa la propuesta inicial del sistema. Podrá evolucionar durante el desarrollo mediante cambios documentados y revisados por el equipo.
