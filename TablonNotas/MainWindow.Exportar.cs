using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using System.IO;
using System.Text.Json;
using System.Windows;

namespace TablonNotas;

// Exportar el tablón abierto a una imagen PNG o a un PDF.
// Es la misma ventana (MainWindow) repartida en dos archivos, para que MainWindow.xaml.cs no crezca más.
public partial class MainWindow
{
    // La respuesta de la página con el tamaño del tablón preparado
    private TaskCompletionSource<MedidasExport>? _medidasExportacion;

    private async Task ExportarTablonAsync(PedirExportar pedido)
    {
        bool pdf = pedido.Formato == "pdf";
        string extension = pdf ? ".pdf" : ".png";

        var dialogo = new SaveFileDialog
        {
            Title = pdf ? "Exportar el tablón a PDF" : "Exportar el tablón a imagen",
            Filter = pdf ? "Documento PDF (*.pdf)|*.pdf" : "Imagen PNG (*.png)|*.png",
            FileName = NombreDeArchivo(pedido.Nombre) + extension,
            DefaultExt = extension,
            AddExtension = true,
            OverwritePrompt = true,
        };
        if (dialogo.ShowDialog(this) != true) return; // canceló: no hay nada que avisar

        _medidasExportacion = new TaskCompletionSource<MedidasExport>(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            // 1. La página quita la barra lateral y los botones, y deja el tablón entero a su tamaño real
            EnviarAJs(TipoMensaje.ExportarPreparar, new { });
            var medidas = await _medidasExportacion.Task.WaitAsync(TimeSpan.FromSeconds(15));
            if (medidas.Error is not null)
            {
                EnviarResultadoExportacion(false, medidas.Error);
                return;
            }

            // 2. Se captura
            if (pdf) await GuardarPdfAsync(dialogo.FileName, medidas);
            else await GuardarPngAsync(dialogo.FileName, medidas);

            _log.LogInformation("Tablón exportado a {Ruta} ({Ancho}x{Alto})", dialogo.FileName, medidas.Ancho, medidas.Alto);
            EnviarResultadoExportacion(true, "Tablón exportado: " + System.IO.Path.GetFileName(dialogo.FileName));
        }
        catch (TimeoutException)
        {
            _log.LogError("La página no respondió al preparar la exportación");
            EnviarResultadoExportacion(false, "No se pudo preparar el tablón para exportarlo. Inténtalo de nuevo.");
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "No se pudo exportar el tablón a {Ruta}", dialogo.FileName);
            EnviarResultadoExportacion(false, "No se pudo exportar el tablón: " + ex.Message);
        }
        finally
        {
            _medidasExportacion = null;
            EnviarAJs(TipoMensaje.ExportarTerminar, new { }); // la página vuelve a su aspecto normal
        }
    }

    // Imagen: se le pide al motor del navegador una captura de todo el tablón, aunque no quepa en la ventana
    private async Task GuardarPngAsync(string ruta, MedidasExport medidas)
    {
        // El doble de resolución si la imagen no resulta enorme; si lo es, tamaño normal
        double escala = medidas.Ancho * 2 <= 6000 && medidas.Alto * 2 <= 6000 ? 2 : 1;

        string parametros = JsonSerializer.Serialize(new
        {
            format = "png",
            captureBeyondViewport = true,
            clip = new { x = 0, y = 0, width = medidas.Ancho, height = medidas.Alto, scale = escala },
        });
        string respuesta = await Navegador.CoreWebView2.CallDevToolsProtocolMethodAsync("Page.captureScreenshot", parametros);

        using var documento = JsonDocument.Parse(respuesta);
        string datos = documento.RootElement.GetProperty("data").GetString() ?? "";
        await File.WriteAllBytesAsync(ruta, Convert.FromBase64String(datos));
    }

    // PDF: una sola página del tamaño exacto del tablón, con los colores de fondo
    private async Task GuardarPdfAsync(string ruta, MedidasExport medidas)
    {
        var ajustes = Navegador.CoreWebView2.Environment.CreatePrintSettings();
        ajustes.ShouldPrintBackgrounds = true;
        ajustes.ShouldPrintHeaderAndFooter = false;
        ajustes.MarginTop = ajustes.MarginBottom = ajustes.MarginLeft = ajustes.MarginRight = 0;
        ajustes.ScaleFactor = 1;
        ajustes.PageWidth = medidas.Ancho / 96.0;           // 96 píxeles CSS = 1 pulgada
        ajustes.PageHeight = medidas.Alto / 96.0 + 0.02;    // unos píxeles de más para que no salte una segunda página en blanco

        bool bien = await Navegador.CoreWebView2.PrintToPdfAsync(ruta, ajustes);
        if (!bien) throw new IOException("Windows no pudo crear el PDF.");
    }

    private void EnviarResultadoExportacion(bool ok, string mensaje)
        => EnviarAJs(TipoMensaje.ExportarResultado, new ResultadoCopia(ok, mensaje));

    // "Ideas de la app" -> "Ideas de la app"; quita lo que Windows no admite en un nombre de archivo
    private static string NombreDeArchivo(string? nombre)
    {
        string limpio = string.Concat((nombre ?? "").Select(c => System.IO.Path.GetInvalidFileNameChars().Contains(c) ? '-' : c)).Trim();
        return limpio.Length == 0 ? "tablon" : limpio;
    }
}