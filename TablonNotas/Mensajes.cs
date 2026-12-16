using System.Text.Json;

namespace TablonNotas;

/// <summary>Sobre común de todos los mensajes entre JavaScript y C#: { "tipo": "...", "datos": { ... } }</summary>
public record Mensaje(string Tipo, JsonElement Datos);

/// <summary>
/// Una nota completa. Se usa en "nota.guardar" (JavaScript a C#)
/// y dentro de "tablon.cargar" (C# a JavaScript).
/// </summary>
public record NotaDatos(
    string Id,
    string TablonId,
    int Col,
    int Fila,
    int Ancho,
    int Alto,
    string Color,      // "amarilla", "azul", "verde"... (sin el prefijo "nota--")
    string Titulo,
    string Html,       // contenido de la nota con su formato
    string? Modificada = null,   // fecha ISO 8601; la pone C# al guardar
    string? Recordatorio = null);  // fecha ISO 8601 en UTC del aviso de Windows, o null si no tiene

/// <summary>
/// Datos de "nota.papelera", "nota.archivar", "nota.restaurar" y "nota.eliminar".
/// Vista indica desde qué lista se pidió ("archivo" o "papelera"); es null si se pidió desde el tablón.
/// </summary>
public record AccionNota(string Id, string? Vista = null);

/// <summary>Datos de "lista.pedir": qué lista quiere ver la página ("archivo" o "papelera").</summary>
public record PedirLista(string Vista);

/// <summary>Una nota en la lista de archivo o de papelera.</summary>
public record NotaEnLista(NotaDatos Nota, string TablonNombre, string CambioEstado);

/// <summary>Datos de "lista.notas".</summary>
public record ListaNotas(string Vista, List<NotaEnLista> Notas);

/// <summary>Datos de "tablon.cargar".</summary>
public record TablonCargado(string TablonId, string Nombre, List<NotaDatos> Notas);

// ---------- Tablones ----------

/// <summary>Datos de "tablon.abrir" y "tablon.eliminar".</summary>
public record IdTablon(string Id);

/// <summary>Datos de "tablon.crear".</summary>
public record TablonNuevo(string Nombre);

/// <summary>Datos de "tablon.renombrar".</summary>
public record TablonRenombrado(string Id, string Nombre);

/// <summary>Un tablón en la lista de la barra lateral.</summary>
public record TablonResumen(string Id, string Nombre, int Notas);

/// <summary>Datos de "tablones.lista": todos los tablones y cuál está abierto.</summary>
public record ListaTablones(List<TablonResumen> Tablones, string Activo);

// ---------- Búsqueda ----------

/// <summary>Datos de "notas.buscar".</summary>
public record PedirBusqueda(string Consulta);

/// <summary>Una nota que contiene lo buscado, con un trozo de su texto (Extracto) para mostrarlo.</summary>
public record ResultadoBusqueda(NotaDatos Nota, string TablonNombre, string Extracto);

/// <summary>Datos de "notas.resultados". Repite la consulta para que la página descarte respuestas antiguas.</summary>
public record ResultadosBusqueda(string Consulta, List<ResultadoBusqueda> Resultados);

// ---------- Ajustes y ventana ----------

/// <summary>
/// Datos de "ajustes.guardar". Solo trae los campos que han cambiado: los que vienen vacíos se dejan como estaban.
/// </summary>
public record CambioAjustes(string? Tema = null, string? Estilo = null, bool? BarraOculta = null);

/// <summary>Datos de "ventana.tema": la página avisa del tema que se está viendo, para ajustar la ventana de Windows.</summary>
public record TemaAplicado(bool Oscuro);

/// <summary>Datos de "error".</summary>
public record ErrorPuente(string Mensaje);

/// <summary>Nombres de los tipos de mensaje, para no escribirlos a mano en dos sitios.</summary>
/// <summary>Un aviso de JavaScript para el registro. Nivel: "error", "warn" o "info".</summary>
public record EntradaRegistro(string Nivel, string Mensaje);

public static class TipoMensaje
{
    // JavaScript -> C#
    public const string AppLista = "app.lista";
    public const string NotaGuardar = "nota.guardar";
    public const string NotaPapelera = "nota.papelera";    // enviar a la papelera
    public const string NotaArchivar = "nota.archivar";
    public const string NotaRestaurar = "nota.restaurar";  // devolver al tablón desde la papelera o el archivo
    public const string NotaEliminar = "nota.eliminar";    // borrar para siempre (solo desde la papelera)
    public const string PapeleraVaciar = "papelera.vaciar";
    public const string ListaPedir = "lista.pedir";
    public const string NotasBuscar = "notas.buscar";
    public const string AjustesGuardar = "ajustes.guardar";
    public const string VentanaTema = "ventana.tema";
    public const string TablonAbrir = "tablon.abrir";
    public const string TablonCrear = "tablon.crear";
    public const string TablonRenombrar = "tablon.renombrar";
    public const string TablonEliminar = "tablon.eliminar";
    public const string RegistroJs = "registro.js";        // un error de JavaScript, para apuntarlo en el archivo de registro

    // C# -> JavaScript
    public const string TablonCargar = "tablon.cargar";
    public const string TablonesLista = "tablones.lista";
    public const string ListaNotas = "lista.notas";
    public const string NotaRestaurada = "nota.restaurada";
    public const string NotasResultados = "notas.resultados";
    public const string NotaDestacar = "nota.destacar";    // abrir el tablón de una nota y señalarla (al pulsar un aviso)
    public const string Error = "error";
}

public static class PuenteJson
{
    // camelCase en el JSON (tipo, datos, tablonId...) y PascalCase en C# (Tipo, Datos, TablonId...)
    public static readonly JsonSerializerOptions Opciones = new(JsonSerializerDefaults.Web);
}