# SENSE — AI Agent

Servicio independiente en ASP.NET Core (.NET 10, Minimal API) encargado de consultar al modelo de lenguaje local en Ollama a partir del contexto enviado por el backend (RFC-015).

## Requisitos

- .NET 10 SDK (para desarrollo/pruebas locales)
- Docker y Docker Compose
- Modelo `qwen2.5:3b` descargado en Ollama

## Estado de la integración

Integrado con el resto de SENSE (RFC-015). El backend recibe la pregunta en `POST /api/asistente/consultas`,
arma el contexto con los datos del negocio del token y llama a este servicio en `AiAgent__BaseUrl`
(`http://ai-agent:8080` en `docker-compose.yml`). La pantalla **Asistente** del frontend usa ese endpoint.
Este servicio nunca accede a la base de datos.
El diseño está en [`docs/arquitectura.md`](../docs/arquitectura.md) y en el RFC-015.

## Configuración

Variables de entorno principales (definidas en `.env` / `docker-compose.yml` y `appsettings.json`):

| Variable | Descripción | Valor predeterminado |
|---|---|---|
| `Ollama__BaseUrl` | URL base del servicio Ollama | `http://ollama:11434` |
| `Ollama__Model` | Modelo de Ollama a utilizar | `qwen2.5:3b` |
| `Ollama__TimeoutSegundos` | Tiempo límite de consulta (segundos) | `120` |

## Endpoints

- `GET /health`: devuelve `{ "status": "healthy" }` para el `healthcheck` de Docker.
- `POST /api/consultas`: recibe `{ "pregunta": "...", "contexto": "..." }` y devuelve `{ "respuesta": "..." }` en español usando exclusivamente el contexto proporcionado.

## Ejecución con Docker Compose

```bash
# Levantar todos los servicios (incluye ai-agent por defecto)
docker compose up -d --build

# Descargar el modelo en Ollama (una vez)
docker compose exec ollama ollama pull qwen2.5:3b
```

El servicio queda disponible en `http://localhost:5001`.

## Pruebas automatizadas

Las pruebas unitarias (`Sense.AiAgent.Tests`) utilizan un `HttpMessageHandler` falso para simular Ollama sin requerir el modelo real en CI:

```bash
dotnet test ai-agent/Sense.AiAgent.slnx --configuration Release --verbosity normal
```
