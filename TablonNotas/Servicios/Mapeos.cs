using TablonNotas.Datos;

namespace TablonNotas.Servicios;

/// <summary>Conversiones entre lo que se guarda en la base de datos y lo que viaja por el puente.</summary>
public static class Mapeos
{
    /// <summary>De la nota guardada (Nota) al mensaje que recibe JavaScript (NotaDatos).</summary>
    public static NotaDatos ADatos(this Nota nota) => new(
        nota.Id,
        nota.TablonId,
        nota.Col,
        nota.Fila,
        nota.Ancho,
        nota.Alto,
        nota.Color,
        nota.Titulo,
        nota.Html,
        nota.Modificada.ToString("o"), // fecha ISO 8601 en UTC, por ejemplo 2026-11-29T19:31:25.0000000Z
        nota.Recordatorio is { } aviso ? DateTime.SpecifyKind(aviso, DateTimeKind.Utc).ToString("o") : null);
}