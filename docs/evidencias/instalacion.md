# Evidencia: prueba de instalación en limpio (RFC-016)

> **Estado: pendiente.** El RFC-016 exige que **un integrante distinto del autor de la guía** instale SENSE
> desde cero siguiendo solo [`docs/instalacion.md`](../instalacion.md). Quien haga la prueba debe completar
> esta nota y subirla al repositorio.

## Cómo hacer la prueba

1. Usa una carpeta nueva (no un clon que ya hayas usado) y, si puedes, un equipo donde nunca se haya
   levantado el proyecto: sin volúmenes de Docker de SENSE y sin archivo `.env`.
2. Sigue **solo** `docs/instalacion.md`, sin pedir ayuda a quien la escribió. Anota cada vez que algo no
   quede claro o falle.
3. Comprueba el resultado con la lista de abajo.
4. Si algo falló por culpa de la guía, corrígela o avisa para que se corrija, y anótalo aquí.

## Datos de la prueba

| Dato | Valor |
|---|---|
| Quién la hizo | |
| Fecha | |
| Equipo y sistema operativo | |
| Versión de Docker Desktop | |
| Commit probado (`git rev-parse --short HEAD`) | |
| Tiempo total, desde `git clone` hasta ver la aplicación | |
| Tiempo de la descarga del modelo de IA | |

## Lista de comprobación

| Paso | Resultado (Sí / No) | Notas |
|---|---|---|
| `git clone` y copiar `.env.example` a `.env` | | |
| `docker compose up -d --build` termina sin errores | | |
| `docker compose ps` muestra los servicios como `healthy` | | |
| Se descarga el modelo (`ollama pull qwen2.5:3b`) | | |
| http://localhost:3000 muestra la pantalla de inicio de sesión | | |
| Se puede registrar un negocio y entrar | | |
| Se crea un producto y se registra una venta | | |
| Se importa la plantilla CSV de `docs/plantillas/` | | |

## Problemas encontrados

| Problema | Cómo se resolvió | ¿Hay que corregir la guía? |
|---|---|---|
| | | |

## Conclusión

_Escribe aquí si la guía permitió instalar y ejecutar SENSE sin ayuda._
