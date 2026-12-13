using System.Globalization;
using System.Speech.Recognition;
using System.Speech.Synthesis;
using System.Text;
using System.Windows.Threading;

namespace WpfApp1.InterfazNatural
{
    /// <summary>
    /// Interfaz natural por voz (UD2) con System.Speech.
    /// <para>
    /// Escucha continuamente el micrófono con una gramática de órdenes en español
    /// («ver carrito», «buscar Ciudad Neón», «añadir al carrito»...) y avisa con eventos:
    /// <list type="bullet">
    /// <item><see cref="OrdenReconocida"/>: se ha entendido una orden del catálogo.</item>
    /// <item><see cref="InteraccionNoReconocida"/>: se ha oído algo que no es ninguna orden.</item>
    /// </list>
    /// La respuesta hablada se da con <see cref="Hablar"/>.
    /// Los eventos siempre llegan en el hilo de la interfaz (se pueden tocar controles).
    /// </para>
    /// </summary>
    public sealed class ControlPorVoz : IDisposable
    {
        // Por debajo de esta confianza se considera que no se ha entendido la orden.
        public const float ConfianzaMinima = 0.5f;

        // Mientras la aplicación habla (y un poco después) no se escucha, para no reconocer su propia voz.
        private static readonly TimeSpan PausaTrasHablar = TimeSpan.FromMilliseconds(600);

        // Ruidos muy cortos (golpes, clics) no cuentan como interacción no reconocida.
        private static readonly TimeSpan DuracionMinimaRechazo = TimeSpan.FromMilliseconds(400);

        // Como mucho un aviso de «no reconocida» cada 2 segundos.
        private static readonly TimeSpan EsperaEntreRechazos = TimeSpan.FromSeconds(2);

        // Órdenes que no llevan el nombre de un juego.
        private static readonly (string Frase, AccionVoz Accion)[] OrdenesFijas =
        {
            ("ver carrito", AccionVoz.AbrirCarrito),
            ("ver el carrito", AccionVoz.AbrirCarrito),
            ("abrir carrito", AccionVoz.AbrirCarrito),
            ("abrir el carrito", AccionVoz.AbrirCarrito),
            ("mostrar carrito", AccionVoz.AbrirCarrito),
            ("cerrar carrito", AccionVoz.CerrarCarrito),
            ("cerrar el carrito", AccionVoz.CerrarCarrito),
            ("vaciar carrito", AccionVoz.VaciarCarrito),
            ("vaciar el carrito", AccionVoz.VaciarCarrito),
            ("añadir al carrito", AccionVoz.AnadirSeleccionado),
            ("añadir", AccionVoz.AnadirSeleccionado),
            ("comprar", AccionVoz.AnadirSeleccionado),
            ("comprar este juego", AccionVoz.AnadirSeleccionado),
            ("quitar del carrito", AccionVoz.QuitarSeleccionado),
            ("siguiente", AccionVoz.Siguiente),
            ("siguiente juego", AccionVoz.Siguiente),
            ("anterior", AccionVoz.Anterior),
            ("juego anterior", AccionVoz.Anterior),
            ("ver detalle", AccionVoz.VerDetalle),
            ("detalle", AccionVoz.VerDetalle),
            ("mostrar todos", AccionVoz.MostrarTodos),
            ("ver todos", AccionVoz.MostrarTodos),
            ("quitar búsqueda", AccionVoz.MostrarTodos),
            ("total", AccionVoz.Total),
            ("cuánto llevo", AccionVoz.Total),
            ("cuánto es", AccionVoz.Total),
            ("inicio", AccionVoz.Inicio),
            ("ir a inicio", AccionVoz.Inicio),
            ("volver", AccionVoz.Inicio),
            ("ayuda", AccionVoz.Ayuda),
            ("qué puedo decir", AccionVoz.Ayuda),
            ("desactivar voz", AccionVoz.DesactivarVoz)
        };

