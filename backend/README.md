# Backend

API REST de SENSE con C# y ASP.NET Core (.NET 10). Es responsable de la lógica de negocio
y del acceso a PostgreSQL.

## Estructura

| Ruta | Contenido |
|---|---|
| `Sense.slnx` | Solución |
| `Sense.Api/Program.cs` | Arranque y registro de servicios |
| `Sense.Api/Controllers/` | Endpoints |
| `Sense.Api/DatabaseConnection.cs` | Origen de datos de PostgreSQL |

## Ejecutar

Requiere el SDK de .NET 10. Desde `backend/`:

```powershell
dotnet run --project Sense.Api --launch-profile http
```

| Endpoint | Respuesta |
|---|---|
| `GET http://localhost:5243/api/health` | `200` si la API responde |
| `GET http://localhost:5243/api/health/database` | `200` si PostgreSQL responde; `503` si no está configurado o disponible |

## Conexión a PostgreSQL

La cadena de conexión no se guarda en el repositorio. Antes de ejecutar, en PowerShell:

```powershell
$env:ConnectionStrings__Default = "Host=localhost;Port=5432;Database=sense;Username=<usuario>;Password=<contraseña>"
```
