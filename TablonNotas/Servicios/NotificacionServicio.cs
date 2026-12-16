namespace TablonNotas.Servicios;

/// <summary>
/// El icono de la app junto al reloj de Windows (la "bandeja del sistema"), con su menú,
/// y los avisos que Windows muestra desde él. Mientras el icono existe, la app puede seguir
/// funcionando con la ventana cerrada y avisar de los recordatorios.
/// </summary>
public sealed class NotificacionServicio : IDisposable
{
    private System.Windows.Forms.NotifyIcon? _icono;
    private Action? _alPulsar;

    // Lo que pasa cuando el usuario elige algo en el menú del icono; lo conecta MainWindow
    public event Action? AbrirSolicitado;
    public event Action? NuevaNotaSolicitada;
    public event Action? SalirSolicitado;

    /// <summary>Pone el icono en la bandeja. Se puede llamar varias veces: solo se crea una vez.</summary>
    public void Iniciar()
        => System.Windows.Application.Current.Dispatcher.Invoke(() => _icono ??= CrearIcono());

    /// <summary>Muestra un aviso de Windows. Si el usuario lo pulsa, se ejecuta alPulsar. Vale desde cualquier hilo.</summary>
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
        System.Drawing.Icon imagen;
        try
        {
            // El icono del propio programa; si no se puede leer, uno genérico de Windows
            imagen = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath ?? "") ?? System.Drawing.SystemIcons.Application;
        }
        catch (Exception)
        {
            imagen = System.Drawing.SystemIcons.Application;
        }

        var menu = new System.Windows.Forms.ContextMenuStrip();
        var abrir = new System.Windows.Forms.ToolStripMenuItem("Abrir Tablón de notas")
        {
            Font = new System.Drawing.Font(System.Windows.Forms.SystemInformation.MenuFont, System.Drawing.FontStyle.Bold) // la acción principal, en negrita
        };
        abrir.Click += (_, _) => AbrirSolicitado?.Invoke();
        var nueva = new System.Windows.Forms.ToolStripMenuItem("Nueva nota");
        nueva.Click += (_, _) => NuevaNotaSolicitada?.Invoke();
        var salir = new System.Windows.Forms.ToolStripMenuItem("Salir");
        salir.Click += (_, _) => SalirSolicitado?.Invoke();
        menu.Items.AddRange([abrir, nueva, new System.Windows.Forms.ToolStripSeparator(), salir]);

        var nuevo = new System.Windows.Forms.NotifyIcon
        {
            Icon = imagen,
            Text = "Tablón de notas",
            ContextMenuStrip = menu,
            Visible = true,
        };
        // Un clic con el botón izquierdo abre la ventana; el derecho muestra el menú (lo hace Windows)
        nuevo.MouseClick += (_, e) =>
        {
            if (e.Button == System.Windows.Forms.MouseButtons.Left) AbrirSolicitado?.Invoke();
        };
        nuevo.BalloonTipClicked += (_, _) => _alPulsar?.Invoke();
        return nuevo;
    }

    private static string Acortar(string texto, int maximo)
        => texto.Length <= maximo ? texto : texto[..(maximo - 1)] + "…";

    public void Dispose()
    {
        if (_icono is null) return;
        _icono.Visible = false; // si no, el icono se queda en la bandeja hasta que se pasa el ratón por encima
        _icono.ContextMenuStrip?.Dispose();
        _icono.Dispose();
        _icono = null;
    }
}