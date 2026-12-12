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
    string? Modificada = null);  // fecha ISO 8601; la pone C# al guardar

/// <summary>Datos de "nota.eliminar".</summary>
public record NotaEliminada(string Id);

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

/// <summary>Datos de "error".</summary>
public record ErrorPuente(string Mensaje);

/// <summary>Nombres de los tipos de mensaje, para no escribirlos a mano en dos sitios.</summary>
public static class TipoMensaje
{
    // JavaScript -> C#
    public const string AppLista = "app.lista";
    public const string NotaGuardar = "nota.guardar";
    public const string NotaEliminar = "nota.eliminar";
    public const string TablonAbrir = "tablon.abrir";
    public const string TablonCrear = "tablon.crear";
    public const string TablonRenombrar = "tablon.renombrar";
    public const string TablonEliminar = "tablon.eliminar";

    // C# -> JavaScript
    public const string TablonCargar = "tablon.cargar";
    public const string TablonesLista = "tablones.lista";
    public const string Error = "error";
}

public static class PuenteJson
{
    // camelCase en el JSON (tipo, datos, tablonId...) y PascalCase en C# (Tipo, Datos, TablonId...)
    public static readonly JsonSerializerOptions Opciones = new(JsonSerializerDefaults.Web);
}