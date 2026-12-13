using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Catalogo.Componentes;
using WpfApp1.Buscaminas;
using WpfApp1.Datos;
using WpfApp1.InterfazNatural;
using WpfApp1.Modelos;
using WpfApp1.Vistas;

namespace WpfApp1
{
    /// <summary>
    /// Ventana principal del launcher: menú, barra superior y la sección actual.
    /// Todo el estado vive en Modelos.Launcher (su DataContext).
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly Launcher launcher;

        // Vistas ya creadas (se reutilizan para no perder el scroll ni los filtros).
        private readonly Dictionary<string, UserControl> vistas = new();

        // Sección -> botón del menú.
        private readonly Dictionary<string, RadioButton> menu;

        private string seccionActual = "";
        private bool sincronizandoMenu;
        private DateTime notificacionesCerradas = DateTime.MinValue;
        private BuscaminasWindow? juego;

        // Práctica 4: interfaz natural por voz, Home con el catálogo y ventana Carrito.
        private static readonly CultureInfo Es = new("es-ES");
        private readonly ControlPorVoz voz = new();
        private InicioVista? inicio;
        private CarritoWindow? ventanaCarrito;

        // Constructor predeterminado.
        public MainWindow() : this("Jugador")
        {
        }

        // Constructor que recibe al usuario autenticado.
        public MainWindow(string usuario)
        {
            InitializeComponent();

            launcher = new Launcher(usuario);
            DataContext = launcher;

            launcher.AvisoSolicitado += Launcher_AvisoSolicitado;
            launcher.JuegoSolicitado += Launcher_JuegoSolicitado;
            launcher.NavegacionSolicitada += Launcher_NavegacionSolicitada;

            menu = new Dictionary<string, RadioButton>
            {
                ["Biblioteca"] = NavBiblioteca,
                ["MisJuegos"] = NavMisJuegos,
                ["Destacados"] = NavDestacados,
                ["Descargas"] = NavDescargas,
                ["Amigos"] = NavAmigos,
                ["Actividad"] = NavActividad,
                ["Perfil"] = NavPerfil,
                ["Ajustes"] = NavAjustes
            };

            voz.OrdenReconocida += Voz_OrdenReconocida;
            voz.InteraccionNoReconocida += Voz_InteraccionNoReconocida;
            voz.EstadoCambiado += Voz_EstadoCambiado;

            MostrarSeccion("Biblioteca");

            // La voz se activa cuando la ventana ya se ve (crear el reconocedor tarda un poco).
            Loaded += (_, _) => Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(IniciarVoz));
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            VentanaOscura.Aplicar(this);
        }

        protected override void OnClosed(EventArgs e)
        {
            launcher.AvisoSolicitado -= Launcher_AvisoSolicitado;
            launcher.JuegoSolicitado -= Launcher_JuegoSolicitado;
            launcher.NavegacionSolicitada -= Launcher_NavegacionSolicitada;

            voz.OrdenReconocida -= Voz_OrdenReconocida;
            voz.InteraccionNoReconocida -= Voz_InteraccionNoReconocida;
            voz.EstadoCambiado -= Voz_EstadoCambiado;
            voz.Dispose();

            if (inicio is not null)
            {
                inicio.CatalogoCargado -= Inicio_CatalogoCargado;
            }

            launcher.Dispose();

            base.OnClosed(e);
        }

        // ───────────────────────── Navegación ─────────────────────────

        private void MostrarSeccion(string seccion)
        {
            if (seccion == seccionActual)
            {
                return;
            }

            if (!vistas.TryGetValue(seccion, out var vista))
            {
                vista = seccion switch
                {
                    "MisJuegos" => new MisJuegosVista(),
                    "Destacados" => new TiendaVista(),
                    "Descargas" => new DescargasVista(),
                    "Amigos" => new AmigosVista(),
                    "Actividad" => new ActividadVista(),
                    "Perfil" => new PerfilVista(),
                    "Ajustes" => new AjustesVista(),
                    "Soporte" => new SoporteVista(),
                    _ => new InicioVista()
                };

                // Mismo DataContext que hereda; así está disponible aunque la vista aún no se haya cargado.
                vista.DataContext = launcher;

                // La Home avisa cuando carga el catálogo (para la gramática de la voz).
                if (vista is InicioVista nuevaInicio)
                {
                    inicio = nuevaInicio;
                    inicio.CatalogoCargado += Inicio_CatalogoCargado;
                }

                vistas[seccion] = vista;
            }

            seccionActual = seccion;
            Contenido.Content = vista;

            // Marca el botón del menú (Soporte no tiene botón: se desmarca todo).
            sincronizandoMenu = true;

            if (menu.TryGetValue(seccion, out var boton))
            {
                boton.IsChecked = true;
            }
            else
            {
                foreach (var b in menu.Values)
                {
                    b.IsChecked = false;
                }
            }

            sincronizandoMenu = false;

            // Transición suave entre secciones.
            var suave = new CubicEase { EasingMode = EasingMode.EaseOut };
            Contenido.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)));
            ContenidoDesplazamiento.BeginAnimation(
                TranslateTransform.YProperty,
                new DoubleAnimation(12, 0, TimeSpan.FromMilliseconds(260)) { EasingFunction = suave });
        }

        private void Menu_Checked(object sender, RoutedEventArgs e)
        {
            if (sincronizandoMenu || e.OriginalSource is not RadioButton boton)
            {
                return;
            }

            foreach (var (seccion, b) in menu)
            {
                if (ReferenceEquals(b, boton))
                {
                    MostrarSeccion(seccion);
                    return;
                }
            }
        }

        private void Seccion_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement { Tag: string seccion })
            {
                MostrarSeccion(seccion);
            }
        }

        private void Perfil_Click(object sender, RoutedEventArgs e)
        {
            MostrarSeccion("Perfil");
        }

        private void IrADescargas_Click(object sender, RoutedEventArgs e)
        {
            MostrarSeccion("Descargas");
        }

        private void Launcher_NavegacionSolicitada(object? sender, string seccion)
        {
            if (seccion == "CerrarSesion")
            {
                CerrarSesion();
            }
            else
            {
                MostrarSeccion(seccion);
            }
        }

        // ───────────────────────── Buscador ─────────────────────────

        private void Busqueda_TextChanged(object sender, TextChangedEventArgs e)
        {
            // Si se busca desde otra sección, se salta a la biblioteca.
            if (SearchBox.IsKeyboardFocusWithin && SearchBox.Text.Length > 0 && seccionActual != "Biblioteca")
            {
                MostrarSeccion("Biblioteca");
            }
        }

        // Ctrl + K enfoca el buscador; Esc lo vacía.
        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.K && Keyboard.Modifiers == ModifierKeys.Control)
            {
                SearchBox.Focus();
                SearchBox.SelectAll();
                e.Handled = true;
            }
            else if (e.Key == Key.M && Keyboard.Modifiers == ModifierKeys.Control)
            {
                AlternarVoz();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape && SearchBox.IsKeyboardFocusWithin)
            {
                SearchBox.Clear();
                Keyboard.ClearFocus();
                e.Handled = true;
            }
        }

        // ───────────────────────── Notificaciones ─────────────────────────

        private void Campana_Click(object sender, RoutedEventArgs e)
        {
            // Si el panel se acaba de cerrar por este mismo clic, no se vuelve a abrir.
            if ((DateTime.Now - notificacionesCerradas).TotalMilliseconds < 250)
            {
                return;
            }

            PanelNotificaciones.IsOpen = !PanelNotificaciones.IsOpen;

            if (PanelNotificaciones.IsOpen)
            {
                launcher.MarcarNotificacionesLeidas();
            }
        }

        private void PanelNotificaciones_Closed(object? sender, EventArgs e)
        {
            notificacionesCerradas = DateTime.Now;
        }

        private void VerActividad_Click(object sender, RoutedEventArgs e)
        {
            PanelNotificaciones.IsOpen = false;
            MostrarSeccion("Actividad");
        }

        private void Launcher_AvisoSolicitado(object? sender, Aviso aviso)
        {
            ToastIcon.Text = aviso.Glifo;
            ToastTitle.Text = aviso.Titulo;
            ToastText.Text = aviso.Texto;

            var suave = new CubicEase { EasingMode = EasingMode.EaseOut };

            var opacidad = new DoubleAnimationUsingKeyFrames();
            opacidad.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(220)), suave));
            opacidad.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(3000))));
            opacidad.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(3400)), suave));

            Toast.BeginAnimation(OpacityProperty, opacidad);
            ToastShift.BeginAnimation(
                TranslateTransform.YProperty,
                new DoubleAnimation(18, 0, TimeSpan.FromMilliseconds(320)) { EasingFunction = suave });
        }

        // ───────────────────────── Juego ─────────────────────────

        private void Launcher_JuegoSolicitado(object? sender, Dificultad dificultad)
        {
            // Si ya está abierto, se trae al frente.
            if (juego is not null)
            {
                juego.Solicitar(dificultad);

                if (juego.WindowState == WindowState.Minimized)
                {
                    juego.WindowState = WindowState.Normal;
                }

                juego.Activate();
                return;
            }

            juego = new BuscaminasWindow(launcher, dificultad) { Owner = this };

            juego.Closed += (_, _) =>
            {
                juego = null;
                launcher.Jugando = false;

                if (IsVisible)
                {
                    Activate();
                }
            };

            launcher.Jugando = true;
            juego.Show();
        }

        // ───────────────────────── Carrito (Práctica 4) ─────────────────────────

        private void Carrito_Click(object sender, RoutedEventArgs e)
        {
            AbrirCarrito();
        }

        // Solo hay una ventana Carrito: si ya está abierta se trae al frente.
        private void AbrirCarrito()
        {
            if (ventanaCarrito is not null)
            {
                if (ventanaCarrito.WindowState == WindowState.Minimized)
                {
                    ventanaCarrito.WindowState = WindowState.Normal;
                }

                ventanaCarrito.Activate();
                return;
            }

            ventanaCarrito = new CarritoWindow(launcher) { Owner = this };

            ventanaCarrito.Closed += (_, _) =>
            {
                ventanaCarrito = null;

                if (IsVisible)
                {
                    Activate();
                }
            };

            ventanaCarrito.Show();
        }

        // ───────────────────────── Interfaz natural: voz (Práctica 4) ─────────────────────────

        private void Voz_Click(object sender, RoutedEventArgs e)
        {
            AlternarVoz();
        }

        private void AlternarVoz()
        {
            if (voz.Activo)
            {
                voz.Detener();
                MostrarBurbujaVoz(TipoBurbuja.Info, "Control por voz", "Desactivado", "Pulsa el micrófono (o Ctrl + M) para volver a activarlo.");
            }
            else
            {
                IniciarVoz();
            }
        }

        private void IniciarVoz()
        {
            if (inicio is not null)
            {
                voz.ActualizarJuegos(inicio.Catalogo.Select(j => j.Titulo));
            }

            if (voz.Iniciar())
            {
                MostrarBurbujaVoz(TipoBurbuja.Info, "Control por voz activado", "Te escucho",
                    voz.Advertencia ?? "Di «ayuda» para saber qué órdenes puedes usar.");
            }
            else
            {
                MostrarBurbujaVoz(TipoBurbuja.Error, "Control por voz no disponible", "No se puede usar el micrófono",
                    voz.Problema ?? "");
            }
        }

        private void Inicio_CatalogoCargado(object? sender, IReadOnlyList<JuegoCatalogo> juegos)
        {
            voz.ActualizarJuegos(juegos.Select(j => j.Titulo));
        }

        // Icono del micrófono: verde = escuchando, gris = desactivado, ámbar = no disponible.
        private void Voz_EstadoCambiado(object? sender, EventArgs e)
        {
            string clave = voz.Activo ? "SuccessBrush" : voz.Problema is null ? "TextMutedBrush" : "WarningBrush";
            VozPunto.Fill = (Brush)FindResource(clave);
            VozIcono.Opacity = voz.Activo ? 1 : 0.55;

            BotonVoz.ToolTip = voz.Activo
                ? "Control por voz: escuchando (Ctrl + M para desactivarlo).\nDi «ayuda» para ver las órdenes."
                : voz.Problema ?? "Control por voz desactivado (Ctrl + M para activarlo).";
        }

        // TC 01 / TC 02: se ha reconocido una orden → se indica en pantalla, se ejecuta y se responde hablando.
        private void Voz_OrdenReconocida(object? sender, OrdenVoz orden)
        {
            string respuesta = EjecutarOrden(orden);

            MostrarBurbujaVoz(TipoBurbuja.Exito, $"Orden reconocida · {orden.ConfianzaTexto}", $"«{orden.Texto}»", respuesta);
            voz.Hablar(respuesta);
        }

        // TC 03: lo que se ha dicho no es ninguna orden → mensaje y ninguna acción.
        private void Voz_InteraccionNoReconocida(object? sender, string texto)
        {
            MostrarBurbujaVoz(TipoBurbuja.Error, "Interacción no reconocida",
                "No corresponde a ninguna orden",
                "No se ha hecho ninguna acción. Di «ayuda» para ver las órdenes disponibles.");

            voz.Hablar("No te he entendido.");
        }

        /// <summary>
        /// Ejecuta en el catálogo la acción de la orden de voz y devuelve la respuesta que se dirá.
        /// </summary>
        private string EjecutarOrden(OrdenVoz orden)
        {
            Carrito carrito = launcher.Carrito;

            switch (orden.Accion)
            {
                case AccionVoz.AbrirCarrito:
                    AbrirCarrito();
                    return carrito.EstaVacio
                        ? "Abro el carrito. Está vacío."
                        : $"Abro el carrito: {carrito.CantidadTexto}, total {Hablado(carrito.Total)}.";

                case AccionVoz.CerrarCarrito:
                    if (ventanaCarrito is null)
                    {
                        return "El carrito no está abierto.";
                    }

                    ventanaCarrito.Close();
                    return "Cierro el carrito.";

                case AccionVoz.VaciarCarrito:
                    if (carrito.EstaVacio)
                    {
                        return "El carrito ya está vacío.";
                    }

                    launcher.VaciarCarrito();
                    return "He vaciado el carrito.";

                case AccionVoz.Total:
                    return carrito.EstaVacio
                        ? "El carrito está vacío."
                        : $"Llevas {carrito.CantidadTexto}. Total: {Hablado(carrito.Total)}.";

                case AccionVoz.Quitar:
                    return QuitarDelCarrito(carrito.Lineas.FirstOrDefault(l =>
                        string.Equals(l.Titulo, orden.Juego, StringComparison.CurrentCultureIgnoreCase)), orden.Juego);

                case AccionVoz.Ayuda:
                    return "Puedes decir: buscar y el nombre de un juego, siguiente, anterior, juego tres, " +
                           "añadir al carrito, ver detalle, ver carrito, quitar del carrito, vaciar carrito, total o mostrar todos.";

                case AccionVoz.DesactivarVoz:
                    voz.Detener();
                    return "Desactivo el control por voz. Pulsa el micrófono para volver a activarlo.";

                case AccionVoz.Inicio:
                    MostrarSeccion("Biblioteca");
                    return "Vamos al inicio.";
            }

            // El resto de órdenes trabajan sobre las tarjetas de la Home.
            MostrarSeccion("Biblioteca");

            if (inicio is null || inicio.Catalogo.Count == 0)
            {
                return "El catálogo no está cargado. Revisa la conexión con la base de datos.";
            }

            const string SinSeleccion = "Primero elige un juego: di siguiente, juego uno, o buscar y el nombre del juego.";
            TarjetaJuego? tarjeta;

            switch (orden.Accion)
            {
                case AccionVoz.Buscar:
                    tarjeta = inicio.Buscar(orden.Juego ?? "");
                    return tarjeta is null
                        ? $"No encuentro {orden.Juego}."
                        : $"He encontrado {tarjeta.Titulo} para {tarjeta.Plataforma}, {Hablado(tarjeta.Precio)}.";

                case AccionVoz.MostrarTodos:
                    inicio.MostrarTodos();
                    return $"Muestro los {inicio.Catalogo.Count} juegos del catálogo.";

                case AccionVoz.Siguiente:
                    return Describir(inicio.SeleccionarSiguiente());

                case AccionVoz.Anterior:
                    return Describir(inicio.SeleccionarAnterior());

                case AccionVoz.Seleccionar:
                    tarjeta = inicio.SeleccionarNumero(orden.Numero ?? 0);
                    return tarjeta is null ? $"No hay juego número {orden.Numero}." : Describir(tarjeta);

                case AccionVoz.VerDetalle:
                    tarjeta = inicio.TarjetaSeleccionada;
                    return tarjeta is null ? SinSeleccion : $"{tarjeta.Titulo}. {inicio.MostrarDetalle(tarjeta)}";

                case AccionVoz.Anadir:
                    return AnadirAlCarrito(inicio.SeleccionarJuego(orden.Juego ?? ""), SinSeleccion);

                case AccionVoz.AnadirSeleccionado:
                    return AnadirAlCarrito(inicio.TarjetaSeleccionada, SinSeleccion);

                case AccionVoz.QuitarSeleccionado:
                    tarjeta = inicio.TarjetaSeleccionada;

                    if (tarjeta is null)
                    {
                        return SinSeleccion;
                    }

                    return QuitarDelCarrito(carrito.Lineas.FirstOrDefault(l => l.JuegoId == tarjeta.JuegoId), tarjeta.Titulo);

                default:
                    return "";
            }
        }

        // Se usa el mismo camino que el botón: la tarjeta lanza su evento AgregadoAlCarrito.
        private string AnadirAlCarrito(TarjetaJuego? tarjeta, string sinSeleccion)
        {
            if (tarjeta is null)
            {
                return sinSeleccion;
            }

            if (tarjeta.EnCarrito)
            {
                return $"{tarjeta.Titulo} ya está en el carrito.";
            }

            tarjeta.AgregarAlCarrito();

            return $"He añadido {tarjeta.Titulo} al carrito. Llevas {launcher.Carrito.CantidadTexto}, " +
                   $"total {Hablado(launcher.Carrito.Total)}.";
        }

        private string QuitarDelCarrito(LineaCarrito? linea, string? titulo)
        {
            if (linea is null)
            {
                return $"{titulo} no está en el carrito.";
            }

            launcher.QuitarDelCarrito(linea.JuegoId);
            return $"He quitado {linea.Titulo} del carrito. Total: {Hablado(launcher.Carrito.Total)}.";
        }

        private static string Describir(TarjetaJuego? tarjeta) =>
            tarjeta is null
                ? "No hay juegos en el catálogo."
                : $"{tarjeta.Titulo}, para {tarjeta.Plataforma}, {Hablado(tarjeta.Precio)}" +
                  (tarjeta.EnCarrito ? ". Ya está en el carrito." : ".");

        // 39,99 → "39,99 euros" (así lo lee bien la voz en español).
        private static string Hablado(decimal importe) =>
            importe == 0 ? "gratis" : importe.ToString("0.##", Es) + " euros";

        private enum TipoBurbuja
        {
            Info,
            Exito,
            Error
        }

        private void MostrarBurbujaVoz(TipoBurbuja tipo, string titulo, string frase, string respuesta)
        {
            (string color, string fondo, string glifo) = tipo switch
            {
                TipoBurbuja.Exito => ("SuccessBrush", "SuccessSoftBrush", "\uE720"),
                TipoBurbuja.Error => ("DangerBrush", "DangerSoftBrush", "\uE7BA"),
                _ => ("AccentLightBrush", "AccentSoftBrush", "\uE720")
            };

            Brush brochaColor = (Brush)FindResource(color);

            VozBurbujaTitulo.Text = titulo;
            VozBurbujaTitulo.Foreground = brochaColor;
            VozBurbujaFrase.Text = frase;
            VozBurbujaRespuesta.Text = respuesta;
            VozBurbujaRespuesta.Visibility = string.IsNullOrEmpty(respuesta) ? Visibility.Collapsed : Visibility.Visible;
            VozBurbujaIcono.Text = glifo;
            VozBurbujaIcono.Foreground = brochaColor;
            VozBurbujaFondoIcono.Background = (Brush)FindResource(fondo);

            var suave = new CubicEase { EasingMode = EasingMode.EaseOut };

            var opacidad = new DoubleAnimationUsingKeyFrames();
            opacidad.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(200)), suave));
            opacidad.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(5000))));
            opacidad.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(5400)), suave));

            VozBurbuja.BeginAnimation(OpacityProperty, opacidad);
            VozBurbujaShift.BeginAnimation(
                TranslateTransform.YProperty,
                new DoubleAnimation(-10, 0, TimeSpan.FromMilliseconds(260)) { EasingFunction = suave });
        }

        // ───────────────────────── Sesión ─────────────────────────

        private void CerrarSesion_Click(object sender, RoutedEventArgs e)
        {
            CerrarSesion();
        }

        private void CerrarSesion()
        {
            // Crear y mostrar nuevamente el login.
            F_Login login = new F_Login();

            login.Show();

            // Cerrar la ventana del catálogo (y el juego, si está abierto).
            Close();
        }
    }
}
