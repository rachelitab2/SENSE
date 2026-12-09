/// <summary>
/// Falta una dependencia externa (base de datos o configuración del JWT).
/// <see cref="SenseExceptionHandler"/> la convierte en una respuesta 503.
/// </summary>
public sealed class ServicioNoDisponibleException(string detalle) : Exception(detalle);
