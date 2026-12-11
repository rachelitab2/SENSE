
# Etapa 1: Construcción del frontend
FROM node:24-alpine AS build

WORKDIR /app

# Copiar archivos de dependencias
COPY package*.json ./

# Instalar dependencias reproduciblemente
RUN npm ci

# Copiar código fuente
COPY . .

# Generar compilación de producción
RUN npm run build

# Etapa 2: Servidor web
FROM nginx:stable-alpine AS production

# Configuración personalizada de Nginx
COPY nginx.conf /etc/nginx/conf.d/default.conf

# Copiar archivos compilados
COPY --from=build /app/dist /usr/share/nginx/html

EXPOSE 80

CMD ["nginx", "-g", "daemon off;"]
