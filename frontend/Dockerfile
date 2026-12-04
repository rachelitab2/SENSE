
# Etapa 1: Construcción del frontend
FROM node:25-alpine AS build

WORKDIR /app

# Copiar archivos de dependencias
COPY package*.json ./

# Instalar dependencias
RUN npm ci

# Copiar el código fuente
COPY . .

# Generar compilación de producción
RUN npm run build

# Etapa 2: Servidor web
FROM nginx:stable-alpine AS production

# Copiar archivos compilados a Nginx
COPY --from=build /app/dist /usr/share/nginx/html

# Exponer el puerto HTTP
EXPOSE 80

# Iniciar Nginx
CMD ["nginx", "-g", "daemon off;"]
