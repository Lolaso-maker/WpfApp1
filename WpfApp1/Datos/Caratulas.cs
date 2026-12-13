using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WpfApp1.Datos
{
    /// <summary>
    /// Carga las carátulas de los juegos.
    /// La columna caratula de la tabla Juegos guarda el nombre de un archivo de la carpeta
    /// Caratulas (se copia junto al .exe al compilar) o una URL http/https.
    /// Si no hay carátula o no se puede cargar, devuelve null y la TarjetaJuego
    /// muestra su carátula por defecto.
    /// </summary>
    public static class Caratulas
    {
        public static string Carpeta => Path.Combine(AppContext.BaseDirectory, "Caratulas");

        // Las imágenes ya cargadas se reutilizan al recargar el catálogo.
        private static readonly Dictionary<string, ImageSource> cache = new(StringComparer.OrdinalIgnoreCase);

        public static ImageSource? Cargar(string? caratula)
        {
            if (string.IsNullOrWhiteSpace(caratula))
            {
                return null;
            }

            caratula = caratula.Trim();

            if (cache.TryGetValue(caratula, out ImageSource? guardada))
            {
                return guardada;
            }

            try
            {
                Uri? uri = ObtenerUri(caratula);

                if (uri is null)
                {
                    return null;
                }

                BitmapImage imagen = new BitmapImage();
                imagen.BeginInit();
                imagen.UriSource = uri;
                imagen.CacheOption = BitmapCacheOption.OnLoad;
                imagen.EndInit();

                if (!imagen.IsDownloading && imagen.CanFreeze)
                {
                    imagen.Freeze();
                }

                cache[caratula] = imagen;
                return imagen;
            }
            catch (Exception)
            {
                // Archivo dañado, URL incorrecta...: se usa la carátula por defecto.
                return null;
            }
        }

        private static Uri? ObtenerUri(string caratula)
        {
            if (Uri.TryCreate(caratula, UriKind.Absolute, out Uri? absoluta))
            {
                if (absoluta.Scheme == Uri.UriSchemeHttp || absoluta.Scheme == Uri.UriSchemeHttps)
                {
                    return absoluta;
                }

                if (absoluta.IsFile && File.Exists(absoluta.LocalPath))
                {
                    return absoluta;
                }
            }

            // Nombre de archivo de la carpeta Caratulas.
            string ruta = Path.Combine(Carpeta, Path.GetFileName(caratula));

            return File.Exists(ruta) ? new Uri(ruta, UriKind.Absolute) : null;
        }
    }
}
