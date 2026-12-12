using System.Diagnostics;
using System.Text.Json;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Web.WebView2.Core;
using TablonNotas.Datos;
using TablonNotas.Servicios;

namespace TablonNotas;

public partial class MainWindow : Window
{
    private readonly NotaServicio _notas = new();
    private readonly TablonServicio _tablones = new();

    // Tablón que está abierto en la página
    private string _tablonActivo = "";

    public MainWindow()
    {
        InitializeComponent();
        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            // Crea la base de datos, o la actualiza, si hace falta. Así la app funciona también
            // en un ordenador donde nunca se ha ejecutado Update-Database.
            await using (var db = new TablonContexto())
            {
                await db.Database.MigrateAsync();
            }

            await Navegador.EnsureCoreWebView2Async();

            // Hay que suscribirse ANTES de navegar, para no perder el primer mensaje (app.lista)
            Navegador.CoreWebView2.WebMessageReceived += Navegador_MensajeRecibido;

            string carpetaWeb = System.IO.Path.Combine(AppContext.BaseDirectory, "wwwroot");
            Navegador.CoreWebView2.SetVirtualHostNameToFolderMapping(
                "app.local", carpetaWeb, CoreWebView2HostResourceAccessKind.Allow);

            Navegador.CoreWebView2.Navigate("https://app.local/index.html");
        }
        catch (Exception ex)
        {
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
        await EnviarListaTablonesAsync();
        EnviarAJs(TipoMensaje.TablonCargar, new TablonCargado(
            tablon.Id,
            tablon.Nombre,
            tablon.Notas.Select(n => n.ADatos()).ToList()));
    }

    // El primer tablón de la lista; si no hay ninguno, se crea uno
    private async Task<string> TablonInicialAsync()
    {
        var tablones = await _tablones.ListarAsync();
        if (tablones.Count > 0) return tablones[0].Id;

        var nuevo = await _tablones.CrearAsync("Mi primer tablón");
        return nuevo.Id;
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

                case TipoMensaje.NotaEliminar:
                    {
                        var eliminada = mensaje.Datos.Deserialize<NotaEliminada>(PuenteJson.Opciones);
                        if (eliminada is null) break;
                        await _notas.EliminarAsync(eliminada.Id);
                        Debug.WriteLine($"[JS -> C#] nota.eliminar: {eliminada.Id} -> eliminada");
                        break;
                    }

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
                        Debug.WriteLine($"[JS -> C#] tablon.eliminar: {datos.Id} -> eliminado");

                        // Si era el tablón abierto, se abre otro; si no, solo se actualiza la lista
                        if (datos.Id == _tablonActivo) await AbrirTablonAsync(await TablonInicialAsync());
                        else await EnviarListaTablonesAsync();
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
            EnviarAJs(TipoMensaje.Error, new ErrorPuente(ex.Message));
        }
    }
}