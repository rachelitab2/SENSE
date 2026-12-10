# Arquitectura del sistema SENSE

RFC-016 · Estado a diciembre de 2026 (versión 0.2.0 publicada; la 1.0.0 está en preparación).

## 1. Descripción general

SENSE se organiza en componentes independientes que se comunican por HTTP: una interfaz web, una API con la
lógica de negocio, un servicio que consulta a un modelo de lenguaje local y una base de datos. Todo se ejecuta
con Docker Compose.

Cada negocio ve únicamente su información: el backend toma el negocio del token del usuario y filtra con él
todas las consultas.

## 2. Componentes

| Componente | Carpeta | Tecnología | Responsabilidad |
|---|---|---|---|
| Frontend | [`frontend/`](../frontend/README.MD) | React 19, Vite 8, React Router 7; Nginx en el contenedor | Interfaz web. Sirve la aplicación y reenvía `/api/` al backend |
| Backend | [`backend/`](../backend/README.md) | C#, ASP.NET Core Web API (.NET 10), Dapper y Npgsql | Autenticación, productos, inventario, ventas, importación, dashboard, reportes y alertas |
| AI Agent | [`ai-agent/`](../ai-agent/README.md) | C#, ASP.NET Core Minimal API (.NET 10) | Recibe una pregunta con su contexto y consulta al modelo |
| Ollama | imagen `ollama/ollama` | Ollama con el modelo `qwen2.5:3b` | Ejecuta el modelo de lenguaje de forma local |
| Base de datos | [`database/`](../database/README.md) | PostgreSQL 17 | Almacenamiento persistente. Esquema en [`modelo-datos.md`](modelo-datos.md) |

### Estado de cada módulo funcional

| Módulo | Backend | Frontend |
|---|---|---|
| Cuentas y negocios (RFC-010) | Integrado | Integrado |
| Productos, categorías e inventario (RFC-011) | Integrado | Integrado |
| Ventas (RFC-012) | Integrado | Integrado |
| Importación CSV y Excel (RFC-014) | Integrado | Integrado |
| Dashboard, reportes y alertas (RFC-013) | Integrado | Integrado (falta el contador de alertas junto al menú) |
| Asistente (RFC-015) | AI Agent y Ollama integrados; **falta el endpoint del backend** que arma el contexto | Pendiente: la opción del menú muestra «En construcción» |

El índice completo y actualizado de RFC está en [`RFC/README.md`](RFC/README.md).

## 3. Diagrama de contenedores

```mermaid
flowchart LR
    usuario([Usuario<br/>navegador]) -->|http://localhost:3000| frontend

    subgraph docker [Docker Compose · red sense-network]
        frontend["frontend<br/>Nginx + React"]
        backend["backend<br/>ASP.NET Core · :8080"]
        database[("database<br/>PostgreSQL 17")]
        aiagent["ai-agent<br/>ASP.NET Core · :8080"]
        ollama["ollama<br/>qwen2.5:3b"]

        frontend -->|"/api/ (proxy)"| backend
        backend -->|"Npgsql + Dapper"| database
        backend -.->|"AiAgent__BaseUrl<br/>(pendiente: RFC-015)"| aiagent
        aiagent -->|"POST /api/chat"| ollama
    end
```

La línea punteada es la parte que falta: la red y la variable `AiAgent__BaseUrl` ya están configuradas, pero el
backend todavía no tiene el endpoint que llama al AI Agent.

| Contenedor | Puerto en tu equipo | Variable | Volumen |
|---|---|---|---|
| `frontend` | 3000 | `FRONTEND_PORT` | — |
| `backend` | 5000 (interno 8080) | `BACKEND_PORT` | — |
| `ai-agent` | 5001 (solo `127.0.0.1`) | `AI_AGENT_PORT` | — |
| `ollama` | 11434 (solo `127.0.0.1`) | `OLLAMA_PORT` | `ollama-data` (modelos) |
| `database` | 5432 (solo `127.0.0.1`) | `POSTGRES_PORT` | `postgres-data` (datos) |

Todas las variables están en [`configuracion.md`](configuracion.md) y los detalles de Compose en
[`docker-compose.md`](docker-compose.md).

## 4. Flujos principales

### Una petición autenticada

```mermaid
sequenceDiagram
    actor U as Usuario
    participant F as Frontend (Nginx)
    participant B as Backend
    participant D as PostgreSQL

    U->>F: Acción en la pantalla
    F->>B: /api/... con Authorization: Bearer token
    B->>B: Valida el token y toma negocio_id y usuario del token
    B->>D: Consulta o transacción filtrada por negocio_id
    D-->>B: Datos
    B-->>F: JSON (o ProblemDetails si hay error)
    F-->>U: Pantalla actualizada
```

### Registrar una venta

La venta es una sola transacción: o se guarda todo o no se guarda nada.

```mermaid
sequenceDiagram
    participant F as Frontend
    participant B as Backend
    participant D as PostgreSQL

    F->>B: POST /api/ventas (productos y cantidades, sin precios)
    B->>D: BEGIN
    loop Por cada producto, en orden de id
        B->>D: UPDATE inventarios SET cantidad = cantidad - n WHERE cantidad >= n
        Note over B,D: Si no hay filas afectadas: stock insuficiente
    end
    B->>D: INSERT venta y detalle con el precio actual de la base de datos
    B->>D: COMMIT
    B-->>F: 201 con la venta (o 409 y ROLLBACK si algún producto no alcanza)
```

### Importar productos

