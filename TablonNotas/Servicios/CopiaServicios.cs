using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.IO;
using System.Text.Json;
using TablonNotas.Datos;

namespace TablonNotas.Servicios;

// ---------- Lo que contiene el archivo de la copia (JSON legible, con sangría) ----------
public record NotaCopia(
    string Id, int Col, int Fila, int Ancho, int Alto, string Color, string Titulo, string Html,
    string Estado,                 // "Activa", "Archivada" o "EnPapelera"
    string? Modificada, string? CambioEstado, string? Recordatorio, bool RecordatorioAvisado);

public record TablonCopia(string Id, string Nombre, string? Creado, List<NotaCopia>? Notas = null,
    string? Eliminado = null);   // cuándo se envió a la papelera; null si no está en ella

public record CopiaSeguridad(int Version, string App, string Exportado, List<TablonCopia> Tablones);

public record ResumenCopia(int Tablones, int Notas);

/// <summary>
/// Exporta todos los tablones y notas a un archivo JSON y los vuelve a importar.
/// Importar nunca borra nada: añade lo que falta y actualiza lo que ya existe (mismo identificador).
/// </summary>
public class CopiaServicio(IDbContextFactory<TablonContexto> fabrica, ILogger<CopiaServicio> log)
{
    public const int VersionActual = 1;
    private const long MaximoBytes = 100L * 1024 * 1024; // una copia mayor que esto no puede ser de esta app

    private static readonly JsonSerializerOptions Opciones = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    // ---------- Exportar ----------
    public async Task<ResumenCopia> ExportarAsync(string ruta)
    {
        await using var db = await fabrica.CreateDbContextAsync();
        var tablones = await db.Tablones.AsNoTracking().Include(t => t.Notas).OrderBy(t => t.Creado).ToListAsync();

        var copia = new CopiaSeguridad(
            VersionActual,
            "TablonNotas",
            DateTime.UtcNow.ToString("o"),
            tablones.Select(t => new TablonCopia(
                t.Id, t.Nombre, Texto(t.Creado),
                t.Notas.OrderBy(n => n.Fila).ThenBy(n => n.Col).Select(n => new NotaCopia(
                    n.Id, n.Col, n.Fila, n.Ancho, n.Alto, n.Color, n.Titulo, n.Html,
                    n.Estado.ToString(), Texto(n.Modificada), Texto(n.CambioEstado),
                    n.Recordatorio is { } r ? Texto(r) : null, n.RecordatorioAvisado)).ToList(),
                t.Eliminado is { } e ? Texto(e) : null)).ToList());

        // Se escribe en un archivo temporal y luego se renombra: si algo falla, no se estropea una copia anterior
        string temporal = ruta + ".tmp";
        await File.WriteAllTextAsync(temporal, JsonSerializer.Serialize(copia, Opciones));
        File.Move(temporal, ruta, overwrite: true);

        var resumen = new ResumenCopia(tablones.Count, tablones.Sum(t => t.Notas.Count));
        log.LogInformation("Copia exportada a {Ruta}: {Tablones} tablones, {Notas} notas", ruta, resumen.Tablones, resumen.Notas);
        return resumen;
    }

    // ---------- Importar ----------
    /// <summary>Lee y comprueba el archivo, sin tocar la base de datos. Lanza InvalidDataException si no sirve.</summary>
    public async Task<CopiaSeguridad> LeerAsync(string ruta)
    {
        if (new FileInfo(ruta).Length > MaximoBytes)
            throw new InvalidDataException("El archivo es demasiado grande para ser una copia de Tablón de notas.");

        CopiaSeguridad? copia;
        try
        {
            await using var flujo = File.OpenRead(ruta);
            copia = await JsonSerializer.DeserializeAsync<CopiaSeguridad>(flujo, Opciones);
        }
        catch (JsonException)
        {
            throw new InvalidDataException("El archivo no es una copia válida de Tablón de notas.");
        }

        if (copia is null || copia.App != "TablonNotas" || copia.Tablones is null)
            throw new InvalidDataException("El archivo no es una copia válida de Tablón de notas.");
        if (copia.Version > VersionActual)
            throw new InvalidDataException("La copia se hizo con una versión más nueva de la app. Actualiza la app para poder importarla.");
        return copia;
    }

