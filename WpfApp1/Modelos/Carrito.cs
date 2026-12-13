using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Media;

namespace WpfApp1.Modelos
{
    /// <summary>
    /// Un juego dentro del carrito.
    /// </summary>
    public sealed class LineaCarrito
    {
        public LineaCarrito(int juegoId, string titulo, string plataforma, decimal precio, ImageSource? caratula)
        {
            JuegoId = juegoId;
            Titulo = titulo;
            Plataforma = plataforma;
            Precio = precio;
            Caratula = caratula;
        }

        public int JuegoId { get; }

        public string Titulo { get; }

        public string Plataforma { get; }

        public decimal Precio { get; }

        public ImageSource? Caratula { get; }

        public string PrecioTexto => Carrito.Euros(Precio);
    }

    /// <summary>
    /// Carrito de la compra de la sesión actual.
    /// La ventana principal y la ventana Carrito se enlazan a Cantidad y TotalTexto,
    /// que se actualizan solos cada vez que cambia la lista.
    /// </summary>
    public sealed class Carrito : Observable
    {
        private static readonly CultureInfo Es = new("es-ES");

        public Carrito()
        {
            Lineas.CollectionChanged += (_, _) =>
            {
                Notificar(nameof(Cantidad));
                Notificar(nameof(CantidadTexto));
                Notificar(nameof(Total));
                Notificar(nameof(TotalTexto));
                Notificar(nameof(EstaVacio));
                Notificar(nameof(TieneJuegos));
            };
        }

        public ObservableCollection<LineaCarrito> Lineas { get; } = new();

        public int Cantidad => Lineas.Count;

        public string CantidadTexto => Cantidad == 1 ? "1 juego" : $"{Cantidad} juegos";

        public decimal Total => Lineas.Sum(l => l.Precio);

        public string TotalTexto => Euros(Total);

        public bool EstaVacio => Lineas.Count == 0;

        public bool TieneJuegos => Lineas.Count > 0;

        public bool Contiene(int juegoId) => Lineas.Any(l => l.JuegoId == juegoId);

        /// <summary>
        /// Añade el juego. Un mismo juego solo puede estar una vez (es una compra digital).
        /// </summary>
        /// <returns>false si ya estaba en el carrito.</returns>
        public bool Agregar(LineaCarrito linea)
        {
            if (Contiene(linea.JuegoId))
            {
                return false;
            }

            Lineas.Add(linea);
            return true;
        }

        /// <returns>El juego quitado, o null si no estaba en el carrito.</returns>
        public LineaCarrito? Quitar(int juegoId)
        {
            LineaCarrito? linea = Lineas.FirstOrDefault(l => l.JuegoId == juegoId);

            if (linea is not null)
            {
                Lineas.Remove(linea);
            }

            return linea;
        }

        public void Vaciar()
        {
            Lineas.Clear();
        }

        public static string Euros(decimal importe) => importe.ToString("0.00", Es) + " €";
    }
}
