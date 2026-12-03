# SENSE — Frontend

## 1. Descripción

Componente frontend de SENSE, desarrollado con React y Vite. Esta aplicación constituye la base de la interfaz de usuario de la plataforma.

Actualmente contiene la estructura inicial del proyecto y está preparada para su ejecución local y mediante Docker.

## 2. Tecnologías

- React 19
- Vite 8
- JavaScript
- ESLint
- Node.js
- Nginx
- Docker

## 3. Requisitos previos

Para trabajar localmente:

- Node.js
- npm

Para ejecutar la aplicación contenerizada:

- Docker Desktop
- Docker Engine activo

## 4. Instalación local

Desde la carpeta `frontend`, ejecutar:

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

Genera los archivos optimizados de producción en la carpeta `dist`.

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

1. Node.js instala las dependencias y compila la aplicación.
2. Nginx sirve los archivos generados en `dist`.

### Construir la imagen

Desde la carpeta `frontend`:

```bash
docker build -t sense-frontend:0.1.0 .
```

### Ejecutar el contenedor

```bash
docker run -d --name sense-frontend -p 8080:80 sense-frontend:0.1.0
```

### Acceder a la aplicación

http://localhost:8080

### Consultar el contenedor

```bash
docker ps
```

### Detener el contenedor

```bash
docker stop sense-frontend
```

### Eliminar el contenedor

```bash
docker rm sense-frontend
```

## 7. Archivos de Docker

- `Dockerfile`: define las etapas de construcción y ejecución.
- `.dockerignore`: excluye archivos innecesarios del contexto de construcción.

## 8. Trazabilidad

- RFC: RFC-002.
- Issue: SENSE-10.
- Rama de implementación: `feature/frontend-docker`.
- Pull Request: pendiente.

## 9. Estado actual

El proyecto base React se encuentra creado y se han realizado pruebas de compilación, validación estática y ejecución mediante Docker.

La interfaz actual corresponde a la plantilla inicial de React con Vite; el desarrollo funcional de las pantallas de SENSE se realizará posteriormente.
