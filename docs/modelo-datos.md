# Modelo inicial de datos de SENSE

SENSE-04 (#4) · RFC-003 · PostgreSQL · Script: [`database/init/001_esquema.sql`](../database/init/001_esquema.sql)

## Diagrama entidad-relación

```mermaid
erDiagram
    negocios ||--o{ usuarios : tiene
    negocios ||--o{ categorias : define
    negocios ||--o{ proveedores : registra
    negocios ||--o{ productos : ofrece
    negocios ||--o{ ventas : realiza
    negocios ||--o{ gastos : registra
    categorias |o--o{ productos : agrupa
    proveedores |o--o{ productos : suministra
    proveedores |o--o{ gastos : origina
    productos ||--o| inventarios : tiene
    usuarios ||--o{ ventas : registra
    usuarios ||--o{ gastos : registra
    ventas ||--o{ detalle_ventas : contiene
    productos ||--o{ detalle_ventas : "se vende en"

    negocios {
        bigint id PK
        varchar nombre
    }
    usuarios {
        bigint id PK
        bigint negocio_id FK
        varchar email
        text password_hash
        varchar rol
    }
    categorias {
        bigint id PK
        bigint negocio_id FK
        varchar nombre
    }
    proveedores {
        bigint id PK
        bigint negocio_id FK
        varchar nombre
    }
    productos {
        bigint id PK
        bigint negocio_id FK
        bigint categoria_id FK
        bigint proveedor_id FK
        varchar nombre
        numeric precio_venta
    }
    inventarios {
        bigint producto_id PK,FK
        bigint negocio_id FK
        numeric cantidad
        numeric stock_minimo
    }
    ventas {
        bigint id PK
        bigint negocio_id FK
        bigint usuario_id FK
        timestamptz fecha
        numeric total
    }
    detalle_ventas {
        bigint id PK
        bigint negocio_id FK
        bigint venta_id FK
        bigint producto_id FK
        numeric cantidad
        numeric precio_unitario
    }
    gastos {
        bigint id PK
        bigint negocio_id FK
        bigint usuario_id FK
        bigint proveedor_id FK
        numeric monto
        date fecha
    }
```

El diagrama muestra los atributos principales; el script SQL contiene todos.

## Entidades

| Tabla | Propósito | Clave primaria | Claves foráneas |
|---|---|---|---|
| `negocios` | Negocio; raíz de la separación de datos | `id` | — |
| `usuarios` | Personas que acceden a un negocio | `id` | `negocio_id` |
| `categorias` | Agrupación de productos | `id` | `negocio_id` |
| `proveedores` | Quién suministra productos o genera gastos | `id` | `negocio_id` |
| `productos` | Artículos que se venden | `id` | `negocio_id`, `categoria_id`, `proveedor_id` |
| `inventarios` | Existencias y mínimo de cada producto | `producto_id` | `negocio_id`, `producto_id` |
| `ventas` | Cabecera de una venta | `id` | `negocio_id`, `usuario_id` |
| `detalle_ventas` | Líneas de una venta | `id` | `negocio_id`, `venta_id`, `producto_id` |
| `gastos` | Egresos del negocio | `id` | `negocio_id`, `usuario_id`, `proveedor_id` |

## Relaciones y restricciones

- Un negocio tiene muchos usuarios, categorías, proveedores, productos, ventas y gastos.
- Un producto tiene como máximo una categoría, un proveedor principal y un registro de inventario.
- Una venta tiene líneas de detalle, y cada línea corresponde a un producto.
- **Separación por negocio:** las claves foráneas son compuestas (`negocio_id`, `id`), por lo que
  la base de datos rechaza relaciones entre negocios distintos. Esto no filtra consultas:
  el backend debe filtrar siempre por el `negocio_id` del usuario autenticado.
- Al borrar una venta se borran sus líneas. Un producto con ventas no se puede borrar;
  se marca como inactivo (`activo = false`) para conservar el historial.
- Cantidades, precios y montos no admiten valores negativos.

## Decisiones

- Identificadores `bigint` autogenerados.
- Dinero en `numeric(12,2)`; cantidades en `numeric(12,3)` para vender por peso.
- `precio_unitario` se guarda en la línea: un cambio de precio no altera ventas anteriores.
- Un usuario pertenece a un solo negocio y su correo es único en toda la plataforma.
- Solo se guarda el hash de la contraseña.
- `proveedores` se incluye porque el Issue pide analizarlo; es opcional en productos y gastos.

## Fuera de este modelo

- Documentos del negocio: pendiente de confirmar si entran en el MVP.
- Historial de movimientos de inventario y control de importaciones CSV/Excel.
- La base de datos no calcula `ventas.total` ni descuenta existencias: lo hará el backend en una transacción.

## Cómo aplicar el esquema

Sobre una base de datos vacía:

```powershell
Get-Content database/init/001_esquema.sql -Raw | docker exec -i <contenedor-postgres> psql -v ON_ERROR_STOP=1 -U <usuario> -d <base>
```
