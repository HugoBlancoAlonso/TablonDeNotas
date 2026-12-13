using Microsoft.EntityFrameworkCore;
using TablonNotas.Datos;

namespace TablonNotas.Servicios;

/// <summary>Crea, edita, archiva y borra notas en la base de datos.</summary>
public class NotaServicio
{
    // Solo una operación de escritura a la vez, y en el orden en que llegaron:
    // así, dos guardados seguidos de la misma nota no se pisan.
    private static readonly SemaphoreSlim _cerrojo = new(1, 1);

    /// <summary>Guarda la nota: si no existe la crea, y si ya existe actualiza sus datos.</summary>
    public async Task GuardarAsync(NotaDatos datos)
    {
        Validar(datos);

        await _cerrojo.WaitAsync();
        try
        {
            await using var db = new TablonContexto();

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
            await using var db = new TablonContexto();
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
            await using var db = new TablonContexto();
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
            await using var db = new TablonContexto();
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
            await using var db = new TablonContexto();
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

    /// <summary>Las notas archivadas o las de la papelera, de todos los tablones, las más recientes primero.</summary>
    public async Task<List<NotaEnLista>> ListarAsync(EstadoNota estado)
    {
        await using var db = new TablonContexto();
        var filas = await db.Notas.AsNoTracking()
            .Where(n => n.Estado == estado)
            .OrderByDescending(n => n.CambioEstado)
            .Select(n => new { Nota = n, TablonNombre = n.Tablon!.Nombre })
            .ToListAsync();

        return filas
            .Select(f => new NotaEnLista(f.Nota.ADatos(), f.TablonNombre, f.Nota.CambioEstado.ToString("o")))
            .ToList();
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