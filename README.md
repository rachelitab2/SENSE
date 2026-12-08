# SENSE

[![CI](https://github.com/rachelitab2/SENSE/actions/workflows/ci.yml/badge.svg?branch=develop)](https://github.com/rachelitab2/SENSE/actions/workflows/ci.yml?query=branch%3Adevelop)

### Plataforma inteligente de gestión y análisis operativo para pequeños negocios

## Descripción

SENSE es una plataforma orientada a pequeños negocios que busca centralizar su información comercial, facilitar la gestión de sus operaciones y ofrecer análisis mediante inteligencia artificial.

El proyecto pretende ayudar a los propietarios a comprender mejor el comportamiento de sus negocios a partir de información como ventas, inventario, productos y gastos.

## Objetivo

Desarrollar una solución que permita organizar la información de los pequeños negocios y facilitar la toma de decisiones mediante herramientas de gestión y asistencia inteligente.

## Funcionalidades previstas

- **Dashboard:** resumen de indicadores y actividad del negocio.
- **Gestión de inventario:** administración de productos, existencias y precios.
- **Gestión de ventas:** registro e historial de transacciones.
- **Centro de datos:** incorporación de información mediante archivos CSV/Excel y registro manual.
- **Asistente inteligente:** consultas sobre la información del negocio.
- **Reportes y alertas:** identificación de situaciones relevantes, como productos con bajo inventario.

## Tecnologías seleccionadas

| Área | Tecnología |
|---|---|
| Frontend | React, JavaScript y CSS |
| Backend | C# y ASP.NET Core |
| Base de datos | PostgreSQL |
| Inteligencia artificial | Ollama + DeepSeek |
| Contenedores | Docker y Docker Compose |
| Control de versiones | Git y GitHub |
| Integración continua | GitHub Actions |

## Arquitectura general

SENSE estará organizado en componentes independientes:

- `frontend`: interfaz web.
- `backend`: API y lógica de negocio.
- `ai-agent`: gestión de consultas y comunicación con el modelo de IA.
- `database`: almacenamiento de información en PostgreSQL.

## Gestión de configuración de software (SCM)

El proyecto aplicará prácticas de SCM durante su desarrollo:

- Control de versiones mediante Git y GitHub.
- Organización del trabajo mediante ramas.
- Registro y seguimiento de tareas con GitHub Issues.
- Revisión e integración de cambios mediante Pull Requests.
- Documentación de solicitudes de cambio (RFC).
- Automatización de validaciones mediante GitHub Actions.

## Equipo de desarrollo

Proyecto académico desarrollado en equipo para la asignatura Gestión de Configuración de Software.

## Estado del proyecto

**Fase inicial:** configuración del repositorio, organización del equipo, documentación de arquitectura y preparación del entorno de desarrollo.
