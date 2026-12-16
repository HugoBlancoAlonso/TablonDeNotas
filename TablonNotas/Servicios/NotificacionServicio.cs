using System.Windows;

namespace TablonNotas.Servicios;

/// <summary>
/// Muestra avisos en el centro de notificaciones de Windows.
/// Usa el icono de la zona de notificaciones (NotifyIcon): es la forma más sencilla de hacerlo
/// en una app que no está instalada con MSIX. En el paso del icono en la bandeja se le añadirá un menú.
/// </summary>
public sealed class NotificacionServicio : IDisposable
{
    private System.Windows.Forms.NotifyIcon? _icono;
    private Action? _alPulsar;

    /// <summary>Muestra un aviso. Si el usuario lo pulsa, se ejecuta alPulsar. Se puede llamar desde cualquier hilo.</summary>
    public void Mostrar(string titulo, string texto, Action? alPulsar = null)
    {
        System.Windows.Application.Current.Dispatcher.Invoke(() =>
        {
            _icono ??= CrearIcono();
            _alPulsar = alPulsar;
            // Windows recorta los textos largos; es mejor acortarlos nosotros
            _icono.ShowBalloonTip(10000, Acortar(titulo, 60), Acortar(texto, 200), System.Windows.Forms.ToolTipIcon.Info);
        });
    }

    private System.Windows.Forms.NotifyIcon CrearIcono()
    {
        System.Drawing.Icon icono;
        try
        {
            // El icono del propio programa; si no se puede leer, uno genérico de Windows
            icono = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath ?? "") ?? System.Drawing.SystemIcons.Application;
        }
        catch (Exception)
        {
            icono = System.Drawing.SystemIcons.Application;
        }

        var nuevo = new System.Windows.Forms.NotifyIcon { Icon = icono, Text = "Tablón de notas", Visible = true };
        nuevo.BalloonTipClicked += (_, _) => _alPulsar?.Invoke();
        return nuevo;
    }

    private static string Acortar(string texto, int maximo)
        => texto.Length <= maximo ? texto : texto[..(maximo - 1)] + "…";

    public void Dispose()
    {
        if (_icono is null) return;
        _icono.Visible = false; // si no, el icono se queda en la bandeja hasta que se pasa el ratón por encima
        _icono.Dispose();
        _icono = null;
    }
}