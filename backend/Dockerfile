# =============================================================================
# SENSE — Imagen del backend (API REST ASP.NET Core, .NET 10)
# Issue: SENSE-11 (#13) · RFC: RFC-006
#
# Construcción (desde la raíz del repositorio):
#   docker compose build backend
# o directamente:
#   docker build -t sense/backend:dev ./backend
# =============================================================================

# --- Etapa 1: compilación con el SDK ------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Primero solo el proyecto, para que la restauración quede en caché mientras
# no cambien las dependencias.
COPY Sense.Api/Sense.Api.csproj Sense.Api/
RUN dotnet restore Sense.Api/Sense.Api.csproj

# Después el resto del código y la publicación en modo Release.
COPY . .
RUN dotnet publish Sense.Api/Sense.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    -p:UseAppHost=false

# --- Etapa 2: ejecución con el runtime de ASP.NET Core --------------------------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

# curl solo se usa para el healthcheck de Docker Compose (/api/health).
RUN apt-get update \
    && apt-get install --yes --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app
COPY --from=build /app/publish .

# La imagen escucha en 8080 (ASPNETCORE_HTTP_PORTS) y se ejecuta con el usuario
# sin privilegios "app" que trae la imagen base.
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID

# La cadena de conexión NO va en la imagen: llega en tiempo de ejecución con la
# variable ConnectionStrings__Default (ver docker-compose.yml y .env.example).
ENTRYPOINT ["dotnet", "Sense.Api.dll"]
