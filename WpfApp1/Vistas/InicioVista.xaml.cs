using System.Collections.Specialized;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Catalogo.Componentes;
using MySql.Data.MySqlClient;
using WpfApp1.Buscaminas;
using WpfApp1.Datos;
using WpfApp1.Modelos;

namespace WpfApp1.Vistas
{
    /// <summary>
    /// Home del launcher (sección Biblioteca).
    /// Práctica 4: carga los juegos de la tabla Juegos y crea una TarjetaJuego por cada uno.
    /// También ofrece métodos para manejar el catálogo con la voz (buscar, seleccionar...).
    /// </summary>
    public partial class InicioVista : UserControl
    {
        // Columnas de la cuadrícula de juegos (se adapta al ancho).
        public static readonly DependencyProperty ColumnasProperty =
            DependencyProperty.Register(nameof(Columnas), typeof(int), typeof(InicioVista), new PropertyMetadata(4));

        private static readonly CultureInfo Es = new("es-ES");

        // Tarjetas creadas, en el mismo orden que el catálogo.
        private readonly List<TarjetaJuego> tarjetas = new();

        private List<JuegoCatalogo> catalogo = new();
        private bool cargando;

        // Juego resaltado (por voz o al pulsar su carátula) y búsqueda hecha con la voz.
        private int? idSeleccionado;
        private string? filtro;

        private Carrito? carritoSuscrito;

        public InicioVista()
        {
            InitializeComponent();

            Loaded += InicioVista_Loaded;
            Unloaded += InicioVista_Unloaded;
        }

        /// <summary>
        /// Se ha leído el catálogo de la base de datos (la ventana principal actualiza
        /// con los títulos la gramática del control por voz).
        /// </summary>
        public event EventHandler<IReadOnlyList<JuegoCatalogo>>? CatalogoCargado;

        public int Columnas
        {
            get => (int)GetValue(ColumnasProperty);
            set => SetValue(ColumnasProperty, value);
        }

        private Launcher? Datos => DataContext as Launcher;


        // ═══════════════════════════ CARGA DEL CATÁLOGO ═══════════════════════════

        // Cada vez que se vuelve a la Home se vuelve a leer la tabla Juegos
        // (así aparece un juego insertado en MySQL con la aplicación abierta: TC 05).
        private async void InicioVista_Loaded(object sender, RoutedEventArgs e)
        {
            SuscribirCarrito();
            await CargarCatalogoAsync();
        }

        private void InicioVista_Unloaded(object sender, RoutedEventArgs e)
        {
            DesuscribirCarrito();
        }

        /// <summary>
        /// Lee los juegos de MySQL y, si han cambiado, vuelve a crear las tarjetas.
        /// </summary>
        public async Task CargarCatalogoAsync()
        {
            if (cargando)
            {
                return;
            }

            cargando = true;

            if (tarjetas.Count == 0)
            {
                MostrarEstado("", "Cargando el catálogo…", "Leyendo los juegos de la base de datos.", error: false);
            }

            try
            {
                List<JuegoCatalogo> juegos = await JuegoRepositorio.ObtenerJuegosAsync();

                if (!juegos.SequenceEqual(catalogo) || tarjetas.Count != juegos.Count)
                {
                    CrearTarjetas(juegos);
                }
                else
                {
                    ActualizarEstadoTarjetas();
                }

                if (juegos.Count == 0)
                {
                    MostrarEstado("", "Todavía no hay juegos en el catálogo",
                        "Inserta juegos en la tabla Juegos (script database.sql) y pulsa «Actualizar».", error: false);
                }
                else
                {
                    EstadoCatalogo.Visibility = Visibility.Collapsed;
                }

                CatalogoCargado?.Invoke(this, catalogo);
            }
            catch (MySqlException ex)
            {
                MostrarErrorBaseDatos(ex);
            }
            catch (Exception ex)
            {
                MostrarEstado("", "No se ha podido cargar el catálogo", ex.Message, error: true);
            }
            finally
            {
                cargando = false;
            }
        }

