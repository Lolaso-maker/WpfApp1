namespace WpfApp1.InterfazNatural
{
    /// <summary>
    /// Acciones que se pueden hacer en el catálogo con la voz.
    /// </summary>
    public enum AccionVoz
    {
        Buscar,               // «buscar Ciudad Neón»
        MostrarTodos,         // «mostrar todos»
        Siguiente,            // «siguiente»
        Anterior,             // «anterior»
        Seleccionar,          // «juego tres»
        VerDetalle,           // «ver detalle»
        Anadir,               // «añadir Ciudad Neón al carrito»
        AnadirSeleccionado,   // «añadir al carrito»
        Quitar,               // «quitar Ciudad Neón»
        QuitarSeleccionado,   // «quitar del carrito»
        AbrirCarrito,         // «ver carrito»
        CerrarCarrito,        // «cerrar carrito»
        VaciarCarrito,        // «vaciar carrito»
        Total,                // «total»
        Inicio,               // «inicio»
        Ayuda,                // «ayuda»
        DesactivarVoz         // «desactivar voz»
    }

    /// <summary>
    /// Una orden reconocida por el control por voz.
    /// </summary>
    /// <param name="Accion">Qué hay que hacer.</param>
    /// <param name="Texto">Lo que ha entendido el reconocedor.</param>
    /// <param name="Confianza">Confianza del reconocimiento (0 a 1).</param>
    /// <param name="Juego">Título del juego nombrado en la orden (si lo hay).</param>
    /// <param name="Numero">Número dicho en «juego tres» (si lo hay).</param>
    public sealed record OrdenVoz(AccionVoz Accion, string Texto, float Confianza, string? Juego, int? Numero)
    {
        public string ConfianzaTexto => $"{Confianza * 100:0} %";
    }
}
