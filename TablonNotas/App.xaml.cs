using System.Windows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using TablonNotas.Datos;
using TablonNotas.Servicios;

namespace TablonNotas;

public partial class App : Application
{
    /// <summary>El contenedor: sabe crear cada servicio y le da lo que necesita.</summary>
    public static IServiceProvider Servicios { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        ConfigurarRegistro();

        var coleccion = new ServiceCollection();
        ConfigurarServicios(coleccion);
        Servicios = coleccion.BuildServiceProvider();

        // La ventana principal ya no la crea App.xaml (StartupUri): la pide el contenedor
        Servicios.GetRequiredService<MainWindow>().Show();
    }

    /// <summary>Carpeta de los archivos de registro: %LocalAppData%\TablonNotas\logs</summary>
    public static string CarpetaRegistro { get; } = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TablonNotas", "logs");

    // Un archivo por día (tablon-20261216.log); se conservan los 14 últimos y los anteriores se borran solos
    private void ConfigurarRegistro()
    {
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning) // EF Core y demás: solo avisos y errores
            .WriteTo.File(
                System.IO.Path.Combine(CarpetaRegistro, "tablon-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 14,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {SourceContext} {Message:lj}{NewLine}{Exception}")
            .CreateLogger();

        Log.Information("===== Tablón de notas arrancando =====");

        // Errores que nadie ha atrapado: se apuntan antes de que la app se cierre (o se sigue, en el caso de la ventana)
        DispatcherUnhandledException += (_, args) =>
        {
            Log.Error(args.Exception, "Error no controlado en la ventana");
            MessageBox.Show(
                $"Ha ocurrido un error inesperado:\n\n{args.Exception.Message}\n\nSe ha guardado en el registro:\n{CarpetaRegistro}",
                "Tablón de notas", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true; // la app sigue abierta
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            Log.Fatal(args.ExceptionObject as Exception, "Error fatal; la app se cierra");
            Log.CloseAndFlush();
        };
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            Log.Error(args.Exception, "Error en una tarea en segundo plano");
            args.SetObserved();
        };
    }

    // Aquí se registra todo lo que la app necesita. Si en el futuro se añade un servicio (registro, recordatorios...),
    // se apunta en esta lista y ya puede pedirse por el constructor de quien lo use.
    private static void ConfigurarServicios(IServiceCollection servicios)
    {
        // Fábrica de contextos: cada operación pide el suyo y lo cierra al terminar
        servicios.AddDbContextFactory<TablonContexto>(TablonContexto.Configurar);

        // ILogger<T> en cualquier constructor: todo lo que se escriba va a los archivos de Serilog
        servicios.AddLogging(logging => logging.AddSerilog(dispose: false));

        servicios.AddSingleton<NotaServicio>();
        servicios.AddSingleton<TablonServicio>();
        servicios.AddSingleton<AjustesServicio>();
        servicios.AddSingleton<CopiaServicio>();
        servicios.AddSingleton<NotificacionServicio>();
        servicios.AddSingleton<RecordatorioServicio>();

        servicios.AddSingleton<MainWindow>();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Log.Information("Tablón de notas se cierra");
        (Servicios as IDisposable)?.Dispose();
        Log.CloseAndFlush(); // asegura que lo último queda escrito en el archivo
        base.OnExit(e);
    }
}