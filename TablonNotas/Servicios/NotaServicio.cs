using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using TablonNotas.Datos;

namespace TablonNotas.Servicios;

/// <summary>Crea, edita, archiva y borra notas en la base de datos.</summary>
public class NotaServicio(IDbContextFactory<TablonContexto> fabrica)
{
    // Solo una operación de escritura a la vez, y en el orden en que llegaron:
    // así, dos guardados seguidos de la misma nota no se pisan.
    internal static readonly SemaphoreSlim _cerrojo = new(1, 1); // internal: CopiaServicio lo comparte al importar

    /// <summary>Guarda la nota: si no existe la crea, y si ya existe actualiza sus datos.</summary>
    public async Task GuardarAsync(NotaDatos datos)
    {
        Validar(datos);

        await _cerrojo.WaitAsync();
        try
        {
            await using var db = await fabrica.CreateDbContextAsync();

            if (!await db.Tablones.AnyAsync(t => t.Id == datos.TablonId))
                throw new InvalidOperationException($"No existe el tablón \"{datos.TablonId}\".");

            var nota = await db.Notas.FindAsync(datos.Id);
            if (nota is null)
            {
                nota = new Nota { Id = datos.Id };
                db.Notas.Add(nota);
            }

            nota.TablonId = datos.TablonId;
            nota.Col = datos.Col;
            nota.Fila = datos.Fila;
            nota.Ancho = datos.Ancho;
            nota.Alto = datos.Alto;
            nota.Color = datos.Color;
            nota.Titulo = Recortar(datos.Titulo, 200);
            nota.Html = datos.Html ?? "";
            nota.Modificada = DateTime.UtcNow;

            // Recordatorio: si cambia la fecha, el aviso vuelve a estar pendiente; si es la misma, se deja como estaba
            var recordatorio = LeerRecordatorio(datos.Recordatorio);
            if (recordatorio != nota.Recordatorio)
            {
                nota.Recordatorio = recordatorio;
                nota.RecordatorioAvisado = false;
            }

            await db.SaveChangesAsync();
        }
        finally
        {
            _cerrojo.Release();
        }
    }

    // La fecha llega como texto ISO 8601 (JavaScript la manda en UTC); se guarda recortada al segundo
    private static DateTime? LeerRecordatorio(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return null;
        if (!DateTime.TryParse(texto, System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal,
                out var fecha)) return null;
        return new DateTime(fecha.Ticks - fecha.Ticks % TimeSpan.TicksPerSecond, DateTimeKind.Utc);
    }

    /// <summary>Las notas activas cuyo recordatorio ya ha llegado y de las que todavía no se ha avisado.</summary>
    public async Task<List<Nota>> PendientesDeAvisarAsync()
    {
        await using var db = await fabrica.CreateDbContextAsync();
        var ahora = DateTime.UtcNow;
        return await db.Notas.AsNoTracking()
            .Where(n => n.Estado == EstadoNota.Activa && n.Tablon!.Eliminado == null
                        && n.Recordatorio != null && !n.RecordatorioAvisado && n.Recordatorio <= ahora)
            .OrderBy(n => n.Recordatorio)
            .ToListAsync();
    }

    /// <summary>Apunta que el aviso de esta nota ya se mostró, para que no se repita.</summary>
    public async Task MarcarAvisadaAsync(string id)
    {
        await _cerrojo.WaitAsync();
        try
        {
            await using var db = await fabrica.CreateDbContextAsync();
            var nota = await db.Notas.FindAsync(id);
            if (nota is null) return;
            nota.RecordatorioAvisado = true;
            await db.SaveChangesAsync();
        }
        finally
        {
            _cerrojo.Release();
        }
    }

