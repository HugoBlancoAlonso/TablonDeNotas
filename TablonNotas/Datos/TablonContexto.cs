using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using System.IO;

namespace TablonNotas.Datos;

/// <summary>La base de datos de la app: un archivo SQLite con las tablas Tablones y Notas.</summary>
public class TablonContexto : DbContext
{
    // Constructor que usa la inyección de dependencias: las opciones (SQLite y la ruta) llegan desde App.xaml.cs
    public TablonContexto(DbContextOptions<TablonContexto> opciones) : base(opciones) { }

    // Constructor sin parámetros: lo usan las herramientas de migraciones (Add-Migration, Update-Database)
    public TablonContexto() { }

    public DbSet<Tablon> Tablones => Set<Tablon>();
    public DbSet<Nota> Notas => Set<Nota>();

    /// <summary>Ruta del archivo de la base de datos: %LocalAppData%\TablonNotas\tablon.db</summary>
    public static string RutaBase { get; } = CrearRutaBase();

    private static string CrearRutaBase()
    {
        string carpeta = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TablonNotas");
        Directory.CreateDirectory(carpeta); // si la carpeta no existe, se crea
        return System.IO.Path.Combine(carpeta, "tablon.db");
    }

    /// <summary>Cómo se conecta a la base de datos. Lo comparten la app (App.xaml.cs) y las migraciones.</summary>
    public static void Configurar(DbContextOptionsBuilder opciones)
        => opciones.UseSqlite($"Data Source={RutaBase}");

    protected override void OnConfiguring(DbContextOptionsBuilder opciones)
    {
        // Si la inyección de dependencias ya lo configuró, no se toca; si no (migraciones), se configura aquí
        if (!opciones.IsConfigured) Configurar(opciones);
    }

    // SQLite no guarda la zona horaria de las fechas: al leerlas se marcan como UTC,
    // así JavaScript recibe "2026-11-05T10:24:00Z" y las convierte bien a la hora local.
    protected override void ConfigureConventions(ModelConfigurationBuilder configuracion)
        => configuracion.Properties<DateTime>().HaveConversion<FechaUtcConvertidor>();

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        modelo.Entity<Tablon>(tablon =>
        {
            tablon.HasKey(t => t.Id);
            tablon.Property(t => t.Nombre).IsRequired();

            // El tablón que existe desde el principio. Los demás los creará el usuario.
            tablon.HasData(new Tablon
            {
                Id = "ideas-de-la-app",
                Nombre = "Ideas de la app",
                Creado = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc),
            });
        });

        modelo.Entity<Nota>(nota =>
        {
            nota.HasKey(n => n.Id);
            nota.Property(n => n.Color).IsRequired();

            // Cada nota pertenece a un tablón; al borrar el tablón se borran sus notas
            nota.HasOne(n => n.Tablon)
                .WithMany(t => t.Notas)
                .HasForeignKey(n => n.TablonId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}

/// <summary>Al leer una fecha de la base de datos, la marca como UTC.</summary>
public class FechaUtcConvertidor : ValueConverter<DateTime, DateTime>
{
    public FechaUtcConvertidor()
        : base(fecha => fecha, fecha => DateTime.SpecifyKind(fecha, DateTimeKind.Utc))
    {
    }
}