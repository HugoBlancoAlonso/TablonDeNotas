using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using TablonNotas.Datos;

namespace TablonNotas.Servicios;

/// <summary>Crea, edita y borra tablones en la base de datos.</summary>
public class TablonServicio(IDbContextFactory<TablonContexto> fabrica)
{
    /// <summary>Todos los tablones, del más antiguo al más reciente.</summary>
    public async Task<List<Tablon>> ListarAsync()
    {
        await using var db = await fabrica.CreateDbContextAsync();
        return await db.Tablones.AsNoTracking().OrderBy(t => t.Creado).ToListAsync();
    }

    /// <summary>La lista de tablones para la barra lateral, con el número de notas de cada uno.</summary>
    public async Task<List<TablonResumen>> ResumenesAsync()
    {
        await using var db = await fabrica.CreateDbContextAsync();
        var filas = await db.Tablones.AsNoTracking()
            .OrderBy(t => t.Creado)
            .Select(t => new
            {
                t.Id,
                t.Nombre,
                t.Creado,
                Activas = t.Notas.Count(n => n.Estado == EstadoNota.Activa),
                Cambios = t.Notas.Select(n => n.Modificada).ToList()
            })
            .ToListAsync();

        // Última modificación: la de la nota que se tocó más tarde (o la creación del tablón si no tiene notas)
        return filas.Select(f => new TablonResumen(
            f.Id, f.Nombre, f.Activas,
            DateTime.SpecifyKind(f.Creado, DateTimeKind.Utc).ToString("o"),
            DateTime.SpecifyKind(f.Cambios.Count > 0 && f.Cambios.Max() > f.Creado ? f.Cambios.Max() : f.Creado, DateTimeKind.Utc).ToString("o")
        )).ToList();
    }

    /// <summary>Un tablón con todas sus notas, o null si no existe.</summary>
    public async Task<Tablon?> ObtenerConNotasAsync(string id)
    {
        await using var db = await fabrica.CreateDbContextAsync();
        return await db.Tablones.AsNoTracking()
            .Include(t => t.Notas.Where(n => n.Estado == EstadoNota.Activa)) // las archivadas y las de la papelera no salen en el tablón
            .FirstOrDefaultAsync(t => t.Id == id);
    }

    /// <summary>Crea un tablón nuevo. Su identificador sale del nombre: "Mis viajes" -> "mis-viajes".</summary>
    public async Task<Tablon> CrearAsync(string nombre)
    {
        nombre = (nombre ?? "").Trim();
        if (nombre.Length == 0)
            throw new ArgumentException("El nombre del tablón no puede estar vacío.");

        await using var db = await fabrica.CreateDbContextAsync();

        // Si ya existe un tablón con ese identificador, se añade -2, -3...
        string baseId = Identificador(nombre);
        string id = baseId;
        for (int n = 2; await db.Tablones.AnyAsync(t => t.Id == id); n++)
            id = $"{baseId}-{n}";

        var tablon = new Tablon { Id = id, Nombre = nombre };
        db.Tablones.Add(tablon);
        await db.SaveChangesAsync();
        return tablon;
    }

    /// <summary>Cambia el nombre del tablón (su identificador no cambia).</summary>
    public async Task RenombrarAsync(string id, string nombre)
    {
        nombre = (nombre ?? "").Trim();
        if (nombre.Length == 0)
            throw new ArgumentException("El nombre del tablón no puede estar vacío.");

        await using var db = await fabrica.CreateDbContextAsync();
        var tablon = await db.Tablones.FindAsync(id)
            ?? throw new InvalidOperationException($"No existe el tablón \"{id}\".");

        tablon.Nombre = nombre;
        await db.SaveChangesAsync();
    }

    /// <summary>Borra el tablón y, con él, todas sus notas.</summary>
    public async Task EliminarAsync(string id)
    {
        await using var db = await fabrica.CreateDbContextAsync();
        var tablon = await db.Tablones.FindAsync(id);
        if (tablon is null) return;

        // Tiene que quedar siempre al menos un tablón
        if (await db.Tablones.CountAsync() <= 1)
            throw new InvalidOperationException("No se puede eliminar el último tablón.");

        db.Tablones.Remove(tablon);
        await db.SaveChangesAsync();
    }

    // "Ideas de la app" -> "ideas-de-la-app" (sin tildes, en minúsculas y con guiones)
    private static string Identificador(string nombre)
    {
        var sb = new StringBuilder();
        foreach (char c in nombre.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue; // quita las tildes
            sb.Append(char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : '-');
        }
        string id = Regex.Replace(sb.ToString(), "-+", "-").Trim('-');
        return id.Length == 0 ? "tablon" : id;
    }
}