using System.Windows;
using System.Windows.Media;

namespace Catalogo.Componentes
{
    /// <summary>
    /// Firma de los manejadores del evento <see cref="TarjetaJuego.AgregadoAlCarrito"/>.
    /// </summary>
    /// <param name="sender">Elemento en el que está suscrito el manejador.</param>
    /// <param name="e">Datos del juego que se quiere añadir al carrito.</param>
    public delegate void CarritoEventHandler(object sender, CarritoEventArgs e);

    /// <summary>
    /// Datos del evento <see cref="TarjetaJuego.AgregadoAlCarrito"/>:
    /// el juego que el usuario quiere añadir al carrito.
    /// </summary>
    public class CarritoEventArgs : RoutedEventArgs
    {
        /// <summary>
        /// Crea los datos del evento a partir de los datos del juego.
        /// </summary>
        public CarritoEventArgs(
            RoutedEvent routedEvent,
            object source,
            int juegoId,
            string titulo,
            string plataforma,
            decimal precio,
            ImageSource? caratula)
            : base(routedEvent, source)
        {
            JuegoId = juegoId;
            Titulo = titulo;
            Plataforma = plataforma;
            Precio = precio;
            Caratula = caratula;
        }

        /// <summary>Identificador del juego en la tabla Juegos.</summary>
        public int JuegoId { get; }

        /// <summary>Título del juego.</summary>
        public string Titulo { get; }

        /// <summary>Plataforma del juego (PC, PlayStation 5...).</summary>
        public string Plataforma { get; }

        /// <summary>Precio del juego en euros.</summary>
        public decimal Precio { get; }

        /// <summary>Carátula del juego (puede ser null).</summary>
        public ImageSource? Caratula { get; }

        /// <summary>
        /// Llama al manejador con su tipo concreto (más rápido que la invocación genérica).
        /// </summary>
        protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
        {
            if (genericHandler is CarritoEventHandler manejador)
            {
                manejador(genericTarget, this);
            }
            else
            {
                base.InvokeEventHandler(genericHandler, genericTarget);
            }
        }
    }
}
