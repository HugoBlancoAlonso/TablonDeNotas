namespace TablonNotas.Datos;

/// <summary>Un tablón: un conjunto de notas con nombre propio (por ejemplo "Ideas de la app").</summary>
public class Tablon
{
    /// <summary>Identificador estable en forma de texto, por ejemplo "ideas-de-la-app".</summary>
    public string Id { get; set; } = "";

    public string Nombre { get; set; } = "";

    /// <summary>Fecha de creación, siempre en UTC.</summary>
    public DateTime Creado { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Cuándo se envió el tablón a la papelera (UTC). Null si no está en la papelera.
    /// Mientras esté ahí conserva todas sus notas, tal como estaban; a los 30 días se borra con ellas.
    /// </summary>
    public DateTime? Eliminado { get; set; }

    /// <summary>Las notas de este tablón. Si se borra el tablón para siempre, se borran también sus notas.</summary>
    public List<Nota> Notas { get; set; } = new();
}