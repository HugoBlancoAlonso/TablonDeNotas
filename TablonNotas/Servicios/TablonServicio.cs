using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using TablonNotas.Datos;

namespace TablonNotas.Servicios;

/// <summary>Crea, edita y borra tablones en la base de datos. Borrar un tablón lo envía antes a la papelera.</summary>
public class TablonServicio(IDbContextFactory<TablonContexto> fabrica)
{
    /// <summary>Los tablones, del más antiguo al más reciente. Los que están en la papelera no salen.</summary>
    public async Task<List<Tablon>> ListarAsync()
    {
        await using var db = await fabrica.CreateDbContextAsync();
        return await db.Tablones.AsNoTracking().Where(t => t.Eliminado == null).OrderBy(t => t.Creado).ToListAsync();
    }

    /// <summary>La lista de tablones para la barra lateral, con el número de notas de cada uno.</summary>
    public async Task<List<TablonResumen>> ResumenesAsync()
    {
        await using var db = await fabrica.CreateDbContextAsync();
        var filas = await db.Tablones.AsNoTracking()
            .Where(t => t.Eliminado == null)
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

    /// <summary>Un tablón con sus notas activas, o null si no existe o está en la papelera.</summary>
    public async Task<Tablon?> ObtenerConNotasAsync(string id)
    {
        await using var db = await fabrica.CreateDbContextAsync();
        return await db.Tablones.AsNoTracking()
            .Include(t => t.Notas.Where(n => n.Estado == EstadoNota.Activa)) // las archivadas y las de la papelera no salen en el tablón
            .FirstOrDefaultAsync(t => t.Id == id && t.Eliminado == null);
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

    /// <summary>
    /// Envía el tablón a la papelera, con todas sus notas tal como estaban.
    /// Se puede recuperar (RestaurarAsync) hasta que pasen los días de la papelera.
    /// </summary>
    public async Task EliminarAsync(string id)
    {
        await NotaServicio._cerrojo.WaitAsync();
        try
        {
            await using var db = await fabrica.CreateDbContextAsync();
            var tablon = await db.Tablones.FindAsync(id);
            if (tablon is null || tablon.Eliminado is not null) return;

            // Tiene que quedar siempre al menos un tablón fuera de la papelera
            if (await db.Tablones.CountAsync(t => t.Eliminado == null) <= 1)
                throw new InvalidOperationException("No se puede eliminar el último tablón.");

            tablon.Eliminado = DateTime.UtcNow;
            await db.SaveChangesAsync();
        }
        finally
        {
            NotaServicio._cerrojo.Release();
        }
    }

    /// <summary>Los tablones que están en la papelera, el último en llegar primero.</summary>
    public async Task<List<TablonEliminado>> ListarEliminadosAsync()
    {
        await using var db = await fabrica.CreateDbContextAsync();
        var filas = await db.Tablones.AsNoTracking()
            .Where(t => t.Eliminado != null)
            .OrderByDescending(t => t.Eliminado)
            .Select(t => new
            {
                t.Id,
                t.Nombre,
                Activas = t.Notas.Count(n => n.Estado == EstadoNota.Activa),
                Eliminado = t.Eliminado!.Value
            })
            .ToListAsync();

        return filas.Select(f => new TablonEliminado(
            f.Id, f.Nombre, f.Activas,
            DateTime.SpecifyKind(f.Eliminado, DateTimeKind.Utc).ToString("o"))).ToList();
    }

    /// <summary>Saca un tablón de la papelera: vuelve a la barra lateral con todas sus notas.</summary>
    public async Task RestaurarAsync(string id)
    {
        await NotaServicio._cerrojo.WaitAsync();
        try
        {
            await using var db = await fabrica.CreateDbContextAsync();
            var tablon = await db.Tablones.FindAsync(id)
                ?? throw new InvalidOperationException("El tablón ya no existe.");
            tablon.Eliminado = null;
            await db.SaveChangesAsync();
        }
        finally
        {
            NotaServicio._cerrojo.Release();
        }
    }

    /// <summary>Borra para siempre un tablón de la papelera y todas sus notas.</summary>
    public async Task EliminarParaSiempreAsync(string id)
    {
        await NotaServicio._cerrojo.WaitAsync();
        try
        {
            await using var db = await fabrica.CreateDbContextAsync();
            var tablon = await db.Tablones.FindAsync(id);
            if (tablon is null) return;

            if (tablon.Eliminado is null)
                throw new InvalidOperationException("Solo se pueden eliminar definitivamente los tablones de la papelera.");

            db.Tablones.Remove(tablon); // sus notas se borran con él
            await db.SaveChangesAsync();
        }
        finally
        {
            NotaServicio._cerrojo.Release();
        }
    }

    /// <summary>Borra para siempre todos los tablones de la papelera.</summary>
    public async Task VaciarPapeleraAsync()
    {
        await NotaServicio._cerrojo.WaitAsync();
        try
        {
            await using var db = await fabrica.CreateDbContextAsync();
            await db.Notas.Where(n => n.Tablon!.Eliminado != null).ExecuteDeleteAsync();
            await db.Tablones.Where(t => t.Eliminado != null).ExecuteDeleteAsync();
        }
        finally
        {
            NotaServicio._cerrojo.Release();
        }
    }

    /// <summary>Borra para siempre los tablones que llevan en la papelera más de los días indicados.</summary>
    public async Task PurgarPapeleraAsync(int dias)
    {
        await NotaServicio._cerrojo.WaitAsync();
        try
        {
            await using var db = await fabrica.CreateDbContextAsync();
            var limite = DateTime.UtcNow.AddDays(-dias);
            await db.Notas.Where(n => n.Tablon!.Eliminado != null && n.Tablon.Eliminado < limite).ExecuteDeleteAsync();
            await db.Tablones.Where(t => t.Eliminado != null && t.Eliminado < limite).ExecuteDeleteAsync();
        }
        finally
        {
            NotaServicio._cerrojo.Release();
        }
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