    /// <summary>
    /// Cambia el estado de una nota: la envía a la papelera, la archiva o la devuelve a su tablón.
    /// Devuelve la nota ya actualizada.
    /// </summary>
    public async Task<Nota> CambiarEstadoAsync(string id, EstadoNota nuevoEstado)
    {
        await _cerrojo.WaitAsync();
        try
        {
            await using var db = await fabrica.CreateDbContextAsync();
            var nota = await db.Notas.FindAsync(id)
                ?? throw new InvalidOperationException("La nota ya no existe.");

            nota.Estado = nuevoEstado;
            nota.CambioEstado = DateTime.UtcNow;
            await db.SaveChangesAsync();
            return nota;
        }
        finally
        {
            _cerrojo.Release();
        }
    }

    /// <summary>Borra para siempre una nota que está en la papelera.</summary>
    public async Task EliminarAsync(string id)
    {
        await _cerrojo.WaitAsync();
        try
        {
            await using var db = await fabrica.CreateDbContextAsync();
            var nota = await db.Notas.FindAsync(id);
            if (nota is null) return;

            if (nota.Estado != EstadoNota.EnPapelera)
                throw new InvalidOperationException("Solo se pueden eliminar definitivamente las notas de la papelera.");

            db.Notas.Remove(nota);
            await db.SaveChangesAsync();
        }
        finally
        {
            _cerrojo.Release();
        }
    }

    /// <summary>Borra para siempre todas las notas de la papelera.</summary>
    public async Task VaciarPapeleraAsync()
    {
        await _cerrojo.WaitAsync();
        try
        {
            await using var db = await fabrica.CreateDbContextAsync();
            await db.Notas.Where(n => n.Estado == EstadoNota.EnPapelera).ExecuteDeleteAsync();
        }
        finally
        {
            _cerrojo.Release();
        }
    }

    /// <summary>Borra las notas que llevan en la papelera más de los días indicados.</summary>
    public async Task PurgarPapeleraAsync(int dias)
    {
        await _cerrojo.WaitAsync();
        try
        {
            await using var db = await fabrica.CreateDbContextAsync();
            var limite = DateTime.UtcNow.AddDays(-dias);
            await db.Notas
                .Where(n => n.Estado == EstadoNota.EnPapelera && n.CambioEstado < limite)
                .ExecuteDeleteAsync();
        }
        finally
        {
            _cerrojo.Release();
        }
    }

    /// <summary>
    /// Las notas archivadas o las de la papelera, de todos los tablones, las más recientes primero.
    /// Las de un tablón que está en la papelera no salen: se ven y se recuperan con su tablón.
    /// </summary>
    public async Task<List<NotaEnLista>> ListarAsync(EstadoNota estado)
    {
        await using var db = await fabrica.CreateDbContextAsync();
        var filas = await db.Notas.AsNoTracking()
            .Where(n => n.Estado == estado && n.Tablon!.Eliminado == null)
            .OrderByDescending(n => n.CambioEstado)
            .Select(n => new { Nota = n, TablonNombre = n.Tablon!.Nombre })
            .ToListAsync();

        return filas
            .Select(f => new NotaEnLista(f.Nota.ADatos(), f.TablonNombre, f.Nota.CambioEstado.ToString("o")))
            .ToList();
    }

    /// <summary>
    /// Busca en el título y en el texto de las notas activas de todos los tablones.
    /// No distingue mayúsculas ni tildes: "camion" encuentra "Camión".
    /// </summary>
    public async Task<List<ResultadoBusqueda>> BuscarAsync(string consulta)
    {
        string buscada = Normalizar(consulta.Trim());
        if (buscada.Length < 2) return new List<ResultadoBusqueda>();

        await using var db = await fabrica.CreateDbContextAsync();
        var filas = await db.Notas.AsNoTracking()
            .Where(n => n.Estado == EstadoNota.Activa && n.Tablon!.Eliminado == null)
            .Select(n => new { Nota = n, TablonNombre = n.Tablon!.Nombre })
            .ToListAsync();

        // Son pocas notas, así que se filtran aquí en memoria. Si algún día fueran miles,
        // habría que guardar el texto plano en la base de datos y usar su búsqueda de texto.
        var coincidencias = new List<(ResultadoBusqueda Resultado, bool EnTitulo, DateTime Modificada)>();
        foreach (var fila in filas)
        {
            string texto = TextoPlano(fila.Nota.Html);
            bool enTitulo = Normalizar(fila.Nota.Titulo).Contains(buscada, StringComparison.Ordinal);
            int posicion = Normalizar(texto).IndexOf(buscada, StringComparison.Ordinal);
            if (!enTitulo && posicion < 0) continue;

            var resultado = new ResultadoBusqueda(
                fila.Nota.ADatos(),
                fila.TablonNombre,
                Extracto(texto, posicion, buscada.Length));
            coincidencias.Add((resultado, enTitulo, fila.Nota.Modificada));
        }

        // Primero las que lo tienen en el título; dentro de cada grupo, las más recientes
        return coincidencias
            .OrderByDescending(c => c.EnTitulo)
            .ThenByDescending(c => c.Modificada)
            .Select(c => c.Resultado)
            .ToList();
    }

