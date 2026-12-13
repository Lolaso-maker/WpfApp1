namespace WpfApp1.Datos
{
    /// <summary>
    /// Una fila de la tabla Juegos de MySQL (Práctica 4).
    /// Es un record: dos juegos con los mismos datos son iguales (sirve para saber
    /// si el catálogo ha cambiado al recargarlo).
    /// </summary>
    public sealed record JuegoCatalogo(
        int Id,
        string Titulo,
        string Plataforma,
        decimal Precio,
        string? Genero,
        string? Descripcion,
        string? Caratula);
}
