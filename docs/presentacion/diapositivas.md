# Contenido de las diapositivas — SENSE

RFC: RFC-019 · Guion: [`docs/demo/guion.md`](../demo/guion.md)

Contenido de cada diapositiva, en el orden del guion.

| Archivo | Uso |
|---|---|
| [`SENSE-presentacion-final.pdf`](SENSE-presentacion-final.pdf) | La presentación (10 diapositivas, 16:9) |
| [`presentacion.html`](presentacion.html) | Fuente del PDF. Tras cambiar el texto, se vuelve a exportar con Microsoft Edge: |

```powershell
& "C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe" --headless --disable-gpu --no-pdf-header-footer --print-to-pdf="$PWD\SENSE-presentacion-final.pdf" "$PWD\presentacion.html"
```

(Ejecutar dentro de `docs/presentacion/`.)

## 1. Portada
- **SENSE**: gestión y análisis operativo para pequeños negocios
- Tomás · Rachel · Elian
- Versión presentada: `v1.0.0`

## 2. El problema
- Colmados, tiendas y pequeños comercios llevan ventas e inventario en cuadernos o en hojas de cálculo.
- No saben a tiempo qué productos se agotan ni cuánto venden por día.
- Las herramientas de gestión son caras o demasiado complejas para ellos.

## 3. La solución
- Una aplicación web para registrar productos, inventario y ventas.
- Importación desde CSV o Excel para empezar con los datos que ya tienen.
- Dashboard con alertas de bajo inventario.
- Un asistente que responde en español con los datos del propio negocio, sin enviarlos a servicios externos.

## 4. Arquitectura
- Diagrama: navegador → **frontend** (React + Nginx) → **backend** (ASP.NET Core, .NET 10) → **PostgreSQL 17**
- El backend arma el contexto del negocio y consulta al **AI Agent**, que usa **Ollama** con `qwen2.5:3b` en local.
- Cinco contenedores en Docker Compose; cada negocio solo ve sus datos (JWT y `negocio_id`).

## 5. Instalación con una versión
```
git clone https://github.com/rachelitab2/SENSE.git
git checkout v1.0.0
cp .env.example .env
docker compose up -d --build
```
- Guía completa: `docs/instalacion.md`.

## 6. Demostración
- (Diapositiva de transición: se cambia a la aplicación.)

## 7. Gestión de configuración: el proceso
- RFC → autorización en el Issue → rama `feature/SENSE-XX` → Pull Request con plantilla →
  CI en verde y revisión de otro integrante → merge en `develop` → CHANGELOG → etiqueta → Release.
- 19 RFC, 31 PR auditados, 88 ejecuciones del CI (datos del informe de SCM).

## 8. Gestión de configuración: versiones y líneas base
- Ramas `main`, `develop`, `feature/*`, `release/1.0.0`.
- Versiones: `v0.1.0` (BL-001) → `v0.2.0` → `v0.3.0` → `v1.0.0-rc.1` → `v1.0.0` (BL-002).
- `release.yml`: valida, construye las imágenes y publica el Release con las notas del CHANGELOG.
- Auditoría de trazabilidad con `scripts/auditoria-trazabilidad.sh`.

## 9. Lecciones aprendidas
- Escribir la RFC antes de implementar ordenó el trabajo; las retroactivas costaron más.
- El CI detectó errores reales pronto (un Compose vacío, un marcador de conflicto).
- Proteger `main` y `develop` habría evitado los commits sin PR.
- Probar con el modelo real encontró defectos que las pruebas simuladas no veían.

## 10. Gracias
- Repositorio: https://github.com/rachelitab2/SENSE
- Preguntas
