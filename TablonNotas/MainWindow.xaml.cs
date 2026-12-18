using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;
using TablonNotas.Datos;
using TablonNotas.Servicios;

namespace TablonNotas;

public partial class MainWindow : Window
{
    // Las notas de la papelera se borran para siempre pasado este tiempo
    private const int DiasEnPapelera = 30;

    // Los servicios llegan por el constructor: los crea y les da lo que necesitan App.xaml.cs (inyección de dependencias)
    private readonly IDbContextFactory<TablonContexto> _fabrica;
    private readonly NotaServicio _notas;
    private readonly TablonServicio _tablones;
    private readonly AjustesServicio _ajustes;
    private readonly RecordatorioServicio _recordatorios;
    private readonly NotificacionServicio _bandeja;
    private readonly CopiaServicio _copias;
    private bool _saliendo;          // true cuando se elige "Salir": entonces cerrar la ventana cierra la app de verdad
    private bool _avisoBandejaDado;  // el aviso "sigue en la bandeja" se da una sola vez por sesión
    private readonly ILogger<MainWindow> _log;

    // Tablón que está abierto en la página
    private string _tablonActivo = "";

    public MainWindow(
        IDbContextFactory<TablonContexto> fabrica,
        NotaServicio notas,
        TablonServicio tablones,
        AjustesServicio ajustes,
        RecordatorioServicio recordatorios,
        NotificacionServicio bandeja,
        CopiaServicio copias,
        ILogger<MainWindow> log)
    {
        _fabrica = fabrica;
        _notas = notas;
        _tablones = tablones;
        _ajustes = ajustes;
        _recordatorios = recordatorios;
        _bandeja = bandeja;
        _copias = copias;
        _log = log;

        // Si Windows se apaga o se cierra la sesión, la app no debe quedarse en la bandeja impidiéndolo
        Application.Current.SessionEnding += (_, _) => _saliendo = true;

        // Menú del icono de la bandeja
        _bandeja.AbrirSolicitado += MostrarVentana;
        _bandeja.NuevaNotaSolicitada += () =>
        {
            MostrarVentana();
            if (Navegador.CoreWebView2 is not null) EnviarAJs(TipoMensaje.NotaNueva, new { });
        };
        _bandeja.SalirSolicitado += () =>
        {
            _saliendo = true;
            Close();
        };

        // Al pulsar el aviso de Windows de una nota, se trae la ventana al frente y se abre esa nota
        _recordatorios.NotaPulsada += async nota => await MostrarNotaAsync(nota);

        InitializeComponent();

        // Con menos ancho que esto las notas quedarían fuera de la vista; con el tamaño recordado se abre como se cerró
        MinWidth = 900;
        MinHeight = 560;
        RestaurarPosicion();
        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            // Crea la base de datos, o la actualiza, si hace falta. Así la app funciona también
            // en un ordenador donde nunca se ha ejecutado Update-Database.
            await using (var db = await _fabrica.CreateDbContextAsync())
            {
                await db.Database.MigrateAsync();
            }

            // Limpia la papelera: se borran las notas que llevan en ella más de 30 días
            await _notas.PurgarPapeleraAsync(DiasEnPapelera);
            await _tablones.PurgarPapeleraAsync(DiasEnPapelera); // y los tablones que llevan más de 30 días

            // La ventana ya se pinta con el tema elegido (barra de título y fondo), antes de que cargue la página
            AplicarTemaVentana(EsOscuro(_ajustes.Actuales.Tema));

            await Navegador.EnsureCoreWebView2Async();

            // Hay que suscribirse ANTES de navegar, para no perder el primer mensaje (app.lista)
            Navegador.CoreWebView2.WebMessageReceived += Navegador_MensajeRecibido;

            // Los ajustes llegan a la página antes de que se ejecute nada de ella (window.AJUSTES),
            // así el tema y el estilo se aplican sin parpadeo.
            string ajustesJson = JsonSerializer.Serialize(_ajustes.Actuales, PuenteJson.Opciones);
            await Navegador.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync($"window.AJUSTES = {ajustesJson};");

            string carpetaWeb = System.IO.Path.Combine(AppContext.BaseDirectory, "wwwroot");
            Navegador.CoreWebView2.SetVirtualHostNameToFolderMapping(
                "app.local", carpetaWeb, CoreWebView2HostResourceAccessKind.Allow);

            Navegador.CoreWebView2.Navigate("https://app.local/index.html");
            _bandeja.Iniciar(); // el icono junto al reloj de Windows
            _recordatorios.Iniciar(); // la base de datos ya está lista: se empieza a vigilar los recordatorios
            _log.LogInformation("Ventana iniciada (base de datos: {Ruta})", TablonContexto.RutaBase);
        }
        catch (Exception ex)
        {
            _log.LogCritical(ex, "No se pudo iniciar la aplicación");
            MessageBox.Show($"No se pudo iniciar la aplicación:\n\n{ex.Message}", "Tablón de notas",
                MessageBoxButton.OK, MessageBoxImage.Error);
            Close();
        }
    }

    // ---------- C# -> JavaScript ----------
    // Envía { "tipo": "...", "datos": { ... } } a la página
    private void EnviarAJs<T>(string tipo, T datos)
    {
        string json = JsonSerializer.Serialize(new { tipo, datos }, PuenteJson.Opciones);
        Navegador.CoreWebView2.PostWebMessageAsJson(json);
        Debug.WriteLine($"[C# -> JS] {tipo}");
    }

    // La lista de tablones de la barra lateral, marcando el que está abierto
    private async Task EnviarListaTablonesAsync()
    {
        var tablones = await _tablones.ResumenesAsync();
        EnviarAJs(TipoMensaje.TablonesLista, new ListaTablones(tablones, _tablonActivo));
    }

    // Abre un tablón: actualiza la barra lateral y manda sus notas a la página
    private async Task AbrirTablonAsync(string id)
    {
        var tablon = await _tablones.ObtenerConNotasAsync(id);
        if (tablon is null)
        {
            EnviarAJs(TipoMensaje.Error, new ErrorPuente($"No existe el tablón \"{id}\"."));
            return;
        }

        _tablonActivo = tablon.Id;
        await _ajustes.RecordarTablonAsync(tablon.Id); // la próxima vez se abrirá este
        await EnviarListaTablonesAsync();
        EnviarAJs(TipoMensaje.TablonCargar, new TablonCargado(
            tablon.Id,
            tablon.Nombre,
            tablon.Notas.Select(n => n.ADatos()).ToList()));
    }

    // ---------- Copias de seguridad ----------
    private const string FiltroCopias = "Copia de Tablón de notas (*.json)|*.json|Todos los archivos (*.*)|*.*";

    private void ResultadoDeCopia(bool ok, string mensaje)
        => EnviarAJs(TipoMensaje.CopiaResultado, new ResultadoCopia(ok, mensaje));

    private async Task ExportarCopiaAsync()
    {
        var dialogo = new SaveFileDialog
        {
            Title = "Guardar copia de seguridad",
            Filter = FiltroCopias,
            FileName = $"TablonNotas-copia-{DateTime.Now:yyyy-MM-dd}.json",
            DefaultExt = ".json",
            AddExtension = true,
            OverwritePrompt = true,
        };
        if (dialogo.ShowDialog(this) != true) return; // canceló: no hay nada que avisar

        try
        {
            var resumen = await _copias.ExportarAsync(dialogo.FileName);
            ResultadoDeCopia(true, $"Copia guardada: {resumen.Tablones} tablones y {resumen.Notas} notas.");
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "No se pudo exportar la copia a {Ruta}", dialogo.FileName);
            ResultadoDeCopia(false, "No se pudo guardar la copia: " + ex.Message);
        }
    }

    private async Task ImportarCopiaAsync()
    {
        var dialogo = new OpenFileDialog
        {
            Title = "Elegir copia de seguridad",
            Filter = FiltroCopias,
            CheckFileExists = true,
        };
        if (dialogo.ShowDialog(this) != true) return;

        try
        {
            var copia = await _copias.LeerAsync(dialogo.FileName);
            int notas = copia.Tablones.Sum(t => t.Notas?.Count ?? 0);

            var respuesta = MessageBox.Show(this,
                $"La copia tiene {copia.Tablones.Count} tablones y {notas} notas.\n\n" +
                "Se añadirán a lo que ya tienes. Los tablones y las notas que ya existan se actualizarán con los de la copia. " +
                "No se borra nada.\n\n¿Importar?",
                "Importar copia de seguridad", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (respuesta != MessageBoxResult.Yes) return;

            var resumen = await _copias.ImportarAsync(copia);

            // La página vuelve a cargar la lista de tablones y el tablón abierto, con lo nuevo
            await AbrirTablonAsync(string.IsNullOrEmpty(_tablonActivo) ? await TablonInicialAsync() : _tablonActivo);
            ResultadoDeCopia(true, $"Copia importada: {resumen.Tablones} tablones y {resumen.Notas} notas.");
        }
        catch (System.IO.InvalidDataException ex)
        {
            ResultadoDeCopia(false, ex.Message); // el archivo no es una copia válida: el mensaje ya es claro
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "No se pudo importar la copia {Ruta}", dialogo.FileName);
            ResultadoDeCopia(false, "No se pudo importar la copia: " + ex.Message);
        }
    }

    // ---------- Posición y tamaño de la ventana ----------
    private void RestaurarPosicion()
    {
        var p = _ajustes.Actuales.Ventana;
        if (p is null) return;
        if (!double.IsFinite(p.Izquierda) || !double.IsFinite(p.Arriba) || !double.IsFinite(p.Ancho) || !double.IsFinite(p.Alto)) return;
        if (p.Ancho < MinWidth || p.Alto < MinHeight) return;

        // Si estaba en un monitor que ya no está conectado, no se usa: la ventana se abriría fuera de la pantalla
        var pantallas = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
                                 SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        var visible = Rect.Intersect(pantallas, new Rect(p.Izquierda, p.Arriba, p.Ancho, p.Alto));
        if (visible.IsEmpty || visible.Width < 200 || visible.Height < 100) return;

        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = p.Izquierda;
        Top = p.Arriba;
        Width = p.Ancho;
        Height = p.Alto;
        if (p.Maximizada) WindowState = WindowState.Maximized;
    }

    private void GuardarPosicion()
    {
        try
        {
            // Maximizada o minimizada, lo que se recuerda es el tamaño "normal" (RestoreBounds)
            var r = WindowState == WindowState.Normal ? new Rect(Left, Top, Width, Height) : RestoreBounds;
            if (r.IsEmpty) return;
            var posicion = new PosicionVentana
            {
                Izquierda = r.Left,
                Arriba = r.Top,
                Ancho = r.Width,
                Alto = r.Height,
                Maximizada = WindowState == WindowState.Maximized,
            };
            // En un hilo aparte: esperar aquí un guardado asíncrono en el hilo de la ventana podría bloquearse
            Task.Run(() => _ajustes.GuardarVentanaAsync(posicion)).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "No se pudo recordar la posición de la ventana"); // no es motivo para impedir que se cierre
        }
    }

    // Cierra la ventana (la X): si está activado, la app no termina, sigue en la bandeja para avisar de los recordatorios
    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        GuardarPosicion(); // al cerrar del todo y también al esconder la ventana en la bandeja

        if (!_saliendo && _ajustes.Actuales.CerrarABandeja)
        {
            e.Cancel = true;
            Hide();
            if (!_avisoBandejaDado)
            {
                _avisoBandejaDado = true;
                _bandeja.Mostrar("Tablón de notas sigue abierto",
                    "Está en la bandeja del sistema para avisarte de tus recordatorios. Para cerrarlo del todo, usa «Salir» en el menú de su icono.");
            }
            return;
        }
        base.OnClosing(e);
    }

    // Trae la ventana al frente (desde la bandeja, o si estaba minimizada u oculta)
    private void MostrarVentana()
    {
        Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
    }

    // Trae la ventana al frente, abre el tablón de la nota y la señala
    private async Task MostrarNotaAsync(Nota nota)
    {
        try
        {
            MostrarVentana();
            await AbrirTablonAsync(nota.TablonId);
            EnviarAJs(TipoMensaje.NotaDestacar, new AccionNota(nota.Id));
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "No se pudo abrir la nota {Id} desde su aviso", nota.Id);
        }
    }

    // El primer tablón de la lista; si no hay ninguno, se crea uno
    private async Task<string> TablonInicialAsync()
    {
        var tablones = await _tablones.ListarAsync();

        // El que estaba abierto la última vez, si todavía existe
        string? ultimo = _ajustes.Actuales.UltimoTablon;
        if (ultimo is not null && tablones.Any(t => t.Id == ultimo)) return ultimo;

        if (tablones.Count > 0) return tablones[0].Id;

        var nuevo = await _tablones.CrearAsync("Mi primer tablón");
        return nuevo.Id;
    }

    // "archivo" y "papelera" son los nombres de las dos listas que ve la página
    private static EstadoNota EstadoDeVista(string vista) => vista switch
    {
        "archivo" => EstadoNota.Archivada,
        "papelera" => EstadoNota.EnPapelera,
        _ => throw new ArgumentException($"Lista desconocida: \"{vista}\"."),
    };

    private async Task EnviarListaNotasAsync(string vista)
    {
        var notas = await _notas.ListarAsync(EstadoDeVista(vista));
        // La papelera también guarda los tablones eliminados
        var tablones = vista == "papelera" ? await _tablones.ListarEliminadosAsync() : null;
        EnviarAJs(TipoMensaje.ListaNotas, new ListaNotas(vista, notas, tablones));
    }

    // ---------- Tema de la ventana de Windows ----------
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr ventana, int atributo, ref int valor, int tamano);

    // "sistema" significa el tema de Windows, que se lee del registro (0 = oscuro)
    private static bool EsOscuro(string tema)
    {
        if (tema == "oscuro") return true;
        if (tema != "sistema") return false;

        using var clave = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        return clave?.GetValue("AppsUseLightTheme") is int valor && valor == 0;
    }

    // Pone la barra de título, el fondo de la ventana y el fondo de la página mientras carga
    // del color del tema, para que no se vea ningún destello blanco con el tema oscuro.
    private void AplicarTemaVentana(bool oscuro)
    {
        var fondo = oscuro ? (R: 0x15, G: 0x1a, B: 0x22) : (R: 0xf7, G: 0xf8, B: 0xfa); // el --fondo de cada tema
        Background = new System.Windows.Media.SolidColorBrush(
            System.Windows.Media.Color.FromRgb((byte)fondo.R, (byte)fondo.G, (byte)fondo.B));
        Navegador.DefaultBackgroundColor = System.Drawing.Color.FromArgb(fondo.R, fondo.G, fondo.B);

        IntPtr manejador = new WindowInteropHelper(this).Handle;
        if (manejador == IntPtr.Zero) return;
        int valor = oscuro ? 1 : 0;
        // 20 en Windows 10 (versión 2004 en adelante) y Windows 11; 19 en las versiones anteriores de Windows 10
        if (DwmSetWindowAttribute(manejador, 20, ref valor, sizeof(int)) != 0)
            DwmSetWindowAttribute(manejador, 19, ref valor, sizeof(int));
    }

    // ---------- JavaScript -> C# ----------
    // Llega un mensaje de JavaScript: { "tipo": "...", "datos": { ... } }
    private async void Navegador_MensajeRecibido(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            var mensaje = JsonSerializer.Deserialize<Mensaje>(e.WebMessageAsJson, PuenteJson.Opciones);
            if (mensaje is null) return;

            switch (mensaje.Tipo)
            {
                case TipoMensaje.AppLista:
                    Debug.WriteLine("[JS -> C#] app.lista: la página está lista");
                    await AbrirTablonAsync(await TablonInicialAsync());
                    break;

                // ----- Notas -----
                case TipoMensaje.NotaGuardar:
                    {
                        var nota = mensaje.Datos.Deserialize<NotaDatos>(PuenteJson.Opciones);
                        if (nota is null) break;
                        await _notas.GuardarAsync(nota);
                        Debug.WriteLine(
                            $"[JS -> C#] nota.guardar: \"{nota.Titulo}\" ({nota.Id}) " +
                            $"col={nota.Col} fila={nota.Fila} tamaño={nota.Ancho}x{nota.Alto} color={nota.Color} -> guardada");
                        break;
                    }

                case TipoMensaje.NotaPapelera:
                    {
                        var datos = mensaje.Datos.Deserialize<AccionNota>(PuenteJson.Opciones);
                        if (datos is null) break;
                        await _notas.CambiarEstadoAsync(datos.Id, EstadoNota.EnPapelera);
                        Debug.WriteLine($"[JS -> C#] nota.papelera: {datos.Id} -> en la papelera");
                        break;
                    }

                case TipoMensaje.NotaArchivar:
                    {
                        var datos = mensaje.Datos.Deserialize<AccionNota>(PuenteJson.Opciones);
                        if (datos is null) break;
                        await _notas.CambiarEstadoAsync(datos.Id, EstadoNota.Archivada);
                        Debug.WriteLine($"[JS -> C#] nota.archivar: {datos.Id} -> archivada");
                        break;
                    }

                case TipoMensaje.NotaRestaurar:
                    {
                        var datos = mensaje.Datos.Deserialize<AccionNota>(PuenteJson.Opciones);
                        if (datos is null) break;
                        var restaurada = await _notas.CambiarEstadoAsync(datos.Id, EstadoNota.Activa);
                        Debug.WriteLine($"[JS -> C#] nota.restaurar: {datos.Id} -> en su tablón");

                        // Desde una lista (archivo o papelera) se refresca esa lista;
                        // desde el botón "Deshacer" del tablón, la nota vuelve a dibujarse en él
                        if (datos.Vista is not null) await EnviarListaNotasAsync(datos.Vista);
                        else EnviarAJs(TipoMensaje.NotaRestaurada, restaurada.ADatos());
                        break;
                    }

                case TipoMensaje.NotaEliminar:
                    {
                        var datos = mensaje.Datos.Deserialize<AccionNota>(PuenteJson.Opciones);
                        if (datos is null) break;
                        await _notas.EliminarAsync(datos.Id);
                        Debug.WriteLine($"[JS -> C#] nota.eliminar: {datos.Id} -> eliminada para siempre");
                        if (datos.Vista is not null) await EnviarListaNotasAsync(datos.Vista);
                        break;
                    }

                case TipoMensaje.PapeleraVaciar:
                    await _notas.VaciarPapeleraAsync();
                    await _tablones.VaciarPapeleraAsync();
                    Debug.WriteLine("[JS -> C#] papelera.vaciar -> papelera vacía");
                    await EnviarListaNotasAsync("papelera");
                    break;

                case TipoMensaje.ListaPedir:
                    {
                        var datos = mensaje.Datos.Deserialize<PedirLista>(PuenteJson.Opciones);
                        if (datos is null) break;
                        Debug.WriteLine($"[JS -> C#] lista.pedir: {datos.Vista}");
                        if (datos.Vista == "tablones") await EnviarListaTablonesAsync(); // Todos los tablones
                        else await EnviarListaNotasAsync(datos.Vista);
                        break;
                    }

                // ----- Ajustes y ventana -----
                case TipoMensaje.AjustesGuardar:
                    {
                        var cambio = mensaje.Datos.Deserialize<CambioAjustes>(PuenteJson.Opciones);
                        if (cambio is null) break;
                        await _ajustes.CambiarAsync(cambio);
                        Debug.WriteLine(
                            $"[JS -> C#] ajustes.guardar: tema={_ajustes.Actuales.Tema} estilo={_ajustes.Actuales.Estilo} " +
                            $"barraOculta={_ajustes.Actuales.BarraOculta} -> guardados");
                        break;
                    }

                case TipoMensaje.VentanaTema:
                    {
                        var datos = mensaje.Datos.Deserialize<TemaAplicado>(PuenteJson.Opciones);
                        if (datos is not null) AplicarTemaVentana(datos.Oscuro);
                        break;
                    }

                // ----- Copias de seguridad -----
                case TipoMensaje.CopiaExportar:
                    await ExportarCopiaAsync();
                    break;

                case TipoMensaje.CopiaImportar:
                    await ImportarCopiaAsync();
                    break;

                // ----- Exportar el tablón a imagen o PDF -----
                case TipoMensaje.TablonExportar:
                    {
                        var datos = mensaje.Datos.Deserialize<PedirExportar>(PuenteJson.Opciones);
                        if (datos is not null) await ExportarTablonAsync(datos);
                        break;
                    }

                case TipoMensaje.ExportarMedidas:
                    {
                        var datos = mensaje.Datos.Deserialize<MedidasExport>(PuenteJson.Opciones);
                        if (datos is not null) _medidasExportacion?.TrySetResult(datos);
                        break;
                    }

                // ----- Registro -----
                case TipoMensaje.RegistroJs:
                    {
                        var datos = mensaje.Datos.Deserialize<EntradaRegistro>(PuenteJson.Opciones);
                        if (datos is null) break;
                        var nivel = datos.Nivel switch { "error" => LogLevel.Error, "warn" => LogLevel.Warning, _ => LogLevel.Information };
                        _log.Log(nivel, "[JavaScript] {Mensaje}", datos.Mensaje);
                        break;
                    }

                // ----- Búsqueda -----
                case TipoMensaje.NotasBuscar:
                    {
                        var datos = mensaje.Datos.Deserialize<PedirBusqueda>(PuenteJson.Opciones);
                        if (datos is null) break;
                        var resultados = await _notas.BuscarAsync(datos.Consulta);
                        Debug.WriteLine($"[JS -> C#] notas.buscar: \"{datos.Consulta}\" -> {resultados.Count} resultados");
                        EnviarAJs(TipoMensaje.NotasResultados, new ResultadosBusqueda(datos.Consulta, resultados));
                        break;
                    }

                // ----- Tablones -----
                case TipoMensaje.TablonAbrir:
                    {
                        var datos = mensaje.Datos.Deserialize<IdTablon>(PuenteJson.Opciones);
                        if (datos is null) break;
                        Debug.WriteLine($"[JS -> C#] tablon.abrir: {datos.Id}");
                        await AbrirTablonAsync(datos.Id);
                        break;
                    }

                case TipoMensaje.TablonCrear:
                    {
                        var datos = mensaje.Datos.Deserialize<TablonNuevo>(PuenteJson.Opciones);
                        if (datos is null) break;
                        var creado = await _tablones.CrearAsync(datos.Nombre);
                        Debug.WriteLine($"[JS -> C#] tablon.crear: \"{creado.Nombre}\" ({creado.Id}) -> creado");
                        await AbrirTablonAsync(creado.Id); // el tablón nuevo se abre solo
                        break;
                    }

                case TipoMensaje.TablonRenombrar:
                    {
                        var datos = mensaje.Datos.Deserialize<TablonRenombrado>(PuenteJson.Opciones);
                        if (datos is null) break;
                        await _tablones.RenombrarAsync(datos.Id, datos.Nombre);
                        Debug.WriteLine($"[JS -> C#] tablon.renombrar: {datos.Id} -> \"{datos.Nombre}\"");
                        await EnviarListaTablonesAsync();
                        break;
                    }

                case TipoMensaje.TablonEliminar:
                    {
                        var datos = mensaje.Datos.Deserialize<IdTablon>(PuenteJson.Opciones);
                        if (datos is null) break;
                        await _tablones.EliminarAsync(datos.Id);
                        Debug.WriteLine($"[JS -> C#] tablon.eliminar: {datos.Id} -> en la papelera");

                        // Si era el tablón abierto, se abre otro; si no, solo se actualiza la lista
                        if (datos.Id == _tablonActivo) await AbrirTablonAsync(await TablonInicialAsync());
                        else await EnviarListaTablonesAsync();
                        break;
                    }

                case TipoMensaje.TablonRestaurar:
                    {
                        var datos = mensaje.Datos.Deserialize<IdTablon>(PuenteJson.Opciones);
                        if (datos is null) break;
                        await _tablones.RestaurarAsync(datos.Id);
                        Debug.WriteLine($"[JS -> C#] tablon.restaurar: {datos.Id} -> fuera de la papelera");
                        await EnviarListaTablonesAsync();        // vuelve a la barra lateral
                        await EnviarListaNotasAsync("papelera"); // y desaparece de la papelera
                        break;
                    }

                case TipoMensaje.TablonEliminarDefinitivo:
                    {
                        var datos = mensaje.Datos.Deserialize<IdTablon>(PuenteJson.Opciones);
                        if (datos is null) break;
                        await _tablones.EliminarParaSiempreAsync(datos.Id);
                        Debug.WriteLine($"[JS -> C#] tablon.eliminarDefinitivo: {datos.Id} -> eliminado para siempre");
                        await EnviarListaNotasAsync("papelera");
                        break;
                    }

                default:
                    Debug.WriteLine($"[JS -> C#] mensaje desconocido: {mensaje.Tipo}");
                    break;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[JS -> C#] error: {ex}");
            _log.LogError(ex, "Error al procesar un mensaje de la página");
            EnviarAJs(TipoMensaje.Error, new ErrorPuente(ex.Message));
        }
    }
}