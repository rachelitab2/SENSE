# SENSE — Frontend

## 1. Descripción

Componente frontend de SENSE, desarrollado con React y Vite. Constituye la base de la interfaz de usuario de la plataforma.

Actualmente contiene la estructura inicial del proyecto y está preparado para su ejecución local y mediante Docker.

## 2. Tecnologías

- React 19
- Vite 8
- JavaScript
- ESLint
- Node.js 24
- Nginx
- Docker

## 3. Requisitos previos

Para trabajar localmente:

- Node.js 24
- npm

Para ejecutar la aplicación contenerizada:

- Docker Desktop
- Docker Engine activo

## 4. Instalación local

Desde la carpeta `frontend`:

```bash
npm install
```

## 5. Comandos disponibles

### Desarrollo

```bash
npm run dev
```

Inicia el servidor de desarrollo de Vite.

### Compilación

```bash
npm run build
```

Genera los archivos optimizados de producción en `dist`.

### Validación estática

```bash
npm run lint
```

Ejecuta ESLint sobre el proyecto.

### Vista previa

```bash
npm run preview
```

Permite visualizar localmente la compilación de producción.

## 6. Contenerización con Docker

El frontend utiliza una construcción multi-stage:

1. Node.js instala las dependencias mediante `npm ci` y compila la aplicación.
2. Nginx sirve los archivos generados en `dist`.
3. Nginx utiliza una configuración personalizada para las rutas de React y la comunicación con el backend mediante `/api/`.

### Construir la imagen

Desde la raíz del repositorio:

```bash
docker build -t sense-frontend:0.2.1 ./frontend
```

### Ejecutar el contenedor

```bash
docker run -d --name sense-frontend-test -p 8081:80 sense-frontend:0.2.1
```

### Acceder a la aplicación

http://localhost:8081

### Consultar el contenedor

```bash
docker ps
```

### Consultar los registros

```bash
docker logs sense-frontend-test
```

### Detener el contenedor

```bash
docker stop sense-frontend-test
```

### Eliminar el contenedor

```bash
docker rm sense-frontend-test
```

## 7. Archivos de Docker

- `Dockerfile`: define las etapas de construcción y ejecución de la imagen.
- `nginx.conf`: configura el servidor Nginx, las rutas de React y el proxy de solicitudes `/api/`.
- `.dockerignore`: excluye archivos innecesarios y variables de entorno del contexto de construcción.

## 8. Trazabilidad

- RFC relacionado: RFC-006.
- Issue: SENSE-10.
- Rama de implementación: `feature/frontend-nginx-rfc006`.
- Pull Request: pendiente.

## 9. Estado actual

El proyecto base de React se encuentra creado. Se han realizado pruebas de compilación, validación estática y ejecución mediante Docker.

La imagen de producción `sense-frontend:0.2.1` fue probada mediante un contenedor independiente, verificando el funcionamiento de Nginx y la entrega de la aplicación.

La interfaz actual corresponde a la plantilla inicial de React con Vite. El desarrollo funcional de las pantallas de SENSE se realizará posteriormente.
