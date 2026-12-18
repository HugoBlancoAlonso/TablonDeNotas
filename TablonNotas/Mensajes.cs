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

/// <summary>Un tablón que está en la papelera. Eliminado es una fecha ISO 8601 en UTC.</summary>
public record TablonEliminado(string Id, string Nombre, int Notas, string Eliminado);

/// <summary>Datos de "lista.notas". Los tablones de la papelera solo vienen en la vista "papelera".</summary>
public record ListaNotas(string Vista, List<NotaEnLista> Notas, List<TablonEliminado>? Tablones = null);

/// <summary>Datos de "tablon.cargar".</summary>
public record TablonCargado(string TablonId, string Nombre, List<NotaDatos> Notas);

// ---------- Tablones ----------

/// <summary>Datos de "tablon.abrir", "tablon.eliminar", "tablon.restaurar" y "tablon.eliminarDefinitivo".</summary>
public record IdTablon(string Id);

/// <summary>Datos de "tablon.crear".</summary>
public record TablonNuevo(string Nombre);

/// <summary>Datos de "tablon.renombrar".</summary>
public record TablonRenombrado(string Id, string Nombre);

/// <summary>Un tablón en la lista de la barra lateral. Creado y Modificado son fechas ISO 8601 en UTC.</summary>
public record TablonResumen(string Id, string Nombre, int Notas, string Creado, string Modificado);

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
public record CambioAjustes(string? Tema = null, string? Estilo = null, bool? BarraOculta = null, bool? CerrarABandeja = null);

/// <summary>Datos de "tablon.exportar": en qué formato ("png" o "pdf") y cómo se llama el tablón.</summary>
public record PedirExportar(string Formato, string? Nombre = null);

/// <summary>Datos de "exportar.medidas": el tamaño en píxeles del tablón preparado, o un error si no se puede exportar.</summary>
public record MedidasExport(int Ancho = 0, int Alto = 0, string? Error = null);

/// <summary>Datos de "copia.resultado": el texto que la página muestra al terminar de exportar o importar.</summary>
public record ResultadoCopia(bool Ok, string Mensaje);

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
    public const string TablonEliminar = "tablon.eliminar";                 // enviar el tablón a la papelera
    public const string TablonRestaurar = "tablon.restaurar";               // sacarlo de la papelera
    public const string TablonEliminarDefinitivo = "tablon.eliminarDefinitivo"; // borrarlo para siempre (solo desde la papelera)
    public const string RegistroJs = "registro.js";        // un error de JavaScript, para apuntarlo en el archivo de registro

    // C# -> JavaScript
    public const string TablonCargar = "tablon.cargar";
    public const string TablonesLista = "tablones.lista";
    public const string ListaNotas = "lista.notas";
    public const string NotaRestaurada = "nota.restaurada";
    public const string NotasResultados = "notas.resultados";
    public const string CopiaExportar = "copia.exportar";  // elegir dónde guardar la copia y guardarla
    public const string CopiaImportar = "copia.importar";  // elegir un archivo de copia e importarlo
    public const string TablonExportar = "tablon.exportar";  // pedir exportar el tablón abierto a imagen o PDF
    public const string ExportarMedidas = "exportar.medidas"; // la página responde con el tamaño del tablón ya preparado
    public const string NotaNueva = "nota.nueva";          // crear una nota (desde el menú del icono de la bandeja)
    public const string CopiaResultado = "copia.resultado"; // C# -> JS: cómo ha ido (ver ResultadoCopia)
    public const string ExportarPreparar = "exportar.preparar";   // C# -> JS: deja el tablón listo para capturarlo
    public const string ExportarTerminar = "exportar.terminar";   // C# -> JS: vuelve a la vista normal
    public const string ExportarResultado = "exportar.resultado"; // C# -> JS: cómo ha ido (ver ResultadoCopia)
    public const string NotaDestacar = "nota.destacar";    // abrir el tablón de una nota y señalarla (al pulsar un aviso)
    public const string Error = "error";
}

public static class PuenteJson
{
    // camelCase en el JSON (tipo, datos, tablonId...) y PascalCase en C# (Tipo, Datos, TablonId...)
    public static readonly JsonSerializerOptions Opciones = new(JsonSerializerDefaults.Web);
}