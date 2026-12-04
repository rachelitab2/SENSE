-- SENSE - Esquema inicial (SENSE-04, RFC-003). PostgreSQL 17.
-- Cada tabla de negocio lleva negocio_id. Las claves foráneas compuestas
-- (negocio_id, id) impiden relacionar registros de negocios distintos.

BEGIN;

CREATE TABLE negocios (
    id         bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    nombre     varchar(150) NOT NULL,
    rnc        varchar(20),
    telefono   varchar(30),
    direccion  varchar(250),
    creado_en  timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE usuarios (
    id              bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    negocio_id      bigint NOT NULL REFERENCES negocios (id),
    nombre          varchar(150) NOT NULL,
    email           varchar(254) NOT NULL,
    password_hash   text NOT NULL,
    rol             varchar(20) NOT NULL DEFAULT 'empleado'
                    CHECK (rol IN ('propietario', 'empleado')),
    activo          boolean NOT NULL DEFAULT true,
    creado_en       timestamptz NOT NULL DEFAULT now(),
    UNIQUE (negocio_id, id)
);
CREATE UNIQUE INDEX ux_usuarios_email ON usuarios (lower(email));

CREATE TABLE categorias (
    id          bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    negocio_id  bigint NOT NULL REFERENCES negocios (id),
    nombre      varchar(100) NOT NULL,
    UNIQUE (negocio_id, id),
    UNIQUE (negocio_id, nombre)
);

CREATE TABLE proveedores (
    id          bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    negocio_id  bigint NOT NULL REFERENCES negocios (id),
    nombre      varchar(150) NOT NULL,
    telefono    varchar(30),
    email       varchar(254),
    UNIQUE (negocio_id, id),
    UNIQUE (negocio_id, nombre)
);

CREATE TABLE productos (
    id            bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    negocio_id    bigint NOT NULL REFERENCES negocios (id),
    categoria_id  bigint,
    proveedor_id  bigint,
    codigo        varchar(50),
    nombre        varchar(150) NOT NULL,
    precio_venta  numeric(12,2) NOT NULL CHECK (precio_venta >= 0),
    costo         numeric(12,2) CHECK (costo >= 0),
    activo        boolean NOT NULL DEFAULT true,
    creado_en     timestamptz NOT NULL DEFAULT now(),
    UNIQUE (negocio_id, id),
    UNIQUE (negocio_id, codigo),
    FOREIGN KEY (negocio_id, categoria_id) REFERENCES categorias (negocio_id, id),
    FOREIGN KEY (negocio_id, proveedor_id) REFERENCES proveedores (negocio_id, id)
);

CREATE TABLE inventarios (
    producto_id     bigint PRIMARY KEY,
    negocio_id      bigint NOT NULL REFERENCES negocios (id),
    cantidad        numeric(12,3) NOT NULL DEFAULT 0 CHECK (cantidad >= 0),
    stock_minimo    numeric(12,3) NOT NULL DEFAULT 0 CHECK (stock_minimo >= 0),
    actualizado_en  timestamptz NOT NULL DEFAULT now(),
    FOREIGN KEY (negocio_id, producto_id)
        REFERENCES productos (negocio_id, id) ON DELETE CASCADE
);

CREATE TABLE ventas (
    id          bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    negocio_id  bigint NOT NULL REFERENCES negocios (id),
    usuario_id  bigint NOT NULL,
    fecha       timestamptz NOT NULL DEFAULT now(),
    total       numeric(12,2) NOT NULL CHECK (total >= 0),
    UNIQUE (negocio_id, id),
    FOREIGN KEY (negocio_id, usuario_id) REFERENCES usuarios (negocio_id, id)
);

CREATE TABLE detalle_ventas (
    id               bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    negocio_id       bigint NOT NULL REFERENCES negocios (id),
    venta_id         bigint NOT NULL,
    producto_id      bigint NOT NULL,
    cantidad         numeric(12,3) NOT NULL CHECK (cantidad > 0),
    precio_unitario  numeric(12,2) NOT NULL CHECK (precio_unitario >= 0),
    subtotal         numeric(12,2) GENERATED ALWAYS AS (cantidad * precio_unitario) STORED,
    FOREIGN KEY (negocio_id, venta_id)
        REFERENCES ventas (negocio_id, id) ON DELETE CASCADE,
    FOREIGN KEY (negocio_id, producto_id) REFERENCES productos (negocio_id, id)
);

CREATE TABLE gastos (
    id            bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    negocio_id    bigint NOT NULL REFERENCES negocios (id),
    usuario_id    bigint NOT NULL,
    proveedor_id  bigint,
    concepto      varchar(200) NOT NULL,
    monto         numeric(12,2) NOT NULL CHECK (monto > 0),
    fecha         date NOT NULL DEFAULT current_date,
    FOREIGN KEY (negocio_id, usuario_id) REFERENCES usuarios (negocio_id, id),
    FOREIGN KEY (negocio_id, proveedor_id) REFERENCES proveedores (negocio_id, id)
);

CREATE INDEX ix_productos_categoria ON productos (negocio_id, categoria_id);
CREATE INDEX ix_ventas_fecha        ON ventas (negocio_id, fecha);
CREATE INDEX ix_detalle_venta       ON detalle_ventas (negocio_id, venta_id);
CREATE INDEX ix_detalle_producto    ON detalle_ventas (negocio_id, producto_id);
CREATE INDEX ix_gastos_fecha        ON gastos (negocio_id, fecha);

COMMIT;
