using System.Data.Common;
using MySql.Data.MySqlClient;

namespace WpfApp1.Datos
{
    /// <summary>
    /// Lectura de la tabla Juegos (catálogo de la Home).
    /// Usa la misma conexión que el login (DatabaseHelper).
    /// </summary>
    public static class JuegoRepositorio
    {
        // Código de error de MySQL cuando la tabla no existe (no se ha ejecutado database.sql).
        public const int ErrorTablaNoExiste = 1146;

        // Código de error de MySQL cuando el usuario no tiene permiso sobre la tabla.
        public const int ErrorSinPermiso = 1142;

        /// <summary>
        /// Devuelve todos los juegos de la tabla Juegos ordenados por id
        /// (así un juego nuevo aparece al final del catálogo).
        /// Si MySQL no está disponible lanza una MySqlException que se captura en la vista.
        /// </summary>
        public static async Task<List<JuegoCatalogo>> ObtenerJuegosAsync()
        {
            const string sql =
                "SELECT id, titulo, plataforma, precio, genero, descripcion, caratula " +
                "FROM Juegos " +
                "ORDER BY id";

            List<JuegoCatalogo> juegos = new();
            MySqlConnection? conexion = null;

            try
            {
                conexion = await DatabaseHelper.AbrirConexionAsync();

                using MySqlCommand comando = new MySqlCommand(sql, conexion);
                using DbDataReader lector = await comando.ExecuteReaderAsync();

                int colId = lector.GetOrdinal("id");
                int colTitulo = lector.GetOrdinal("titulo");
                int colPlataforma = lector.GetOrdinal("plataforma");
                int colPrecio = lector.GetOrdinal("precio");
                int colGenero = lector.GetOrdinal("genero");
                int colDescripcion = lector.GetOrdinal("descripcion");
                int colCaratula = lector.GetOrdinal("caratula");

                while (await lector.ReadAsync())
                {
                    juegos.Add(new JuegoCatalogo(
                        lector.GetInt32(colId),
                        lector.GetString(colTitulo),
                        lector.GetString(colPlataforma),
                        lector.GetDecimal(colPrecio),
                        TextoONull(lector, colGenero),
                        TextoONull(lector, colDescripcion),
                        TextoONull(lector, colCaratula)));
                }
            }
            finally
            {
                DatabaseHelper.CerrarConexion(conexion);
            }

            return juegos;
        }

        private static string? TextoONull(DbDataReader lector, int columna) =>
            lector.IsDBNull(columna) ? null : lector.GetString(columna);
    }
}
