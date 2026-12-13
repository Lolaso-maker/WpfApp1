-- =============================================================================
--  TC 05 · Alta de un juego nuevo
--  1. Con la aplicación abierta en la Home, ejecutar este INSERT como root
--     (MySQL Workbench) y hacer la captura del resultado.
--  2. Volver a la Home (cambiar de sección y volver, o pulsar «Actualizar»)
--     y hacer la captura de la nueva tarjeta.
-- =============================================================================
USE catalogo_videojuegos;

INSERT INTO Juegos (titulo, plataforma, precio, genero, descripcion, caratula)
VALUES ('Rally Extremo', 'Xbox Series X|S', 17.99, 'Carreras',
        'Carreras por montaña, nieve y desierto con coches preparados.', 'rally_extremo.png');

SELECT id, titulo, plataforma, precio FROM Juegos ORDER BY id;

-- Para repetir la prueba:
-- DELETE FROM Juegos WHERE titulo = 'Rally Extremo';
