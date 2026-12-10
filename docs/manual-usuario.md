# Manual de usuario de SENSE

RFC-016 · Guía corta para el dueño o el encargado de un pequeño negocio.

SENSE te ayuda a llevar tus productos, tu inventario y tus ventas en un solo lugar. Cada negocio ve
**solo su propia información**.

> Las capturas usan un negocio de ejemplo («Colmado Doña Rosa»). Si todavía no tienes la aplicación
> instalada, sigue primero [`instalacion.md`](instalacion.md).

## Contenido

1. [Crear tu cuenta y entrar](#1-crear-tu-cuenta-y-entrar)
2. [Recorrido por la aplicación](#2-recorrido-por-la-aplicación)
3. [Productos e inventario](#3-productos-e-inventario)
4. [Registrar una venta](#4-registrar-una-venta)
5. [Historial de ventas](#5-historial-de-ventas)
6. [Importar productos desde un archivo](#6-importar-productos-desde-un-archivo)
7. [El asistente](#7-el-asistente)
8. [Problemas frecuentes](#8-problemas-frecuentes)

## 1. Crear tu cuenta y entrar

### Registrar tu negocio

Abre la aplicación (http://localhost:3000 si la instalaste con Docker) y pulsa **Registra tu negocio**.

![Pantalla de registro](img/manual/02-registro.jpg)

Escribe el nombre del negocio, tu nombre, tu correo y una contraseña de **al menos 8 caracteres**, y pulsa
**Crear cuenta**. Quedas como propietario y entras directo a la aplicación.

### Iniciar sesión

Si ya tienes cuenta, escribe tu correo y tu contraseña y pulsa **Entrar**.

![Pantalla de inicio de sesión](img/manual/01-login.jpg)

Si te equivocas, verás «El correo o la contraseña no son correctos». Por seguridad el mensaje es el mismo
aunque el correo no exista. La sesión dura 8 horas; después tendrás que entrar de nuevo.

Para salir, pulsa **Cerrar sesión**, abajo en el menú de la izquierda.

## 2. Recorrido por la aplicación

![Dashboard: indicadores, ventas por día, más vendidos y alertas](img/manual/03-inicio.jpg)

A la izquierda está el menú, con el nombre de tu negocio y tu usuario:

| Opción | Para qué sirve |
|---|---|
| **Dashboard** | Pantalla de inicio con los indicadores, el gráfico de ventas, los más vendidos y las alertas de inventario |
| **Productos** | Tus productos, categorías y existencias |
| **Ventas** | Registrar ventas y ver el historial |
| **Importar** | Cargar productos desde un archivo CSV o Excel |
| **Asistente** | Consultas sobre tu negocio con inteligencia artificial (ver [sección 7](#7-el-asistente)) |

En un teléfono el menú pasa a una barra superior.

### El dashboard

Al iniciar sesión llegas al **Dashboard**, que se actualiza cada vez que lo abres:

| Parte | Qué muestra |
|---|---|
| **Ventas de hoy** y **Ventas del mes** | El monto y la cantidad de ventas |
| **Productos activos** | Cuántos productos tienes en el catálogo |
| **Valor del inventario** | Lo que te costó lo que tienes en existencia (cantidad × costo) |
| **Bajo inventario** | Cuántos productos están en su mínimo o por debajo |
| **Ventas por día** | Gráfico de los últimos 30 días; los días sin ventas aparecen en cero |
| **Productos más vendidos** | Los cinco con mayor cantidad vendida en esos 30 días |
| **Alertas de inventario** | Los productos que debes reponer, con su existencia y su mínimo (por ejemplo, `3 / 4`). Si repones un producto por encima de su mínimo, sale de la lista |

«Hoy» y «este mes» se calculan con la hora de República Dominicana.

## 3. Productos e inventario

![Lista de productos](img/manual/04-productos.jpg)

La lista muestra el código, el nombre, la categoría, el precio, la **existencia** (cuántas unidades tienes)
y el **mínimo**. La columna **Estado** te avisa:

- **Disponible**: tienes más unidades que el mínimo.
- **Bajo stock** (fila resaltada): la existencia es igual o menor al mínimo. Es hora de reponer.

### Buscar y filtrar

Escribe en **Buscar** parte del nombre o del código, o elige una categoría en **Categoría**.

### Crear un producto

Pulsa **Nuevo producto**.

![Formulario de nuevo producto](img/manual/05-nuevo-producto.jpg)

| Campo | Qué poner |
|---|---|
| Nombre | Obligatorio |
| Código | Opcional (por ejemplo, el del empaque). No se puede repetir en tu negocio |
| Categoría | Opcional |
| Precio de venta | Obligatorio. Usa punto para los decimales (12.50) |
| Costo | Opcional: lo que te cuesta a ti |
| Cantidad inicial | Cuántas unidades tienes ahora |
| Stock mínimo | Cuando la existencia llegue a este número, el producto aparece como **Bajo stock** |

Pulsa **Guardar**.

### Editar un producto o ajustar su inventario

Pulsa **Editar** en la fila del producto. Ahí cambias sus datos y también la **cantidad en existencia** y
el mínimo (por ejemplo, cuando recibes mercancía o haces un conteo).

### Eliminar un producto

Pulsa **Eliminar** y confirma. Si el producto **nunca se vendió**, se borra. Si **ya tiene ventas**, se da de baja:
deja de aparecer en la lista y en las ventas nuevas, pero tu historial no se pierde.

### Categorías

Pulsa **Categorías** para crearlas, renombrarlas o eliminarlas. Si eliminas una categoría, sus productos
quedan sin categoría (no se borran).

## 4. Registrar una venta

En el menú entra a **Ventas** y pulsa **Nueva venta**.

![Nueva venta con tres productos](img/manual/06-nueva-venta.jpg)

1. **Busca** el producto por nombre o código y pulsa **Agregar**. Si lo agregas otra vez, suma una unidad.
2. En **Venta actual** ajusta la **cantidad** de cada producto. Acepta decimales (por ejemplo, 2.5 libras).
3. Mira el **Total**, que se calcula solo con el precio vigente de cada producto.
4. Pulsa **Confirmar venta**.

Al confirmar, el inventario baja automáticamente y ves un resumen con la opción **Registrar otra venta**.

Lo que SENSE comprueba por ti:

- Un producto **agotado** no se puede agregar.
- Si la cantidad supera lo que hay en existencia, aparece «Solo hay N en existencia» y no puedes confirmar.
- Si otra persona vendió esas unidades mientras armabas la venta, SENSE rechaza la venta completa y te dice
  qué producto no alcanzó. **No se guarda nada a medias**: ni se descuenta inventario ni se registra la venta.

> Para quitar un producto de la venta, pulsa **Quitar** en su fila.

## 5. Historial de ventas

En **Ventas** ves todas las ventas, de la más reciente a la más antigua.

![Historial de ventas](img/manual/07-historial-ventas.jpg)

- **Desde** y **Hasta** filtran por fechas (los dos días incluidos). Pulsa **Quitar filtros** para ver todo.
- Cada fila muestra la fecha y hora, quién atendió, cuántos productos tuvo y el total.
- Con muchas ventas se pagina de 20 en 20 con **Anterior** y **Siguiente**.

Pulsa **Ver detalle** para ver qué se vendió:

![Detalle de una venta](img/manual/08-detalle-venta.jpg)

El precio que se muestra es el que se cobró ese día: si luego cambias el precio de un producto, las
ventas anteriores no se modifican.

## 6. Importar productos desde un archivo

Si ya tienes tus productos en una hoja de cálculo, no hace falta escribirlos uno por uno. Entra a
**Importar**.

### Paso 1: descarga la plantilla

Pulsa **Plantilla CSV** o **Plantilla Excel** y ábrela. Tiene estas columnas:

| Columna | Obligatoria | Contenido |
|---|---|---|
| `codigo` | Sí | Identifica al producto. Es lo que permite actualizar en vez de duplicar |
| `nombre` | Sí | Nombre del producto |
| `precio_venta` | Sí | Precio de venta, con punto decimal (150.00) |
| `categoria` | No | Si no existe, se crea |
| `costo` | No | Costo del producto |
| `cantidad` | No | Unidades en existencia |
| `stock_minimo` | No | Mínimo para el aviso de bajo stock |

Reglas: los decimales llevan **punto** (`12.50`, no `12,50`) y sin separador de miles; los valores no pueden
ser negativos; cada código debe aparecer una sola vez; máximo 5 MB y 5 000 productos por archivo. No cambies
los nombres de las columnas.

### Paso 2: valida tu archivo

Elige tu archivo (`.csv` o `.xlsx`) y pulsa **Validar**. Todavía **no se guarda nada**.

Si hay problemas, verás cada uno con su **fila**, su **columna** y cómo corregirlo. La fila 1 es el encabezado, así
que el primer producto es la fila 2:

![Errores de validación en la importación](img/manual/09-importar-errores.jpg)

Corrige el archivo y vuelve a validarlo. Mientras haya errores, el botón **Importar** sigue apagado.

### Paso 3: importa

Cuando la validación diga «El archivo es válido» (con cuántos productos nuevos y cuántos se actualizarán),
pulsa **Importar**.

- Los productos con un código nuevo **se crean**, con su inventario.
- Los que **ya existen** (mismo código) **se actualizan** con los datos del archivo. Una celda vacía no borra
  el dato que el producto ya tenía.
- Si importas dos veces el mismo archivo no se duplica nada.
- Si el archivo tiene aunque sea un error, no se guarda ningún producto.

> **Consejo:** para cambiar precios o existencias de muchos productos a la vez, exporta tu lista a una hoja,
> cambia los valores, guárdala con las columnas de la plantilla e impórtala.

## 7. El asistente

La opción **Asistente** del menú te permite preguntar sobre tu negocio con tus propias palabras. El asistente
responde usando solo los datos de **tu** negocio: el resumen de ventas, las ventas de los últimos 30 días,
los productos con poco inventario y los más vendidos.

1. Entra a **Asistente**.
2. Elige una pregunta sugerida o escribe la tuya (hasta 1000 caracteres) y pulsa **Preguntar**.
3. Espera mientras aparece «Pensando…». La primera respuesta puede tardar más porque el modelo se está cargando.
4. La respuesta aparece en la conversación. Puedes seguir preguntando.

Ejemplos: «¿Cómo van mis ventas hoy?», «¿Qué productos tienen poco inventario?», «¿Cuáles son mis productos más vendidos?».

Cosas que conviene saber:

- Si preguntas algo que no está en tus datos, el asistente dice que no tiene esa información en vez de inventarla.
- Corre en tu propio equipo: tus datos no salen de él.
- La conversación se guarda solo mientras tienes la pantalla abierta; al recargar, empieza de nuevo.
- Si el asistente no está disponible (por ejemplo, Ollama apagado o sin el modelo descargado), verás el error en la
  conversación. Revisa la instalación en [`instalacion.md`](instalacion.md).

Todavía no existe el contador de alertas junto al menú: las alertas se ven en el **Dashboard**.

## 8. Problemas frecuentes

| Qué pasa | Qué hacer |
|---|---|
| «No hay conexión con el servidor» | Comprueba que la aplicación esté encendida (`docker compose ps`). Ver [`instalacion.md`](instalacion.md) |
| El asistente dice que no está disponible | Ollama apagado o sin el modelo. Ejecuta `docker compose ps` y `docker compose exec ollama ollama pull qwen2.5:3b` |
| «El servidor no está disponible» | La base de datos o el servidor no respondieron. Espera un minuto y reintenta; si sigue, revisa la instalación |
| Me pide entrar otra vez | La sesión dura 8 horas o la cerraste. Vuelve a iniciar sesión |
| «El código ya está en uso» | Otro producto de tu negocio tiene ese código. Usa otro o edita el existente |
| No puedo confirmar la venta | Revisa que ninguna cantidad esté vacía, en cero o por encima de la existencia |
| La importación dice que un número no es válido | Cambia la coma decimal por punto y quita los separadores de miles |
| El producto que busco no aparece | Si lo eliminaste con ventas, quedó dado de baja. Vuelve a cargarlo con el mismo código desde **Importar** para reactivarlo |
