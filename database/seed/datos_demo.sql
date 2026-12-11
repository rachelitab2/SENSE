-- SENSE - Datos de demostración (RFC-019). PostgreSQL 17.
--
-- Crea el negocio de ejemplo "Colmado La Esquina" con su propietaria, 5 categorías,
-- 30 productos (4 por debajo de su stock mínimo) y 60 días de ventas que terminan hoy.
-- NO está en database/init/: solo se carga cuando se pide, sobre una base con el esquema.
--
--   docker compose exec -T database psql -U sense -d sense -v ON_ERROR_STOP=1 < database/seed/datos_demo.sql
--
-- Acceso de demostración (solo para pruebas locales; no es una credencial real):
--   correo:     demo@sense.test
--   contraseña: SenseDemo2026!
--
-- Se puede ejecutar más de una vez: primero borra el negocio de demostración anterior.
-- Las ventas se generan con una semilla fija, así que cada carga produce los mismos datos
-- (solo cambian las fechas, que se calculan a partir del día en que se ejecuta, en la hora
-- de Santo Domingo).
-- Probado sobre una base recién creada con database/init/001_esquema.sql (2026-12-11).

BEGIN;

-- 1. Borrar una carga anterior (solo el negocio de demostración)
DO $$
DECLARE
    v_negocio bigint;
BEGIN
    SELECT negocio_id INTO v_negocio FROM usuarios WHERE lower(email) = 'demo@sense.test';
    IF v_negocio IS NOT NULL THEN
        DELETE FROM detalle_ventas WHERE negocio_id = v_negocio;
        DELETE FROM ventas         WHERE negocio_id = v_negocio;
        DELETE FROM gastos         WHERE negocio_id = v_negocio;
        DELETE FROM inventarios    WHERE negocio_id = v_negocio;
        DELETE FROM productos      WHERE negocio_id = v_negocio;
        DELETE FROM categorias     WHERE negocio_id = v_negocio;
        DELETE FROM proveedores    WHERE negocio_id = v_negocio;
        DELETE FROM usuarios       WHERE negocio_id = v_negocio;
        DELETE FROM negocios       WHERE id = v_negocio;
        RAISE NOTICE 'Se borró el negocio de demostración anterior (id %)', v_negocio;
    END IF;
END $$;

-- 2. Negocio, usuaria, categorías, productos y ventas
DO $$
DECLARE
    v_negocio   bigint;
    v_usuario   bigint;
    v_venta     bigint;
    v_dia       int;
    v_ventas    int;
    v_fecha     timestamptz;
    -- Inicio de hoy en la zona del negocio, la misma que usa el dashboard (RFC-013)
    v_hoy       timestamptz := date_trunc('day', now() AT TIME ZONE 'America/Santo_Domingo')
                               AT TIME ZONE 'America/Santo_Domingo';
