namespace WpfApp1.Modelos
{
    /// <summary>
    /// Práctica 4: carrito de la compra del usuario que ha iniciado sesión.
    /// </summary>
    public sealed partial class Launcher
    {
        private const string GlifoCarrito = "";
        private const string GlifoPapelera = "";

        public Carrito Carrito { get; } = new();

        /// <returns>false si el juego ya estaba en el carrito.</returns>
        public bool AgregarAlCarrito(LineaCarrito linea)
        {
            if (!Carrito.Agregar(linea))
            {
                MostrarAviso(GlifoCarrito, "Ya está en el carrito", $"{linea.Titulo} ya estaba en tu carrito.");
                return false;
            }

            MostrarAviso(
                GlifoCarrito,
                "Añadido al carrito",
                $"{linea.Titulo} ({linea.PrecioTexto}) · {Carrito.CantidadTexto} · Total: {Carrito.TotalTexto}");

            return true;
        }

        public LineaCarrito? QuitarDelCarrito(int juegoId)
        {
            LineaCarrito? linea = Carrito.Quitar(juegoId);

            if (linea is not null)
            {
                MostrarAviso(GlifoPapelera, "Quitado del carrito", $"{linea.Titulo} · Total: {Carrito.TotalTexto}");
            }

            return linea;
        }

        public void VaciarCarrito()
        {
            if (Carrito.EstaVacio)
            {
                return;
            }

            Carrito.Vaciar();
            MostrarAviso(GlifoPapelera, "Carrito vacío", "Se han quitado todos los juegos del carrito.");
        }
    }
}