        private static readonly string[] Numeros =
        {
            "uno", "dos", "tres", "cuatro", "cinco", "seis", "siete", "ocho", "nueve", "diez",
            "once", "doce", "trece", "catorce", "quince", "dieciséis", "diecisiete", "dieciocho", "diecinueve", "veinte"
        };

        private readonly Dispatcher dispatcher = Dispatcher.CurrentDispatcher;

        private SpeechRecognitionEngine? motor;
        private SpeechSynthesizer? sintetizador;

        // Títulos del catálogo que entran en la gramática («buscar <título>»).
        private IReadOnlyList<string> juegos = Array.Empty<string>();

        // Frases que está diciendo el sintetizador y hasta cuándo no se escucha (ticks UTC).
        private int frasesPendientes;
        private long silencioHasta;

        private DateTime ultimoRechazo = DateTime.MinValue;
        private bool liberado;

        /// <summary>true mientras se está escuchando el micrófono.</summary>
        public bool Activo { get; private set; }

        /// <summary>Motivo por el que no se ha podido activar la voz (null si no hay problema).</summary>
        public string? Problema { get; private set; }

        /// <summary>Advertencia no grave (por ejemplo, que el reconocedor no es español).</summary>
        public string? Advertencia { get; private set; }

        /// <summary>Idioma del reconocedor en uso (null si no hay).</summary>
        public CultureInfo? Cultura => motor?.RecognizerInfo.Culture;

        /// <summary>Se ha reconocido una orden válida.</summary>
        public event EventHandler<OrdenVoz>? OrdenReconocida;

        /// <summary>Se ha oído algo que no corresponde a ninguna orden (lleva lo que se ha oído, si se sabe).</summary>
        public event EventHandler<string>? InteraccionNoReconocida;

        /// <summary>Ha cambiado <see cref="Activo"/> o <see cref="Problema"/>.</summary>
        public event EventHandler? EstadoCambiado;


        // ═══════════════════════════ ACTIVAR / DESACTIVAR ═══════════════════════════

        /// <summary>
        /// Empieza a escuchar. Devuelve false si no hay reconocedor de voz o micrófono
        /// (el motivo queda en <see cref="Problema"/>).
        /// </summary>
        public bool Iniciar()
        {
            if (liberado || Activo)
            {
                return Activo;
            }

            try
            {
                if (motor is null)
                {
                    CrearMotor();
                }

                motor!.RecognizeAsync(RecognizeMode.Multiple);
                Activo = true;
                Problema = null;
            }
            catch (Exception ex)
            {
                Activo = false;
                Problema = ex is VozNoDisponibleException
                    ? ex.Message
                    : "No se ha podido activar el reconocimiento de voz: " + ex.Message;

                motor?.Dispose();
                motor = null;
            }

            EstadoCambiado?.Invoke(this, EventArgs.Empty);
            return Activo;
        }