        // Una TarjetaJuego por cada juego, dentro del WrapPanel (equivalente WPF del FlowLayoutPanel).
        private void CrearTarjetas(List<JuegoCatalogo> juegos)
        {
            foreach (TarjetaJuego vieja in tarjetas)
            {
                vieja.AgregadoAlCarrito -= Tarjeta_AgregadoAlCarrito;
                vieja.VerDetalle -= Tarjeta_VerDetalle;
            }

            tarjetas.Clear();
            PanelCatalogo.Children.Clear();

            Carrito? carrito = Datos?.Carrito;

            foreach (JuegoCatalogo juego in juegos)
            {
                TarjetaJuego tarjeta = new TarjetaJuego
                {
                    JuegoId = juego.Id,
                    Titulo = juego.Titulo,
                    Plataforma = juego.Plataforma,
                    Precio = juego.Precio,
                    Caratula = Caratulas.Cargar(juego.Caratula),
                    EnCarrito = carrito?.Contiene(juego.Id) == true,
                    Tag = juego
                };

                // El catálogo se suscribe a los eventos propios del componente.
                tarjeta.AgregadoAlCarrito += Tarjeta_AgregadoAlCarrito;
                tarjeta.VerDetalle += Tarjeta_VerDetalle;

                tarjetas.Add(tarjeta);
                PanelCatalogo.Children.Add(tarjeta);
            }

            catalogo = juegos;
            AplicarFiltro();
        }

        private void MostrarErrorBaseDatos(MySqlException ex)
        {
            bool sinConexion = ex.Number == DatabaseHelper.ErrorSinConexion ||
                               ex.InnerException is System.Net.Sockets.SocketException;

            (string titulo, string texto) = sinConexion
                ? ("No se puede conectar con MySQL",
                   "Comprueba que el servicio de MySQL está iniciado y pulsa «Reintentar».")
                : ex.Number switch
                {
                    JuegoRepositorio.ErrorTablaNoExiste =>
                        ("Falta la tabla Juegos",
                         "Ejecuta el script database.sql de la Práctica 4 en MySQL Workbench y pulsa «Reintentar»."),
                    JuegoRepositorio.ErrorSinPermiso =>
                        ("El usuario catalogo_app no puede leer la tabla Juegos",
                         "Ejecuta el script database.sql (da permiso SELECT sobre Juegos) y pulsa «Reintentar»."),
                    _ => ("Error al leer el catálogo", $"MySQL {ex.Number}: {ex.Message}")
                };

            MostrarEstado("", titulo, texto, error: true);
        }

        private void MostrarEstado(string glifo, string titulo, string texto, bool error)
        {
            EstadoCatalogoIcono.Text = glifo;
            EstadoCatalogoTitulo.Text = titulo;
            EstadoCatalogoTexto.Text = texto;

            EstadoCatalogoIcono.Foreground = (System.Windows.Media.Brush)FindResource(error ? "DangerBrush" : "AccentLightBrush");
            EstadoCatalogoFondoIcono.Background = (System.Windows.Media.Brush)FindResource(error ? "DangerSoftBrush" : "AccentSoftBrush");
            BotonReintentar.Visibility = error ? Visibility.Visible : Visibility.Collapsed;

            EstadoCatalogo.Visibility = Visibility.Visible;
        }

        private void Actualizar_Click(object sender, RoutedEventArgs e)
        {
            _ = CargarCatalogoAsync();
        }


        // ═══════════════════════════ EVENTOS DE LAS TARJETAS ═══════════════════════════

        // Evento propio del componente: el usuario quiere añadir el juego al carrito.
        private void Tarjeta_AgregadoAlCarrito(object sender, CarritoEventArgs e)
        {
            e.Handled = true;

            Datos?.AgregarAlCarrito(new LineaCarrito(e.JuegoId, e.Titulo, e.Plataforma, e.Precio, e.Caratula));
            // El contador y el total de la barra superior se actualizan solos (enlazados a Carrito).
            // EnCarrito de la tarjeta lo actualiza Carrito_Cambiado.
        }

