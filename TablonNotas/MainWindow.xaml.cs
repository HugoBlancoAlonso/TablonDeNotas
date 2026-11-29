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
    private const string TablonInicial = "ideas-de-la-app";

    private readonly NotaServicio _notas = new();
    private readonly TablonServicio _tablones = new();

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

    // Lee el tablón de la base de datos y se lo manda a la página
    private async Task CargarTablonAsync(string tablonId)
    {
        var tablon = await _tablones.ObtenerConNotasAsync(tablonId);
        if (tablon is null)
        {
            EnviarAJs(TipoMensaje.Error, new ErrorPuente($"No existe el tablón \"{tablonId}\"."));
            return;
        }

        var datos = new TablonCargado(
            tablon.Id,
            tablon.Nombre,
            tablon.Notas.Select(n => n.ADatos()).ToList());
        EnviarAJs(TipoMensaje.TablonCargar, datos);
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
                    await CargarTablonAsync(TablonInicial);
                    break;

                case TipoMensaje.NotaGuardar:
                    var nota = mensaje.Datos.Deserialize<NotaDatos>(PuenteJson.Opciones);
                    if (nota is null) break;
                    await _notas.GuardarAsync(nota);
                    Debug.WriteLine(
                        $"[JS -> C#] nota.guardar: \"{nota.Titulo}\" ({nota.Id}) " +
                        $"col={nota.Col} fila={nota.Fila} tamaño={nota.Ancho}x{nota.Alto} color={nota.Color} -> guardada");
                    break;

                case TipoMensaje.NotaEliminar:
                    var eliminada = mensaje.Datos.Deserialize<NotaEliminada>(PuenteJson.Opciones);
                    if (eliminada is null) break;
                    await _notas.EliminarAsync(eliminada.Id);
                    Debug.WriteLine($"[JS -> C#] nota.eliminar: {eliminada.Id} -> eliminada");
                    break;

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