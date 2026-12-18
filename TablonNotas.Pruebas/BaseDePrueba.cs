using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TablonNotas.Datos;

namespace TablonNotas.Pruebas;

/// <summary>
/// Una base de datos SQLite en memoria, nueva para cada prueba, con la misma estructura que la real.
/// Ya incluye el tablón "ideas-de-la-app", que la app crea al arrancar por primera vez.
/// </summary>
public sealed class BaseDePrueba : IDisposable
{
    public const string TablonInicial = "ideas-de-la-app";

    private readonly SqliteConnection _conexion;
    public Fabrica Contextos { get; }

    public BaseDePrueba()
    {
        // La base en memoria vive mientras la conexión esté abierta. "Foreign Keys=True" hace que SQLite
        // respete las relaciones, igual que en la app (así, borrar un tablón borra sus notas).
        _conexion = new SqliteConnection("DataSource=:memory:;Foreign Keys=True");
        _conexion.Open();
        Contextos = new Fabrica(new DbContextOptionsBuilder<TablonContexto>().UseSqlite(_conexion).Options);
        using var db = Contextos.CreateDbContext();
        db.Database.EnsureCreated();
    }

    /// <summary>Guarda directamente una nota en la base, saltándose los servicios.</summary>
    public void PonerNota(Nota nota)
    {
        using var db = Contextos.CreateDbContext();
        db.Notas.Add(nota);
        db.SaveChanges();
    }

    /// <summary>Guarda de golpe muchos tablones, con sus notas, directamente en la base (para las pruebas de carga).</summary>
    public void PonerTablones(IEnumerable<Tablon> tablones)
    {
        using var db = Contextos.CreateDbContext();
        db.Tablones.AddRange(tablones);
        db.SaveChanges();
    }

    /// <summary>Lee una nota de la base, o null si no existe.</summary>
    public Nota? LeerNota(string id)
    {
        using var db = Contextos.CreateDbContext();
        return db.Notas.AsNoTracking().FirstOrDefault(n => n.Id == id);
    }

    public int ContarNotas()
    {
        using var db = Contextos.CreateDbContext();
        return db.Notas.Count();
    }

    public void Dispose() => _conexion.Dispose();

    /// <summary>Lo que los servicios reciben en lugar de la fábrica real.</summary>
    public sealed class Fabrica(DbContextOptions<TablonContexto> opciones) : IDbContextFactory<TablonContexto>
    {
        public TablonContexto CreateDbContext() => new(opciones);
    }
}

/// <summary>Atajos para crear los datos de las pruebas.</summary>
public static class Ejemplos
{
    public static NotaDatos Datos(
        string id = "n1",
        string tablon = BaseDePrueba.TablonInicial,
        string titulo = "Título",
        string html = "<p>Texto</p>",
        string color = "amarilla",
        int col = 1, int fila = 1, int ancho = 3, int alto = 3,
        string? recordatorio = null)
        => new(id, tablon, col, fila, ancho, alto, color, titulo, html, null, recordatorio);

    public static Nota NotaEnBase(
        string id = "n1",
        string tablon = BaseDePrueba.TablonInicial,
        EstadoNota estado = EstadoNota.Activa,
        string titulo = "Título",
        string html = "<p>Texto</p>")
        => new()
        {
            Id = id,
            TablonId = tablon,
            Col = 1,
            Fila = 1,
            Ancho = 3,
            Alto = 3,
            Color = "amarilla",
            Titulo = titulo,
            Html = html,
            Estado = estado,
        };
}