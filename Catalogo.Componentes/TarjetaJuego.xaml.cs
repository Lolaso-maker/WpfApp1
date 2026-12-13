using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Catalogo.Componentes
{
    /// <summary>
    /// Componente visual reutilizable que muestra un videojuego del catálogo:
    /// carátula, título, plataforma y precio, con un botón «Añadir al carrito».
    /// <para>
    /// Eventos propios:
    /// <list type="bullet">
    /// <item><see cref="AgregadoAlCarrito"/>: al pulsar «Añadir al carrito» (datos en un <see cref="CarritoEventArgs"/>).</item>
    /// <item><see cref="VerDetalle"/>: al hacer clic en la carátula.</item>
    /// </list>
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent(nameof(AgregadoAlCarrito))]
    [DefaultProperty(nameof(Titulo))]
    [Description("Tarjeta de un videojuego con carátula, título, plataforma, precio y botón «Añadir al carrito».")]
    public partial class TarjetaJuego : UserControl
    {
        // Categoría en la que aparecen las propiedades y eventos en la ventana Propiedades.
        private const string Categoria = "Juego";

        private const string TituloPorDefecto = "Título del juego";
        private const string PlataformaPorDefecto = "PC";
        private const string TextoBotonPorDefecto = "Añadir al carrito";

        private static readonly CultureInfo Es = new("es-ES");

        // Color de acento por defecto (el morado de GameStation). Se congela porque se comparte.
        private static readonly Brush AcentoPorDefecto = CrearAcentoPorDefecto();

        /// <summary>
        /// Crea una tarjeta con los valores por defecto (sin juego asignado).
        /// </summary>
        public TarjetaJuego()
        {
            InitializeComponent();

            // Los enlaces del XAML ({Binding Titulo}...) leen las propiedades de esta tarjeta.
            // Se asigna al Border interior para no pisar el DataContext que ponga quien use el control.
            Marco.DataContext = this;
        }


        // ═══════════════════════════ PROPIEDADES ═══════════════════════════

        /// <summary>Identifica la propiedad de dependencia <see cref="JuegoId"/>.</summary>
        public static readonly DependencyProperty JuegoIdProperty =
            DependencyProperty.Register(
                nameof(JuegoId), typeof(int), typeof(TarjetaJuego),
                new PropertyMetadata(0));

        /// <summary>Identificador del juego en la base de datos (columna id de la tabla Juegos). Por defecto 0.</summary>
        [Category(Categoria)]
        [Description("Identificador del juego en la base de datos (columna id de la tabla Juegos).")]
        [DefaultValue(0)]
        public int JuegoId
        {
            get => (int)GetValue(JuegoIdProperty);
            set => SetValue(JuegoIdProperty, value);
        }


        /// <summary>Identifica la propiedad de dependencia <see cref="Titulo"/>.</summary>
        public static readonly DependencyProperty TituloProperty =
            DependencyProperty.Register(
                nameof(Titulo), typeof(string), typeof(TarjetaJuego),
                new PropertyMetadata(TituloPorDefecto, null, CoercerTexto));

        /// <summary>Título del juego. Por defecto «Título del juego».</summary>
        [Category(Categoria)]
        [Description("Título del juego que se muestra debajo de la carátula.")]
        [DefaultValue(TituloPorDefecto)]
        public string Titulo
        {
            get => (string)GetValue(TituloProperty);
            set => SetValue(TituloProperty, value);
        }


        /// <summary>Identifica la propiedad de dependencia <see cref="Plataforma"/>.</summary>
        public static readonly DependencyProperty PlataformaProperty =
            DependencyProperty.Register(
                nameof(Plataforma), typeof(string), typeof(TarjetaJuego),
                new PropertyMetadata(PlataformaPorDefecto, null, CoercerTexto));

        /// <summary>Plataforma del juego (PC, PlayStation 5, Nintendo Switch...). Por defecto «PC».</summary>
        [Category(Categoria)]
        [Description("Plataforma del juego (PC, PlayStation 5, Xbox Series X|S, Nintendo Switch...).")]
        [DefaultValue(PlataformaPorDefecto)]
        public string Plataforma
        {
            get => (string)GetValue(PlataformaProperty);
            set => SetValue(PlataformaProperty, value);
        }


        /// <summary>Identifica la propiedad de dependencia <see cref="Precio"/>.</summary>
        public static readonly DependencyProperty PrecioProperty =
            DependencyProperty.Register(
                nameof(Precio), typeof(decimal), typeof(TarjetaJuego),
                new PropertyMetadata(0m, PrecioCambiado, CoercerPrecio));

        /// <summary>Precio en euros. Por defecto 0 (se muestra «Gratis»). Los valores negativos se corrigen a 0.</summary>
        [Category(Categoria)]
        [Description("Precio del juego en euros. Con 0 la tarjeta muestra «Gratis». No admite valores negativos.")]
        [DefaultValue(typeof(decimal), "0")]
        public decimal Precio
        {
            get => (decimal)GetValue(PrecioProperty);
            set => SetValue(PrecioProperty, value);
        }


        private static readonly DependencyPropertyKey PrecioTextoPropertyKey =
            DependencyProperty.RegisterReadOnly(
                nameof(PrecioTexto), typeof(string), typeof(TarjetaJuego),
                new PropertyMetadata(FormatearPrecio(0m)));

        /// <summary>Identifica la propiedad de solo lectura <see cref="PrecioTexto"/>.</summary>
        public static readonly DependencyProperty PrecioTextoProperty = PrecioTextoPropertyKey.DependencyProperty;

        /// <summary>Precio con formato español («39,99 €» o «Gratis»). Solo lectura: se calcula a partir de <see cref="Precio"/>.</summary>
        [Category(Categoria)]
        [Description("Precio con formato (solo lectura).")]
        public string PrecioTexto => (string)GetValue(PrecioTextoProperty);


        /// <summary>Identifica la propiedad de dependencia <see cref="Caratula"/>.</summary>
        public static readonly DependencyProperty CaratulaProperty =
            DependencyProperty.Register(
                nameof(Caratula), typeof(ImageSource), typeof(TarjetaJuego),
                new PropertyMetadata(null));

        /// <summary>Imagen de la carátula. Por defecto null: se muestra una carátula genérica.</summary>
        [Category(Categoria)]
        [Description("Imagen de la carátula del juego. Si no se asigna, se muestra una carátula genérica.")]
        [DefaultValue(null)]
        public ImageSource? Caratula
        {
            get => (ImageSource?)GetValue(CaratulaProperty);
            set => SetValue(CaratulaProperty, value);
        }


        /// <summary>Identifica la propiedad de dependencia <see cref="EnCarrito"/>.</summary>
        public static readonly DependencyProperty EnCarritoProperty =
            DependencyProperty.Register(
                nameof(EnCarrito), typeof(bool), typeof(TarjetaJuego),
                new PropertyMetadata(false));

        /// <summary>
        /// true si el juego ya está en el carrito: el botón pasa a «En el carrito» y no se puede volver a pulsar.
        /// Por defecto false. La asigna la aplicación que usa la tarjeta.
        /// </summary>
        [Category(Categoria)]
        [Description("Indica si el juego ya está en el carrito (el botón cambia a «En el carrito» y se desactiva).")]
        [DefaultValue(false)]
        public bool EnCarrito
        {
            get => (bool)GetValue(EnCarritoProperty);
            set => SetValue(EnCarritoProperty, value);
        }


        /// <summary>Identifica la propiedad de dependencia <see cref="Seleccionada"/>.</summary>
        public static readonly DependencyProperty SeleccionadaProperty =
            DependencyProperty.Register(
                nameof(Seleccionada), typeof(bool), typeof(TarjetaJuego),
                new PropertyMetadata(false));

        /// <summary>true para resaltar la tarjeta (por ejemplo, el juego elegido por voz). Por defecto false.</summary>
        [Category(Categoria)]
        [Description("Resalta la tarjeta con el color de acento (por ejemplo, el juego elegido con la interfaz natural).")]
        [DefaultValue(false)]
        public bool Seleccionada
        {
            get => (bool)GetValue(SeleccionadaProperty);
            set => SetValue(SeleccionadaProperty, value);
        }


        /// <summary>Identifica la propiedad de dependencia <see cref="TextoBoton"/>.</summary>
        public static readonly DependencyProperty TextoBotonProperty =
            DependencyProperty.Register(
                nameof(TextoBoton), typeof(string), typeof(TarjetaJuego),
                new PropertyMetadata(TextoBotonPorDefecto, null, CoercerTexto));

        /// <summary>Texto del botón. Por defecto «Añadir al carrito».</summary>
        [Category(Categoria)]
        [Description("Texto del botón de compra.")]
        [DefaultValue(TextoBotonPorDefecto)]
        public string TextoBoton
        {
            get => (string)GetValue(TextoBotonProperty);
            set => SetValue(TextoBotonProperty, value);
        }


        /// <summary>Identifica la propiedad de dependencia <see cref="ColorAcento"/>.</summary>
        public static readonly DependencyProperty ColorAcentoProperty =
            DependencyProperty.Register(
                nameof(ColorAcento), typeof(Brush), typeof(TarjetaJuego),
                new PropertyMetadata(AcentoPorDefecto));

        /// <summary>Color del botón y del resaltado. Por defecto morado (#7C5CFC).</summary>
        [Category(Categoria)]
        [Description("Color del botón «Añadir al carrito» y del borde cuando la tarjeta está seleccionada.")]
        public Brush ColorAcento
        {
            get => (Brush)GetValue(ColorAcentoProperty);
            set => SetValue(ColorAcentoProperty, value);
        }


        // ═══════════════════════════ EVENTOS ═══════════════════════════

        /// <summary>Identifica el evento enrutado <see cref="AgregadoAlCarrito"/>.</summary>
        public static readonly RoutedEvent AgregadoAlCarritoEvent =
            EventManager.RegisterRoutedEvent(
                nameof(AgregadoAlCarrito), RoutingStrategy.Bubble,
                typeof(CarritoEventHandler), typeof(TarjetaJuego));

        /// <summary>
        /// Se produce cuando el usuario pide añadir el juego al carrito (botón o <see cref="AgregarAlCarrito"/>).
        /// Los datos del juego viajan en el <see cref="CarritoEventArgs"/>.
        /// </summary>
        [Category(Categoria)]
        [Description("Se produce al pulsar «Añadir al carrito». Lleva los datos del juego en un CarritoEventArgs.")]
        public event CarritoEventHandler AgregadoAlCarrito
        {
            add => AddHandler(AgregadoAlCarritoEvent, value);
            remove => RemoveHandler(AgregadoAlCarritoEvent, value);
        }


        /// <summary>Identifica el evento enrutado <see cref="VerDetalle"/>.</summary>
        public static readonly RoutedEvent VerDetalleEvent =
            EventManager.RegisterRoutedEvent(
                nameof(VerDetalle), RoutingStrategy.Bubble,
                typeof(RoutedEventHandler), typeof(TarjetaJuego));

        /// <summary>Se produce al hacer clic en la carátula para ver el detalle del juego.</summary>
        [Category(Categoria)]
        [Description("Se produce al hacer clic en la carátula para ver el detalle del juego.")]
        public event RoutedEventHandler VerDetalle
        {
            add => AddHandler(VerDetalleEvent, value);
            remove => RemoveHandler(VerDetalleEvent, value);
        }


        // ═══════════════════════════ MÉTODOS ═══════════════════════════

        /// <summary>
        /// Lanza el evento <see cref="AgregadoAlCarrito"/> con los datos del juego, igual que el botón.
        /// Permite añadir el juego desde código (por ejemplo, con una orden de voz).
        /// </summary>
        /// <returns>false si el juego ya estaba en el carrito (no se lanza el evento).</returns>
        public bool AgregarAlCarrito()
        {
            if (EnCarrito)
            {
                return false;
            }

            OnAgregadoAlCarrito(new CarritoEventArgs(
                AgregadoAlCarritoEvent, this, JuegoId, Titulo, Plataforma, Precio, Caratula));

            return true;
        }

        /// <summary>Lanza el evento <see cref="AgregadoAlCarrito"/>. Las clases derivadas pueden ampliarlo.</summary>
        protected virtual void OnAgregadoAlCarrito(CarritoEventArgs e)
        {
            RaiseEvent(e);
        }

        /// <summary>Lanza el evento <see cref="VerDetalle"/>.</summary>
        protected virtual void OnVerDetalle()
        {
            RaiseEvent(new RoutedEventArgs(VerDetalleEvent, this));
        }

        private void BotonAnadir_Click(object sender, RoutedEventArgs e)
        {
            AgregarAlCarrito();
        }

        private void Caratula_Click(object sender, RoutedEventArgs e)
        {
            OnVerDetalle();
        }


        // ═══════════════════════════ AUXILIARES ═══════════════════════════

        // Un texto nulo se sustituye por cadena vacía (evita errores en los enlaces).
        private static object CoercerTexto(DependencyObject d, object? valor) => valor ?? "";

        // El precio nunca puede ser negativo.
        private static object CoercerPrecio(DependencyObject d, object valor) =>
            valor is decimal precio && precio < 0 ? 0m : valor;

        private static void PrecioCambiado(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((TarjetaJuego)d).SetValue(PrecioTextoPropertyKey, FormatearPrecio((decimal)e.NewValue));
        }

        private static string FormatearPrecio(decimal precio) =>
            precio == 0 ? "Gratis" : precio.ToString("0.00", Es) + " €";

        private static Brush CrearAcentoPorDefecto()
        {
            var brocha = new SolidColorBrush(Color.FromRgb(0x7C, 0x5C, 0xFC));
            brocha.Freeze();
            return brocha;
        }
    }
}