        // Evento propio del componente: clic en la carátula.
        private void Tarjeta_VerDetalle(object sender, RoutedEventArgs e)
        {
            e.Handled = true;

            if (sender is TarjetaJuego tarjeta)
            {
                Seleccionar(tarjeta);
                MostrarDetalle(tarjeta);
            }
        }

        /// <summary>Muestra en un aviso la ficha del juego (género, plataforma, precio y descripción).</summary>
        public string MostrarDetalle(TarjetaJuego tarjeta)
        {
            string ficha = tarjeta.Tag is JuegoCatalogo juego
                ? $"{juego.Genero ?? "Juego"} · {juego.Plataforma} · {tarjeta.PrecioTexto}. {juego.Descripcion}"
                : $"{tarjeta.Plataforma} · {tarjeta.PrecioTexto}";

            Datos?.MostrarAviso("", tarjeta.Titulo, ficha);
            return ficha;
        }


        // ═══════════════════════════ CARRITO ═══════════════════════════

        private void SuscribirCarrito()
        {
            Carrito? carrito = Datos?.Carrito;

            if (ReferenceEquals(carrito, carritoSuscrito))
            {
                ActualizarEstadoTarjetas();
                return;
            }

            DesuscribirCarrito();

            if (carrito is not null)
            {
                carrito.Lineas.CollectionChanged += Carrito_Cambiado;
                carritoSuscrito = carrito;
            }

            ActualizarEstadoTarjetas();
        }

        private void DesuscribirCarrito()
        {
            if (carritoSuscrito is not null)
            {
                carritoSuscrito.Lineas.CollectionChanged -= Carrito_Cambiado;
                carritoSuscrito = null;
            }
        }

        private void Carrito_Cambiado(object? sender, NotifyCollectionChangedEventArgs e)
        {
            ActualizarEstadoTarjetas();
        }

        // Marca «En el carrito» las tarjetas cuyos juegos están en el carrito.
        private void ActualizarEstadoTarjetas()
        {
            Carrito? carrito = Datos?.Carrito;

            foreach (TarjetaJuego tarjeta in tarjetas)
            {
                tarjeta.EnCarrito = carrito?.Contiene(tarjeta.JuegoId) == true;
            }
        }


        // ═══════════════════════════ CATÁLOGO DESDE LA VOZ ═══════════════════════════

        public IReadOnlyList<JuegoCatalogo> Catalogo => catalogo;

        public TarjetaJuego? TarjetaSeleccionada =>
            idSeleccionado is int id ? tarjetas.FirstOrDefault(t => t.JuegoId == id) : null;

        private IEnumerable<TarjetaJuego> TarjetasVisibles =>
            tarjetas.Where(t => t.Visibility == Visibility.Visible);

        public TarjetaJuego? BuscarTarjeta(string titulo) =>
            tarjetas.FirstOrDefault(t => string.Equals(t.Titulo, titulo, StringComparison.CurrentCultureIgnoreCase));

        /// <summary>
        /// Deja visibles solo los juegos cuyo título contiene el texto y selecciona el primero.
        /// </summary>
        public TarjetaJuego? Buscar(string texto)
        {
            filtro = string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
            idSeleccionado = null;
            AplicarFiltro();

            TarjetaJuego? primera = TarjetasVisibles.FirstOrDefault();
            Seleccionar(primera);
            return primera;
        }

        public void MostrarTodos()
        {
            filtro = null;
            AplicarFiltro();
            TarjetaSeleccionada?.BringIntoView();
        }

        /// <summary>Selecciona el juego por su título (si estaba oculto por una búsqueda, se quita la búsqueda).</summary>
        public TarjetaJuego? SeleccionarJuego(string titulo)
        {
            TarjetaJuego? tarjeta = BuscarTarjeta(titulo);

            if (tarjeta is not null && tarjeta.Visibility != Visibility.Visible)
            {
                filtro = null;
                AplicarFiltro();
            }

            Seleccionar(tarjeta);
            return tarjeta;
        }

