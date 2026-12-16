using Microsoft.Extensions.Logging;
using TablonNotas.Datos;

namespace TablonNotas.Servicios;

/// <summary>
/// Cada 30 segundos mira si alguna nota tiene un recordatorio que ya ha llegado y, si es así,
/// muestra el aviso de Windows. Los recordatorios que vencieron con la app cerrada se avisan al abrirla.
/// </summary>
public sealed class RecordatorioServicio(
    NotaServicio notas,
    NotificacionServicio avisos,
    ILogger<RecordatorioServicio> log) : IDisposable
{
    private static readonly TimeSpan Intervalo = TimeSpan.FromSeconds(30);
    private CancellationTokenSource? _cancelar;

    /// <summary>Se produce cuando el usuario pulsa el aviso de una nota (para abrirla en la ventana).</summary>
    public event Action<Nota>? NotaPulsada;

    /// <summary>Empieza a vigilar los recordatorios. Se llama una vez, cuando la base de datos ya está lista.</summary>
    public void Iniciar()
    {
        if (_cancelar is not null) return;
        _cancelar = new CancellationTokenSource();
        _ = VigilarAsync(_cancelar.Token);
    }

    private async Task VigilarAsync(CancellationToken cancelar)
    {
        using var reloj = new PeriodicTimer(Intervalo);
        try
        {
            do
            {
                try
                {
                    await AvisarPendientesAsync();
                }
                catch (Exception ex)
                {
                    // Un fallo puntual no debe parar la vigilancia: se apunta y se reintenta en el siguiente ciclo
                    log.LogError(ex, "Error al comprobar los recordatorios");
                }
            }
            while (await reloj.WaitForNextTickAsync(cancelar));
        }
        catch (OperationCanceledException)
        {
            // La app se está cerrando
        }
    }

    private async Task AvisarPendientesAsync()
    {
        foreach (var nota in await notas.PendientesDeAvisarAsync())
        {
            // Primero se apunta como avisada, para que un fallo al mostrar el aviso no lo repita cada 30 segundos
            await notas.MarcarAvisadaAsync(nota.Id);

            string texto = NotaServicio.TextoPlano(nota.Html).Trim();
            if (texto.Length == 0) texto = "Recordatorio de tu nota";

            log.LogInformation("Recordatorio de la nota {Id} ({Titulo})", nota.Id, nota.Titulo);
            avisos.Mostrar(
                string.IsNullOrWhiteSpace(nota.Titulo) ? "Recordatorio" : nota.Titulo,
                texto,
                () => NotaPulsada?.Invoke(nota));

            await Task.Delay(1500); // si hay varios a la vez, que no se pisen unos a otros
        }
    }

    public void Dispose()
    {
        _cancelar?.Cancel();
        _cancelar?.Dispose();
        _cancelar = null;
    }
}