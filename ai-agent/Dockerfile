# ETAPA 1: Compilación
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY Sense.AiAgent/ ./Sense.AiAgent/

WORKDIR /src/Sense.AiAgent

RUN dotnet restore

RUN dotnet publish -c Release -o /app/publish --no-restore


# ETAPA 2: Ejecución
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

RUN apt-get update && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_HTTP_PORTS=8080

EXPOSE 8080

ENTRYPOINT ["dotnet", "Sense.AiAgent.dll"]