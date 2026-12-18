using System.IO;
using System.Text.Json;

namespace TablonNotas.Servicios;

/// <summary>Dónde estaba la ventana al cerrar la app, en unidades de WPF (independientes de la escala de pantalla).</summary>
public class PosicionVentana
{
    public double Izquierda { get; set; }
    public double Arriba { get; set; }
    public double Ancho { get; set; }
    public double Alto { get; set; }
    public bool Maximizada { get; set; }
}

/// <summary>Las preferencias del usuario. Se guardan en %LocalAppData%\TablonNotas\ajustes.json</summary>
public class Ajustes
{
    public string Tema { get; set; } = "sistema";     // "claro", "oscuro" o "sistema" (el de Windows)
    public string Estilo { get; set; } = "clasico";   // "clasico" o "moderno"
    public bool BarraOculta { get; set; }             // barra lateral oculta
    public bool CerrarABandeja { get; set; } = true;  // al cerrar la ventana, la app sigue en la bandeja (para los recordatorios)
    public string? UltimoTablon { get; set; }         // el tablón que estaba abierto la última vez
    public PosicionVentana? Ventana { get; set; }     // posición y tamaño de la ventana al cerrar
}

/// <summary>Lee y guarda los ajustes en un archivo JSON.</summary>
public class AjustesServicio
{
    private static readonly string RutaPorDefecto = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TablonNotas", "ajustes.json");

    // camelCase en el archivo (tema, estilo, barraOculta...) y con sangría para poder leerlo a mano
    private static readonly JsonSerializerOptions Opciones = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    private readonly SemaphoreSlim _cerrojo = new(1, 1);
    private readonly string _ruta;

    /// <summary>Usa el archivo de siempre: %LocalAppData%\TablonNotas\ajustes.json</summary>
    public AjustesServicio() : this(RutaPorDefecto) { }

    /// <summary>Usa otro archivo. Solo lo emplean las pruebas (el proyecto de pruebas ve los miembros internal).</summary>
    internal AjustesServicio(string ruta)
    {
        _ruta = ruta;
        Actuales = Cargar(ruta);
    }

    /// <summary>Los ajustes actuales, ya leídos del archivo (o los valores por defecto si no existe).</summary>
    public Ajustes Actuales { get; private set; }

    private static Ajustes Cargar(string ruta)
    {
        try
        {
            if (!File.Exists(ruta)) return new Ajustes();
            var ajustes = JsonSerializer.Deserialize<Ajustes>(File.ReadAllText(ruta), Opciones) ?? new Ajustes();

            // Si alguien ha editado el archivo a mano y ha puesto un valor raro, se vuelve al de por defecto
            if (ajustes.Tema is not ("claro" or "oscuro" or "sistema")) ajustes.Tema = "sistema";
            if (ajustes.Estilo is not ("clasico" or "moderno")) ajustes.Estilo = "clasico";
            return ajustes;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            // Archivo dañado o ilegible: la app arranca con los valores por defecto
            return new Ajustes();
        }
    }

    /// <summary>Aplica los cambios que llegan de la página (solo los campos que vienen) y guarda.</summary>
    public async Task CambiarAsync(CambioAjustes cambio)
    {
        if (cambio.Tema is "claro" or "oscuro" or "sistema") Actuales.Tema = cambio.Tema;
        if (cambio.Estilo is "clasico" or "moderno") Actuales.Estilo = cambio.Estilo;
        if (cambio.BarraOculta is bool oculta) Actuales.BarraOculta = oculta;
        if (cambio.CerrarABandeja is bool bandeja) Actuales.CerrarABandeja = bandeja;
        await GuardarAsync();
    }

    /// <summary>Recuerda dónde está la ventana, para abrirla igual la próxima vez.</summary>
    public async Task GuardarVentanaAsync(PosicionVentana posicion)
    {
        Actuales.Ventana = posicion;
        await GuardarAsync();
    }

    /// <summary>Recuerda cuál es el tablón abierto, para volver a él al arrancar.</summary>
    public async Task RecordarTablonAsync(string id)
    {
        if (Actuales.UltimoTablon == id) return;
        Actuales.UltimoTablon = id;
        try
        {
            await GuardarAsync();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // No poder recordar el tablón no es motivo para que falle abrirlo
        }
    }

    public async Task GuardarAsync()
    {
        await _cerrojo.WaitAsync();
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(_ruta)!);
            string json = JsonSerializer.Serialize(Actuales, Opciones);

            // Se escribe en un archivo temporal y luego se sustituye: si algo falla a medias, no queda un archivo roto
            string temporal = _ruta + ".tmp";
            await File.WriteAllTextAsync(temporal, json);
            File.Move(temporal, _ruta, overwrite: true);
        }
        finally
        {
            _cerrojo.Release();
        }
    }
}