using System.Windows;
using System.Windows.Input;
using WpfApp1.Modelos;

namespace WpfApp1
{
    /// <summary>
    /// Ventana Carrito: lista de juegos añadidos, total, quitar un juego y vaciar el carrito.
    /// Se enlaza al Carrito del Launcher, así que se actualiza sola
    /// (también si el carrito cambia por voz con la ventana abierta).
    /// </summary>
    public partial class CarritoWindow : Window
    {
        private readonly Launcher launcher;

        public CarritoWindow(Launcher launcher)
        {
            InitializeComponent();

            this.launcher = launcher;
            DataContext = launcher.Carrito;
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            VentanaOscura.Aplicar(this);
        }

        private void Quitar_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement { DataContext: LineaCarrito linea })
            {
                launcher.QuitarDelCarrito(linea.JuegoId);
            }
        }

        private void Vaciar_Click(object sender, RoutedEventArgs e)
        {
            launcher.VaciarCarrito();
        }

        private void Cerrar_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        // Esc cierra la ventana.
        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                Close();
                e.Handled = true;
            }
        }
    }
}