BEGIN
    INSERT INTO negocios (nombre, rnc, telefono, direccion)
    VALUES ('Colmado La Esquina', '000000000', '809-555-0100', 'Calle Principal 10, Santo Domingo')
    RETURNING id INTO v_negocio;

    -- Hash de "SenseDemo2026!" en el formato de PasswordHasher de ASP.NET Core
    -- (v3: PBKDF2 con HMAC-SHA512, 100 000 iteraciones, sal de 16 bytes).
    INSERT INTO usuarios (negocio_id, nombre, email, password_hash, rol)
    VALUES (v_negocio, 'Ana Pérez', 'demo@sense.test',
            'AQAAAAIAAYagAAAAEFNFTlNFLURlbW8tMjAyNiEqf+SQdtyid30oCk+OLxlGNKLERZ5TWbg2iCMDb3eJfg==',
            'propietario')
    RETURNING id INTO v_usuario;

    INSERT INTO categorias (negocio_id, nombre)
    SELECT v_negocio, nombre
    FROM (VALUES ('Granos y despensa'), ('Bebidas'), ('Lácteos y huevos'),
                 ('Limpieza'), ('Cuidado personal')) AS c (nombre);

    -- peso: popularidad relativa, solo para generar las ventas
    CREATE TEMP TABLE demo_productos (
        codigo text, nombre text, categoria text, precio numeric, costo numeric,
        cantidad numeric, minimo numeric, peso numeric
    ) ON COMMIT DROP;

    INSERT INTO demo_productos VALUES
        ('ARR-05',  'Arroz selecto 5 lb',          'Granos y despensa', 275, 210,  48, 10, 9),
        ('ARR-10',  'Arroz selecto 10 lb',         'Granos y despensa', 540, 420,  22,  6, 4),
        ('HAB-01',  'Habichuelas rojas 1 lb',      'Granos y despensa',  95,  70,  60, 12, 8),
        ('ACE-01',  'Aceite de soya 1 L',          'Granos y despensa', 260, 205,   5,  8, 6),
        ('AZU-02',  'Azúcar crema 2 lb',           'Granos y despensa',  90,  68,  35, 10, 6),
        ('SAL-01',  'Sal molida 1 lb',             'Granos y despensa',  25,  15,  40,  8, 3),
        ('PAS-01',  'Espaguetis 1 lb',             'Granos y despensa',  60,  42,  45, 10, 5),
        ('SAR-01',  'Sardinas en salsa de tomate', 'Granos y despensa',  85,  60,  30,  8, 4),
        ('SAZ-01',  'Sazón completo 8 oz',         'Granos y despensa',  70,  48,  26,  6, 3),
        ('AGU-01',  'Agua purificada 1 galón',     'Bebidas',            65,  40,  70, 15, 10),
        ('REF-02',  'Refresco de cola 2 L',        'Bebidas',           120,  85,  36,  8, 7),
        ('JUG-01',  'Jugo de naranja 1 L',         'Bebidas',           150, 110,   3,  6, 4),
        ('MAL-01',  'Malta 12 oz',                 'Bebidas',            55,  38,  48, 12, 6),
        ('CAF-01',  'Café molido 1 lb',            'Bebidas',           360, 280,  18,  5, 5),
        ('TE-01',   'Té de jengibre 20 sobres',    'Bebidas',            95,  65,  14,  4, 1),
        ('LEC-01',  'Leche entera 1 L',            'Lácteos y huevos',   85,  62,  40, 12, 8),
        ('QUE-01',  'Queso de freír 1 lb',         'Lácteos y huevos',  240, 180,  16,  5, 5),
        ('HUE-30',  'Huevos (cartón de 30)',       'Lácteos y huevos',  330, 260,  12,  4, 5),
        ('YOG-01',  'Yogur natural 1 L',           'Lácteos y huevos',  175, 125,  10,  4, 2),
        ('MAN-01',  'Mantequilla 1 lb',            'Lácteos y huevos',  210, 160,   9,  4, 2),
        ('DET-01',  'Detergente en polvo 1 kg',    'Limpieza',          195, 140,  20,  6, 4),
        ('CLO-01',  'Cloro 1 galón',               'Limpieza',          110,  75,   2,  5, 4),
        ('LAV-01',  'Lavaplatos en crema 500 g',   'Limpieza',           75,  52,  25,  6, 3),
        ('DES-01',  'Desinfectante 1 L',           'Limpieza',          135,  95,  15,  5, 2),
        ('ESC-01',  'Escoba',                      'Limpieza',          250, 170,   7,  2, 1),
        ('JAB-01',  'Jabón de baño (3 unidades)',  'Cuidado personal',  150, 105,  22,  6, 3),
        ('PAS-D1',  'Pasta dental 100 ml',         'Cuidado personal',  115,  80,  18,  5, 3),
        ('PAP-04',  'Papel higiénico (4 rollos)',  'Cuidado personal',  165, 120,   4,  8, 4),
        ('CHA-01',  'Champú 400 ml',               'Cuidado personal',  230, 165,  11,  4, 2),
        ('DEO-01',  'Desodorante en barra',        'Cuidado personal',  185, 130,  13,  4, 2);

    INSERT INTO productos (negocio_id, categoria_id, codigo, nombre, precio_venta, costo, creado_en)
    SELECT v_negocio, c.id, d.codigo, d.nombre, d.precio, d.costo, v_hoy - interval '75 days'
    FROM demo_productos d
    JOIN categorias c ON c.negocio_id = v_negocio AND c.nombre = d.categoria;

    -- Existencias actuales; ACE-01, JUG-01, CLO-01 y PAP-04 quedan por debajo de su mínimo
    INSERT INTO inventarios (producto_id, negocio_id, cantidad, stock_minimo)
    SELECT p.id, v_negocio, d.cantidad, d.minimo
    FROM demo_productos d
    JOIN productos p ON p.negocio_id = v_negocio AND p.codigo = d.codigo;

    -- Ventas de los últimos 60 días (hoy incluido), con más movimiento los fines de semana
    -- y una ligera tendencia al alza. Semilla fija: los mismos datos en cada carga.
    PERFORM setseed(0.2026);

    FOR v_dia IN REVERSE 59..0 LOOP
        v_ventas := 5 + floor(random() * 6)::int + (59 - v_dia) / 15
                    + CASE WHEN extract(isodow FROM (v_hoy - v_dia * interval '1 day') AT TIME ZONE 'America/Santo_Domingo') IN (5, 6) THEN 4 ELSE 0 END;
        IF v_dia = 0 THEN
            v_ventas := 6;   -- hoy: unas pocas ventas para los indicadores del día
        END IF;

        FOR i IN 1..v_ventas LOOP
            v_fecha := v_hoy - v_dia * interval '1 day'
                       + interval '8 hours' + random() * interval '12 hours';
            IF v_dia = 0 THEN
                -- hoy: siempre antes de la hora de carga
                v_fecha := v_hoy + (now() - v_hoy) * (i::numeric / (v_ventas + 1));
            END IF;

            INSERT INTO ventas (negocio_id, usuario_id, fecha, total)
            VALUES (v_negocio, v_usuario, v_fecha, 0)
            RETURNING id INTO v_venta;

            -- De 1 a 3 productos distintos, elegidos según su popularidad
            INSERT INTO detalle_ventas (negocio_id, venta_id, producto_id, cantidad, precio_unitario)
            SELECT v_negocio, v_venta, s.id, 1 + floor(random() * 3), s.precio_venta
            FROM (
                SELECT p.id, p.precio_venta
                FROM productos p
                JOIN demo_productos d ON d.codigo = p.codigo
                WHERE p.negocio_id = v_negocio
                ORDER BY -ln(1 - random()) / d.peso
                LIMIT 1 + floor(random() * 3)::int
            ) AS s;

            UPDATE ventas
            SET total = (SELECT sum(subtotal) FROM detalle_ventas
                         WHERE negocio_id = v_negocio AND venta_id = v_venta)
            WHERE id = v_venta;
        END LOOP;
    END LOOP;

    RAISE NOTICE 'Negocio de demostración creado (id %): % productos, % ventas',
        v_negocio,
        (SELECT count(*) FROM productos WHERE negocio_id = v_negocio),
        (SELECT count(*) FROM ventas WHERE negocio_id = v_negocio);
END $$;

COMMIT;