    public async Task<ResumenCopia> ImportarAsync(CopiaSeguridad copia)
    {
        // El mismo cerrojo que usan los guardados de notas: no se mezclan con un guardado a medias
        await NotaServicio._cerrojo.WaitAsync();
        try
        {
            await using var db = await fabrica.CreateDbContextAsync();
            var tablones = await db.Tablones.ToDictionaryAsync(t => t.Id);
            var notas = await db.Notas.ToDictionaryAsync(n => n.Id);
            int totalTablones = 0, totalNotas = 0;

            foreach (var t in copia.Tablones)
            {
                if (string.IsNullOrWhiteSpace(t.Id) || t.Id.Length > 100) continue;

                if (!tablones.TryGetValue(t.Id, out var tablon))
                {
                    tablon = new Tablon { Id = t.Id };
                    db.Tablones.Add(tablon);
                    tablones[t.Id] = tablon;
                }
                tablon.Nombre = string.IsNullOrWhiteSpace(t.Nombre) ? t.Id : Recortar(t.Nombre.Trim(), 100);
                if (Fecha(t.Creado) is { } creado) tablon.Creado = creado;
                tablon.Eliminado = Fecha(t.Eliminado);
                totalTablones++;

                foreach (var n in t.Notas ?? [])
                {
                    if (string.IsNullOrWhiteSpace(n.Id) || n.Id.Length > 64) continue;

                    if (!notas.TryGetValue(n.Id, out var nota))
                    {
                        nota = new Nota { Id = n.Id };
                        db.Notas.Add(nota);
                        notas[n.Id] = nota;
                    }
                    nota.TablonId = t.Id;
                    nota.Col = Math.Max(1, n.Col);
                    nota.Fila = Math.Max(1, n.Fila);
                    nota.Ancho = Math.Max(1, n.Ancho);
                    nota.Alto = Math.Max(1, n.Alto);
                    nota.Color = string.IsNullOrWhiteSpace(n.Color) ? "amarilla" : Recortar(n.Color, 30);
                    nota.Titulo = Recortar(n.Titulo, 200);
                    nota.Html = Recortar(n.Html, 1_000_000);
                    nota.Estado = Enum.TryParse<EstadoNota>(n.Estado, true, out var estado) && Enum.IsDefined(estado)
                        ? estado : EstadoNota.Activa;
                    nota.Modificada = Fecha(n.Modificada) ?? DateTime.UtcNow;
                    nota.CambioEstado = Fecha(n.CambioEstado) ?? DateTime.UtcNow;
                    nota.Recordatorio = Fecha(n.Recordatorio);
                    nota.RecordatorioAvisado = n.RecordatorioAvisado;
                    totalNotas++;
                }
            }

            await db.SaveChangesAsync(); // todo o nada: es una sola transacción
            log.LogInformation("Copia importada: {Tablones} tablones, {Notas} notas", totalTablones, totalNotas);
            return new ResumenCopia(totalTablones, totalNotas);
        }
        finally
        {
            NotaServicio._cerrojo.Release();
        }
    }

    private static string Texto(DateTime fecha) => DateTime.SpecifyKind(fecha, DateTimeKind.Utc).ToString("o");

    private static DateTime? Fecha(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return null;
        return DateTime.TryParse(texto, CultureInfo.InvariantCulture,
            DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var f)
            ? DateTime.SpecifyKind(f, DateTimeKind.Utc) : null;
    }

    private static string Recortar(string? texto, int maximo)
        => string.IsNullOrEmpty(texto) ? "" : texto.Length <= maximo ? texto : texto[..maximo];
}