        /// <summary>Deja de escuchar (se puede volver a activar con <see cref="Iniciar"/>).</summary>
        public void Detener()
        {
            if (!Activo)
            {
                return;
            }

            try
            {
                motor?.RecognizeAsyncCancel();
            }
            catch (Exception)
            {
                // Si el motor ya estaba parado no pasa nada.
            }

            Activo = false;
            EstadoCambiado?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Cambia los títulos que se pueden nombrar («buscar Ciudad Neón»).
        /// Se llama cada vez que se carga el catálogo de la base de datos.
        /// </summary>
        public void ActualizarJuegos(IEnumerable<string> titulos)
        {
            List<string> nuevos = titulos
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Distinct(StringComparer.CurrentCultureIgnoreCase)
                .ToList();

            if (nuevos.SequenceEqual(juegos))
            {
                return;
            }

            juegos = nuevos;

            if (motor is null)
            {
                return;
            }

            if (Activo)
            {
                // Con el motor escuchando, las gramáticas se cambian en RecognizerUpdateReached.
                motor.RequestRecognizerUpdate();
            }
            else
            {
                RecargarGramatica();
            }
        }

        /// <summary>Respuesta hablada (corta la frase anterior si todavía se estaba diciendo).</summary>
        public void Hablar(string texto)
        {
            if (sintetizador is null || string.IsNullOrWhiteSpace(texto))
            {
                return;
            }

            try
            {
                sintetizador.SpeakAsyncCancelAll();
                Interlocked.Increment(ref frasesPendientes);
                sintetizador.SpeakAsync(texto);
            }
            catch (Exception)
            {
                Interlocked.Exchange(ref frasesPendientes, 0);
            }
        }

        public void Dispose()
        {
            if (liberado)
            {
                return;
            }

            liberado = true;
            Detener();

            if (motor is not null)
            {
                motor.SpeechRecognized -= Motor_SpeechRecognized;
                motor.SpeechRecognitionRejected -= Motor_SpeechRecognitionRejected;
                motor.RecognizerUpdateReached -= Motor_RecognizerUpdateReached;
                motor.Dispose();
                motor = null;
            }

            if (sintetizador is not null)
            {
                sintetizador.SpeakCompleted -= Sintetizador_SpeakCompleted;
                sintetizador.SpeakAsyncCancelAll();
                sintetizador.Dispose();
                sintetizador = null;
            }
        }


        // ═══════════════════════════ CREACIÓN ═══════════════════════════

        private void CrearMotor()
        {
            RecognizerInfo info = ElegirReconocedor()
                ?? throw new VozNoDisponibleException(
                    "Windows no tiene ningún reconocedor de voz instalado. Instala el idioma «Español (España)» " +
                    "con la característica «Reconocimiento de voz» (Configuración › Hora e idioma › Idioma y región).");

            SpeechRecognitionEngine nuevo = new SpeechRecognitionEngine(info);

            try
            {
                try
                {
                    nuevo.SetInputToDefaultAudioDevice();
                }
                catch (InvalidOperationException)
                {
                    throw new VozNoDisponibleException(
                        "No se encuentra ningún micrófono. Conecta uno (o revisa los permisos de micrófono de Windows) y vuelve a activar la voz.");
                }

                nuevo.SpeechRecognized += Motor_SpeechRecognized;
                nuevo.SpeechRecognitionRejected += Motor_SpeechRecognitionRejected;
                nuevo.RecognizerUpdateReached += Motor_RecognizerUpdateReached;
                nuevo.LoadGrammar(CrearGramatica(info.Culture));
            }
            catch
            {
                nuevo.Dispose();
                throw;
            }

            motor = nuevo;

            Advertencia = info.Culture.TwoLetterISOLanguageName == "es"
                ? null
                : $"No hay reconocedor de voz en español: se usa el de {info.Culture.DisplayName} y puede entender peor las órdenes.";

            CrearSintetizador(info.Culture);
        }

        // Prefiere español de España, después cualquier español y, si no hay, el primero instalado.
        private static RecognizerInfo? ElegirReconocedor()
        {
            var instalados = SpeechRecognitionEngine.InstalledRecognizers();

            return instalados.FirstOrDefault(r => r.Culture.Name == "es-ES")
                ?? instalados.FirstOrDefault(r => r.Culture.TwoLetterISOLanguageName == "es")
                ?? instalados.FirstOrDefault();
        }

        private void CrearSintetizador(CultureInfo cultura)
        {
            try
            {
                SpeechSynthesizer nuevo = new SpeechSynthesizer();
                nuevo.SetOutputToDefaultAudioDevice();

                // Una voz en español si la hay (Helena, Laura, Pablo...).
                InstalledVoice? voz = nuevo.GetInstalledVoices()
                    .Where(v => v.Enabled)
                    .OrderByDescending(v => v.VoiceInfo.Culture.Name == "es-ES")
                    .ThenByDescending(v => v.VoiceInfo.Culture.TwoLetterISOLanguageName == "es")
                    .ThenByDescending(v => v.VoiceInfo.Culture.Equals(cultura))
                    .FirstOrDefault();

                if (voz is not null)
                {
                    nuevo.SelectVoice(voz.VoiceInfo.Name);
                }

                nuevo.Rate = 1;
                nuevo.SpeakCompleted += Sintetizador_SpeakCompleted;
                sintetizador = nuevo;
            }
            catch (Exception)
            {
                // Sin voz de salida la aplicación sigue funcionando (solo responde por pantalla).
                sintetizador = null;
            }
        }

        private void RecargarGramatica()
        {
            if (motor is null)
            {
                return;
            }

            CultureInfo cultura = motor.RecognizerInfo.Culture;

            try
            {
                motor.UnloadAllGrammars();
                motor.LoadGrammar(CrearGramatica(cultura));
            }
            catch (Exception)
            {
                // Si algún título da problemas, al menos se cargan las órdenes fijas.
                juegos = Array.Empty<string>();

                try
                {
                    motor.UnloadAllGrammars();
                    motor.LoadGrammar(CrearGramatica(cultura));
                }
                catch (Exception)
                {
                }
            }
        }


        // ═══════════════════════════ GRAMÁTICA ═══════════════════════════

        /// <summary>
        /// Gramática de órdenes. Cada frase guarda en su semántica:
        /// «accion» (AccionVoz), y si procede «juego» (título) o «numero».
        /// </summary>
        private Grammar CrearGramatica(CultureInfo cultura)
        {
            Choices frases = new Choices();

            foreach (var (frase, accion) in OrdenesFijas)
            {
                frases.Add(Frase(cultura, frase, accion));
            }

            // «juego tres», «juego número tres»
            frases.Add(Frase(cultura, "juego", AccionVoz.Seleccionar, Numero(cultura)));
            frases.Add(Frase(cultura, "juego número", AccionVoz.Seleccionar, Numero(cultura)));

            // Órdenes con el título de un juego del catálogo
            if (juegos.Any(t => Limpiar(t).Length > 0))
            {
                frases.Add(Frase(cultura, "buscar", AccionVoz.Buscar, Juego(cultura)));
                frases.Add(Frase(cultura, "mostrar", AccionVoz.Buscar, Juego(cultura)));
                frases.Add(Frase(cultura, "añadir", AccionVoz.Anadir, Juego(cultura)));
                frases.Add(Frase(cultura, "añadir", AccionVoz.Anadir, Juego(cultura), Texto(cultura, "al carrito")));
                frases.Add(Frase(cultura, "comprar", AccionVoz.Anadir, Juego(cultura)));
                frases.Add(Frase(cultura, "quitar", AccionVoz.Quitar, Juego(cultura)));
                frases.Add(Frase(cultura, "quitar", AccionVoz.Quitar, Juego(cultura), Texto(cultura, "del carrito")));
            }

            GrammarBuilder raiz = new GrammarBuilder { Culture = cultura };
            raiz.Append(frases);

            return new Grammar(raiz) { Name = "Catalogo GameStation" };
        }

        // Palabras de la orden + valor semántico «accion».
        private static GrammarBuilder Frase(CultureInfo cultura, string palabras, AccionVoz accion, params GrammarBuilder[] resto)
        {
            GrammarBuilder frase = new GrammarBuilder { Culture = cultura };
            frase.Append(new SemanticResultKey("accion", new SemanticResultValue(palabras, accion.ToString()).ToGrammarBuilder()));

            foreach (GrammarBuilder parte in resto)
            {
                frase.Append(parte);
            }

            return frase;
        }

        private static GrammarBuilder Texto(CultureInfo cultura, string palabras) =>
            new GrammarBuilder(palabras) { Culture = cultura };

        // Cualquiera de los títulos del catálogo; la semántica «juego» guarda el título original.
        private GrammarBuilder Juego(CultureInfo cultura)
        {
            Choices titulos = new Choices();

            foreach (string titulo in juegos)
            {
                string frase = Limpiar(titulo);

                if (frase.Length > 0)
                {
                    titulos.Add(new SemanticResultValue(frase, titulo).ToGrammarBuilder());
                }
            }

            return new GrammarBuilder(new SemanticResultKey("juego", titulos.ToGrammarBuilder())) { Culture = cultura };
        }

        // «uno» a «veinte»; la semántica «numero» guarda el número.
        private static GrammarBuilder Numero(CultureInfo cultura)
        {
            Choices numeros = new Choices();

            for (int i = 0; i < Numeros.Length; i++)
            {
                numeros.Add(new SemanticResultValue(Numeros[i], i + 1).ToGrammarBuilder());
            }

            return new GrammarBuilder(new SemanticResultKey("numero", numeros.ToGrammarBuilder())) { Culture = cultura };
        }

        // Solo letras, números y espacios (los signos raros pueden romper la gramática).
        private static string Limpiar(string titulo)
        {
            StringBuilder limpio = new StringBuilder();

            foreach (char c in titulo)
            {
                limpio.Append(char.IsLetterOrDigit(c) ? c : ' ');
            }

            return string.Join(' ', limpio.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }


        // ═══════════════════════════ EVENTOS DEL MOTOR ═══════════════════════════

        private void Motor_SpeechRecognized(object? sender, SpeechRecognizedEventArgs e)
        {
            RecognitionResult resultado = e.Result;
            string texto = resultado.Text;
            OrdenVoz? orden = resultado.Confidence >= ConfianzaMinima ? Interpretar(resultado) : null;
            bool ignorar = EstaHablando();

            dispatcher.InvokeAsync(() =>
            {
                if (ignorar || !Activo)
                {
                    return;
                }

                if (orden is null)
                {
                    AvisarNoReconocida(texto);
                }
                else
                {
                    OrdenReconocida?.Invoke(this, orden);
                }
            });
        }

        private void Motor_SpeechRecognitionRejected(object? sender, SpeechRecognitionRejectedEventArgs e)
        {
            TimeSpan? duracion = e.Result?.Audio?.Duration;
            string texto = e.Result?.Text ?? "";
            bool ignorar = EstaHablando() || duracion < DuracionMinimaRechazo;

            dispatcher.InvokeAsync(() =>
            {
                if (!ignorar && Activo)
                {
                    AvisarNoReconocida(texto);
                }
            });
        }

        private void Motor_RecognizerUpdateReached(object? sender, RecognizerUpdateReachedEventArgs e)
        {
            RecargarGramatica();
        }

        private void Sintetizador_SpeakCompleted(object? sender, SpeakCompletedEventArgs e)
        {
            if (Interlocked.Decrement(ref frasesPendientes) < 0)
            {
                Interlocked.Exchange(ref frasesPendientes, 0);
            }

            Interlocked.Exchange(ref silencioHasta, (DateTime.UtcNow + PausaTrasHablar).Ticks);
        }

        private bool EstaHablando() =>
            Volatile.Read(ref frasesPendientes) > 0 ||
            DateTime.UtcNow.Ticks < Interlocked.Read(ref silencioHasta);

        private void AvisarNoReconocida(string texto)
        {
            if (DateTime.UtcNow - ultimoRechazo < EsperaEntreRechazos)
            {
                return;
            }

            ultimoRechazo = DateTime.UtcNow;
            InteraccionNoReconocida?.Invoke(this, texto);
        }

        private static OrdenVoz? Interpretar(RecognitionResult resultado)
        {
            SemanticValue semantica = resultado.Semantics;

            if (!semantica.ContainsKey("accion") ||
                semantica["accion"].Value is not string accionTexto ||
                !Enum.TryParse(accionTexto, out AccionVoz accion))
            {
                return null;
            }

            string? juego = semantica.ContainsKey("juego") ? semantica["juego"].Value as string : null;
            int? numero = semantica.ContainsKey("numero") && semantica["numero"].Value is int n ? n : null;

            return new OrdenVoz(accion, resultado.Text, resultado.Confidence, juego, numero);
        }

        private sealed class VozNoDisponibleException(string mensaje) : Exception(mensaje);
    }
}
