namespace TablonNotas.Datos;

/// <summary>Una nota del tablón, con su posición, su tamaño y su contenido.</summary>
public class Nota
{
    /// <summary>Identificador único. Lo genera JavaScript al crear la nota (crypto.randomUUID).</summary>
    public string Id { get; set; } = "";

    /// <summary>Tablón al que pertenece la nota.</summary>
    public string TablonId { get; set; } = "";
    public Tablon? Tablon { get; set; }

    // Posición y tamaño, medidos en celdas de la cuadrícula (empiezan en 1)
    public int Col { get; set; }
    public int Fila { get; set; }
    public int Ancho { get; set; }
    public int Alto { get; set; }

    /// <summary>Nombre del color sin prefijo: "amarilla", "azul", "verde"...</summary>
    public string Color { get; set; } = "amarilla";

    public string Titulo { get; set; } = "";

    /// <summary>Contenido de la nota en HTML, con el formato que se le dio en el editor.</summary>
    public string Html { get; set; } = "";

    /// <summary>Última modificación, siempre en UTC. La pone C# al guardar.</summary>
    public DateTime Modificada { get; set; } = DateTime.UtcNow;

    /// <summary>Cuándo debe avisar Windows de esta nota (UTC). Null si no tiene recordatorio.</summary>
    public DateTime? Recordatorio { get; set; }

    /// <summary>Ya se mostró el aviso de este recordatorio. Se pone a false al cambiar la fecha.</summary>
    public bool RecordatorioAvisado { get; set; }

    /// <summary>Dónde está la nota: en su tablón, archivada o en la papelera.</summary>
    public EstadoNota Estado { get; set; } = EstadoNota.Activa;

    /// <summary>
    /// Cuándo cambió por última vez de estado (por ejemplo, cuándo se envió a la papelera).
    /// Sirve para saber cuándo toca borrarla definitivamente. Siempre en UTC.
    /// </summary>
    public DateTime CambioEstado { get; set; } = DateTime.UtcNow;
}