```mermaid
flowchart LR
    archivo[/Archivo .csv o .xlsx/] --> lectura[Lectura<br/>CsvHelper / ClosedXML]
    lectura --> validacion{¿Errores<br/>en alguna fila?}
    validacion -->|Sí| rechazo[400 con fila, columna y mensaje<br/>No se guarda nada]
    validacion -->|No| modo{¿validar=true?}
    modo -->|Sí| resumen[200 con el resumen<br/>No se guarda nada]
    modo -->|No| guardar[Crea o actualiza por código<br/>en una transacción]
```

### Consulta al asistente (diseño)

Según [RFC-015](RFC/RFC-015-asistente-ia.md), el backend arma el contexto con los datos del negocio del token y
lo envía al AI Agent. El AI Agent **no** accede a la base de datos ni al backend:

```mermaid
sequenceDiagram
    actor U as Usuario
    participant F as Frontend
    participant B as Backend
    participant A as AI Agent
    participant O as Ollama

    U->>F: Pregunta
    F->>B: POST /api/asistente/consultas (con token)
    B->>B: Arma el contexto del negocio del token
    B->>A: POST /api/consultas { pregunta, contexto }
    A->>O: POST /api/chat (solo con ese contexto)
    O-->>A: Respuesta
    A-->>B: { respuesta } (sin el bloque <think>)
    B-->>F: Respuesta
    F-->>U: Se muestra en la conversación
```

El AI Agent y Ollama ya funcionan. El endpoint del backend y la pantalla son lo que falta.

## 5. Incorporación de información

SENSE ofrece dos mecanismos:

- **Registro manual:** el usuario crea productos y registra ventas desde las pantallas.
- **Importación de archivos:** carga de productos desde CSV o Excel, validada antes de guardar
  ([RFC-014](RFC/RFC-014-importacion-csv-excel.md)).

## 6. Decisiones de arquitectura

| Decisión | Motivo | RFC |
|---|---|---|
| Componentes separados que se comunican por HTTP | Cada uno se desarrolla, prueba y contenedoriza por su cuenta | [RFC-001](RFC/RFC-001-inicializacion-proyecto.md), [RFC-004](RFC/RFC-004-backend-api.md), [RFC-005](RFC/RFC-005-frontend-base-dockerfile.md) |
| Dapper con SQL propio, sin ORM | El esquema se define en SQL, las consultas son pocas y explícitas, y no hay migraciones que mantener | [RFC-010](RFC/RFC-010-autenticacion-usuarios-negocios.md) |
| Autenticación con JWT (HMAC-SHA256) | Sin estado en el servidor; el token lleva el usuario, su negocio y su rol | [RFC-010](RFC/RFC-010-autenticacion-usuarios-negocios.md) |
| El `negocio_id` sale siempre del token | Un usuario no puede pedir datos de otro negocio cambiando la URL o el cuerpo | [RFC-010](RFC/RFC-010-autenticacion-usuarios-negocios.md) |
| Claves foráneas compuestas `(negocio_id, id)` | La base de datos rechaza relaciones entre negocios distintos, como segunda barrera | [RFC-003](RFC/RFC-003-modelo-datos.md) |
| La venta toma el precio de la base de datos y descuenta con un `UPDATE` condicional dentro de una transacción | Evita precios manipulados, ventas a medias y stock negativo aun con ventas simultáneas | [RFC-012](RFC/RFC-012-ventas.md) |
| Importar valida todo el archivo antes de guardar y actualiza por código | Un error no deja datos a medias y reimportar no duplica | [RFC-014](RFC/RFC-014-importacion-csv-excel.md) |
| El backend arma el contexto del asistente; el AI Agent no accede a datos | La autorización queda en un solo lugar | [RFC-015](RFC/RFC-015-asistente-ia.md) |
| Modelo de lenguaje local con Ollama (`qwen2.5:3b`) | Los datos del negocio no salen del equipo | [RFC-015](RFC/RFC-015-asistente-ia.md) |
| Docker Compose con Nginx como proxy de `/api/` | Una sola dirección para el navegador y sin problemas de CORS | [RFC-006](RFC/RFC-006-contenedorizacion.md) |
| Pruebas del backend con PostgreSQL real (Testcontainers) | Las consultas, restricciones y transacciones se prueban de verdad, no con simulaciones | [RFC-008](RFC/RFC-008-pruebas-automatizadas.md) |
| Integración continua con GitHub Actions | Cada cambio se compila, se prueba y se valida antes de integrarse | [RFC-007](RFC/RFC-007-integracion-continua.md) |

## 7. Consideraciones de seguridad

- Todos los endpoints exigen token, salvo salud, registro, inicio de sesión y la plantilla de importación.
- Las contraseñas se guardan solo como hash (PBKDF2 de ASP.NET Core Identity). El inicio de sesión responde
  el mismo mensaje y tarda lo mismo con un correo inexistente que con una contraseña incorrecta.
- El aislamiento por negocio se aplica en cada consulta (`negocio_id` del token) y la base de datos lo refuerza.
- Los datos recibidos se validan en el servidor: rangos, largos, formato de archivos y límite de 5 MB.
- Las credenciales y secretos (`POSTGRES_PASSWORD`, `JWT_SECRET`) llegan por variables de entorno y nunca se
  versionan; Compose se niega a arrancar sin ellos.
- Los puertos del AI Agent, de Ollama y de la base de datos solo se publican en `127.0.0.1`: no son accesibles desde otros equipos de la red.

## 8. Gestión de configuración

La arquitectura y sus cambios están sujetos a las prácticas de Gestión de Configuración de Software (SCM):

- Git y GitHub para el control de versiones, con ramas `main`, `develop` y `feature/*`.
- Issues para registrar y asignar tareas.
- Pull Requests con revisión para integrar cambios.
- RFC para documentar cada solicitud de cambio.
- GitHub Actions para automatizar las validaciones.

Las reglas están en [`CONTRIBUTING.md`](../CONTRIBUTING.md).