    // Minúsculas y sin tildes. Cada carácter de entrada da exactamente uno de salida,
    // así que una posición en el texto normalizado es la misma en el original.
    private static string Normalizar(string? texto)
    {
        if (string.IsNullOrEmpty(texto)) return "";
        var sb = new StringBuilder(texto.Length);
        foreach (char c in texto)
        {
            if (char.IsSurrogate(c)) { sb.Append(c); continue; } // emojis y similares: se dejan igual
            string descompuesto = c.ToString().Normalize(NormalizationForm.FormD); // "á" -> "a" + tilde
            sb.Append(char.ToLowerInvariant(descompuesto[0]));
        }
        return sb.ToString();
    }

    // El texto de una nota sin las etiquetas HTML del formato
    public static string TextoPlano(string? html)
    {
        if (string.IsNullOrEmpty(html)) return "";
        // Los saltos de línea y los finales de párrafo o de elemento de lista separan palabras
        string texto = Regex.Replace(html, @"<\s*(br|/p|/div|/li|/h[1-6])\b[^>]*>", " ", RegexOptions.IgnoreCase);
        texto = Regex.Replace(texto, "<[^>]+>", "");
        texto = WebUtility.HtmlDecode(texto);
        return Regex.Replace(texto, @"\s+", " ").Trim();
    }

    // Un trozo de texto alrededor de la coincidencia (o el principio, si solo coincide el título)
    private static string Extracto(string texto, int posicion, int longitud)
    {
        if (texto.Length == 0) return "";
        int inicio = posicion < 0 ? 0 : Math.Max(0, posicion - 60);
        int fin = Math.Min(texto.Length, Math.Max(inicio + 160, posicion < 0 ? 0 : posicion + longitud));
        string trozo = texto[inicio..fin];

        // No dejar a medias un carácter formado por dos unidades (por ejemplo, un emoji)
        if (trozo.Length > 0 && char.IsLowSurrogate(trozo[0])) trozo = trozo[1..];
        if (trozo.Length > 0 && char.IsHighSurrogate(trozo[^1])) trozo = trozo[..^1];

        return (inicio > 0 ? "…" : "") + trozo + (fin < texto.Length ? "…" : "");
    }

    // Los datos vienen de JavaScript: se comprueba que tienen sentido antes de guardarlos
    private static void Validar(NotaDatos datos)
    {
        if (string.IsNullOrWhiteSpace(datos.Id) || datos.Id.Length > 64)
            throw new ArgumentException("Identificador de nota no válido.");
        if (string.IsNullOrWhiteSpace(datos.TablonId))
            throw new ArgumentException("La nota no indica a qué tablón pertenece.");
        if (datos.Col < 1 || datos.Fila < 1 || datos.Ancho < 1 || datos.Alto < 1)
            throw new ArgumentException("La posición o el tamaño de la nota no son válidos.");
        if (string.IsNullOrWhiteSpace(datos.Color))
            throw new ArgumentException("La nota no tiene color.");
    }

    private static string Recortar(string? texto, int maximo)
        => string.IsNullOrEmpty(texto) ? "" : texto.Length <= maximo ? texto : texto[..maximo];
}