        public TarjetaJuego? SeleccionarSiguiente() => Mover(+1);

        public TarjetaJuego? SeleccionarAnterior() => Mover(-1);

        /// <summary>Selecciona el juego número <paramref name="numero"/> (empezando en 1) de los que se ven.</summary>
        public TarjetaJuego? SeleccionarNumero(int numero)
        {
            List<TarjetaJuego> visibles = TarjetasVisibles.ToList();

            if (numero < 1 || numero > visibles.Count)
            {
                return null;
            }

            Seleccionar(visibles[numero - 1]);
            return visibles[numero - 1];
        }

        private TarjetaJuego? Mover(int paso)
        {
            List<TarjetaJuego> visibles = TarjetasVisibles.ToList();

            if (visibles.Count == 0)
            {
                return null;
            }

            int actual = visibles.FindIndex(t => t.JuegoId == idSeleccionado);

            int siguiente = actual < 0
                ? (paso > 0 ? 0 : visibles.Count - 1)
                : (actual + paso + visibles.Count) % visibles.Count;

            Seleccionar(visibles[siguiente]);
            return visibles[siguiente];
        }

        private void Seleccionar(TarjetaJuego? tarjeta)
        {
            idSeleccionado = tarjeta?.JuegoId;

            foreach (TarjetaJuego t in tarjetas)
            {
                t.Seleccionada = ReferenceEquals(t, tarjeta);
            }

            if (tarjeta is not null)
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => tarjeta.BringIntoView()));
            }
        }

        private void AplicarFiltro()
        {
            int visibles = 0;

            foreach (TarjetaJuego tarjeta in tarjetas)
            {
                bool visible = filtro is null || Contiene(tarjeta.Titulo, filtro);
                tarjeta.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
                tarjeta.Seleccionada = visible && tarjeta.JuegoId == idSeleccionado;

                if (visible)
                {
                    visibles++;
                }
            }

            ContadorCatalogo.Text = filtro is null ? $"{tarjetas.Count}" : $"{visibles} de {tarjetas.Count}";
            FiltroCatalogo.Visibility = filtro is null ? Visibility.Collapsed : Visibility.Visible;
            FiltroCatalogoTexto.Text = filtro is null ? "" : $"Búsqueda: «{filtro}»";
        }

        private void QuitarFiltro_Click(object sender, RoutedEventArgs e)
        {
            MostrarTodos();
        }

        // Sin distinguir mayúsculas ni tildes ("ultimo" = "Último").
        private static bool Contiene(string fuente, string valor) =>
            Es.CompareInfo.IndexOf(fuente, valor, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;


        // ═══════════════════════════ BIBLIOTECA (Prácticas anteriores) ═══════════════════════════

        private void Jugar_Click(object sender, RoutedEventArgs e)
        {
            Datos?.Jugar();
        }

        private void JugarDificultad_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement { Tag: Dificultad dificultad })
            {
                Datos?.Jugar(null, dificultad);
            }
        }

        private void Tienda_Click(object sender, RoutedEventArgs e)
        {
            Datos?.Navegar("Destacados");
        }

        private void Ordenar_Click(object sender, RoutedEventArgs e)
        {
            Datos?.CambiarOrden();
        }

        private void Categoria_Checked(object sender, RoutedEventArgs e)
        {
            if (Datos is not null && e.OriginalSource is RadioButton chip)
            {
                Datos.Categoria = chip.Content?.ToString() ?? "Todos";
            }
        }

        private void Juego_Click(object sender, RoutedEventArgs e)
        {
            if (e.OriginalSource is FrameworkElement { DataContext: Juego juego })
            {
                Datos?.Jugar(juego);
            }
        }

        private void Rejilla_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            int columnas = Math.Clamp((int)(e.NewSize.Width / 220), 2, 6);

            if (columnas != Columnas)
            {
                Columnas = columnas;
            }
        }
    }
}
