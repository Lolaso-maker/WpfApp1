-- =============================================================================
--  GameStation · Prácticas 3 y 4 · Base de datos MySQL del catálogo
--
--  Ejecutar como root (MySQL Workbench o consola):
--      mysql -u root -p < database.sql
--
--  Crea:
--    · La base de datos  catalogo_videojuegos
--    · La tabla          Usuarios (Práctica 3: login)          + 3 usuarios de prueba
--    · La tabla          Juegos   (Práctica 4: catálogo)       + 8 juegos de prueba
--    · Un usuario de MySQL para la aplicación (catalogo_app) con permisos mínimos:
--        - Usuarios: SELECT e INSERT (login y registro)
--        - Juegos:   SELECT        (la Home solo lee el catálogo)
--
--  El script se puede ejecutar varias veces: borra y vuelve a crear las tablas.
-- =============================================================================

CREATE DATABASE IF NOT EXISTS catalogo_videojuegos
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_unicode_ci;

USE catalogo_videojuegos;

DROP TABLE IF EXISTS Juegos;
DROP TABLE IF EXISTS Usuarios;


-- -----------------------------------------------------------------------------
--  Usuarios (Práctica 3)
-- -----------------------------------------------------------------------------
CREATE TABLE Usuarios (
    id              INT          NOT NULL AUTO_INCREMENT,
    nombre_usuario  VARCHAR(50)  NOT NULL,
    -- utf8mb4_bin: la contraseña distingue mayúsculas, minúsculas y acentos
    password        VARCHAR(100) CHARACTER SET utf8mb4 COLLATE utf8mb4_bin NOT NULL,

    CONSTRAINT pk_usuarios PRIMARY KEY (id),
    -- El nombre de usuario no admite duplicados
    CONSTRAINT uq_usuarios_nombre_usuario UNIQUE (nombre_usuario)
);

-- Usuarios de prueba (los mismos que tenía la lista en memoria de la Práctica 2)
INSERT INTO Usuarios (nombre_usuario, password) VALUES
    ('admin',   '1234'),
    ('jugador', 'game2026'),
    ('alumno',  '12345');


-- -----------------------------------------------------------------------------
--  Juegos (Práctica 4)
--  La Home crea una TarjetaJuego por cada fila de esta tabla.
--
--  caratula: nombre del archivo de imagen de la carpeta Caratulas del proyecto
--            (se copia junto al .exe) o una URL http/https.
--            Si es NULL o no existe el archivo, la tarjeta muestra su carátula
--            por defecto.
-- -----------------------------------------------------------------------------
CREATE TABLE Juegos (
    id           INT           NOT NULL AUTO_INCREMENT,
    titulo       VARCHAR(100)  NOT NULL,
    plataforma   VARCHAR(50)   NOT NULL,
    precio       DECIMAL(6,2)  NOT NULL,
    genero       VARCHAR(50)   NULL,
    descripcion  VARCHAR(500)  NULL,
    caratula     VARCHAR(255)  NULL,

    CONSTRAINT pk_juegos PRIMARY KEY (id),
    -- No se repite el mismo juego en la misma plataforma
    CONSTRAINT uq_juegos_titulo_plataforma UNIQUE (titulo, plataforma),
    CONSTRAINT ck_juegos_precio CHECK (precio >= 0)
);

INSERT INTO Juegos (titulo, plataforma, precio, genero, descripcion, caratula) VALUES
    ('Reino de Ceniza',  'PC',              39.99, 'RPG',
     'Un reino arrasado por el fuego espera a su último caballero. Combate, explora y decide quién merece sobrevivir.',
     'reino_ceniza.png'),
    ('Ciudad Neón',      'PlayStation 5',   19.99, 'Aventura',
     'Resuelve misterios bajo la lluvia en una ciudad que nunca apaga sus luces.',
     'ciudad_neon.png'),
    ('Horizonte Rojo',   'Xbox Series X|S', 49.99, 'Acción',
     'Shooter táctico por equipos en un planeta desértico de tormentas rojas.',
     'horizonte_rojo.png'),
    ('Isla Salvaje',     'Nintendo Switch', 29.99, 'Supervivencia',
     'Naufragas en una isla llena de criaturas. Construye, caza y encuentra la forma de volver.',
     'isla_salvaje.png'),
    ('Torre del Mago',   'PC',              24.99, 'Estrategia',
     'Defiende la torre planta a planta combinando hechizos, trampas y aprendices.',
     'torre_mago.png'),
    ('Galaxia Perdida',  'PlayStation 5',   34.99, 'Ciencia ficción',
     'Pilota tu nave por una galaxia olvidada y descubre qué pasó con la última flota humana.',
     'galaxia_perdida.png'),
    ('Mar Profundo',     'Nintendo Switch', 14.99, 'Aventura',
     'Bucea entre las ruinas de una ciudad hundida y sus secretos.',
     'mar_profundo.png'),
    ('Último Faro',      'PC',              12.99, 'Indie',
     'Una historia tranquila sobre el farero que mantiene encendida la última luz de la costa.',
     'ultimo_faro.png');


-- -----------------------------------------------------------------------------
--  Usuario de conexión de la aplicación (el que usa DatabaseHelper)
-- -----------------------------------------------------------------------------
CREATE USER IF NOT EXISTS 'catalogo_app'@'localhost' IDENTIFIED BY 'Catalogo#2026';
ALTER USER 'catalogo_app'@'localhost' IDENTIFIED BY 'Catalogo#2026';

GRANT SELECT, INSERT ON catalogo_videojuegos.Usuarios TO 'catalogo_app'@'localhost';
GRANT SELECT         ON catalogo_videojuegos.Juegos   TO 'catalogo_app'@'localhost';
FLUSH PRIVILEGES;

-- Comprobación
SELECT id, nombre_usuario, password FROM Usuarios;
SELECT id, titulo, plataforma, precio, genero, caratula FROM Juegos ORDER BY id;
