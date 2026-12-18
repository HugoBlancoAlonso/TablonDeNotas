using Microsoft.Extensions.Logging.Abstractions;
using TablonNotas.Datos;
using TablonNotas.Servicios;

namespace TablonNotas.Pruebas;

public class CopiaServicioPruebas : IDisposable
{
    private readonly BaseDePrueba _origen = new();
    private readonly BaseDePrueba _destino = new();
    private readonly string _carpeta = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "TablonNotasPruebas-" + Guid.NewGuid());

    private readonly CopiaServicio _copiaOrigen;
    private readonly CopiaServicio _copiaDestino;
    private readonly NotaServicio _notasOrigen;
    private readonly TablonServicio _tablonesOrigen;

    public CopiaServicioPruebas()
    {
        Directory.CreateDirectory(_carpeta);
        _copiaOrigen = new CopiaServicio(_origen.Contextos, NullLogger<CopiaServicio>.Instance);
        _copiaDestino = new CopiaServicio(_destino.Contextos, NullLogger<CopiaServicio>.Instance);
        _notasOrigen = new NotaServicio(_origen.Contextos);
        _tablonesOrigen = new TablonServicio(_origen.Contextos);
    }

    public void Dispose()
    {
        _origen.Dispose();
        _destino.Dispose();
        if (Directory.Exists(_carpeta)) Directory.Delete(_carpeta, recursive: true);
    }

    private string Ruta(string nombre) => System.IO.Path.Combine(_carpeta, nombre);

    // ---------- Exportar e importar ----------

    [Fact]
    public async Task Exportar_e_importar_en_otra_base_recupera_tablones_y_notas()
    {
        var cocina = await _tablonesOrigen.CrearAsync("Cocina");
        await _notasOrigen.GuardarAsync(Ejemplos.Datos("n1", titulo: "Receta", html: "<p>Harina</p>", color: "verde",
            col: 2, fila: 3, ancho: 4, alto: 5, tablon: cocina.Id, recordatorio: "2030-05-06T07:08:09Z"));
        await _notasOrigen.GuardarAsync(Ejemplos.Datos("n2", titulo: "Archivada"));
        await _notasOrigen.CambiarEstadoAsync("n2", EstadoNota.Archivada);

        var exportado = await _copiaOrigen.ExportarAsync(Ruta("copia.json"));
        var copia = await _copiaDestino.LeerAsync(Ruta("copia.json"));
        var importado = await _copiaDestino.ImportarAsync(copia);

        Assert.Equal(new ResumenCopia(2, 2), exportado); // el tablón inicial y "Cocina"
        Assert.Equal(exportado, importado);

        var nota = _destino.LeerNota("n1")!;
        Assert.Equal(cocina.Id, nota.TablonId);
        Assert.Equal("Receta", nota.Titulo);
        Assert.Equal("<p>Harina</p>", nota.Html);
        Assert.Equal("verde", nota.Color);
        Assert.Equal((2, 3, 4, 5), (nota.Col, nota.Fila, nota.Ancho, nota.Alto));
        Assert.Equal(new DateTime(2030, 5, 6, 7, 8, 9, DateTimeKind.Utc), nota.Recordatorio);
        Assert.Equal(EstadoNota.Archivada, _destino.LeerNota("n2")!.Estado);
    }

    [Fact]
    public async Task Exportar_no_deja_archivos_temporales()
    {
        await _copiaOrigen.ExportarAsync(Ruta("copia.json"));

        Assert.True(File.Exists(Ruta("copia.json")));
        Assert.False(File.Exists(Ruta("copia.json.tmp")));
    }

    [Fact]
    public async Task Exportar_sobre_una_copia_anterior_la_sustituye()
    {
        await _copiaOrigen.ExportarAsync(Ruta("copia.json"));
        await _notasOrigen.GuardarAsync(Ejemplos.Datos("nueva"));

        var resumen = await _copiaOrigen.ExportarAsync(Ruta("copia.json"));

        Assert.Equal(1, resumen.Notas);
        Assert.Equal(1, (await _copiaOrigen.LeerAsync(Ruta("copia.json"))).Tablones.Sum(t => t.Notas?.Count ?? 0));
    }

    [Fact]
    public async Task Importar_nunca_borra_lo_que_ya_hay_y_actualiza_lo_que_coincide()
    {
        _destino.PonerNota(Ejemplos.NotaEnBase("x", titulo: "Viejo"));
        _destino.PonerNota(Ejemplos.NotaEnBase("y", titulo: "No toca"));
        var copia = Copia(new TablonCopia(BaseDePrueba.TablonInicial, "Ideas de la app", null, new List<NotaCopia>
        {
            NotaDeCopia("x", titulo: "Nuevo"),
            NotaDeCopia("z", titulo: "Añadida"),
        }));

        await _copiaDestino.ImportarAsync(copia);

        Assert.Equal("Nuevo", _destino.LeerNota("x")!.Titulo);
        Assert.Equal("No toca", _destino.LeerNota("y")!.Titulo);
        Assert.Equal("Añadida", _destino.LeerNota("z")!.Titulo);
        Assert.Equal(3, _destino.ContarNotas());
    }

    [Fact]
    public async Task Importar_dos_veces_la_misma_copia_no_duplica_nada()
    {
        await _notasOrigen.GuardarAsync(Ejemplos.Datos("n1"));
        await _copiaOrigen.ExportarAsync(Ruta("copia.json"));
        var copia = await _copiaDestino.LeerAsync(Ruta("copia.json"));

        await _copiaDestino.ImportarAsync(copia);
        await _copiaDestino.ImportarAsync(copia);

        Assert.Equal(1, _destino.ContarNotas());
    }

    [Fact]
    public async Task Importar_corrige_los_valores_que_no_tienen_sentido()
    {
        var copia = Copia(new TablonCopia(BaseDePrueba.TablonInicial, "Ideas de la app", null, new List<NotaCopia>
        {
            NotaDeCopia("raro", col: -5, fila: 0, ancho: 0, alto: -1, color: "", estado: "loQueSea"),
        }));

        await _copiaDestino.ImportarAsync(copia);

        var nota = _destino.LeerNota("raro")!;
        Assert.Equal((1, 1, 1, 1), (nota.Col, nota.Fila, nota.Ancho, nota.Alto));
        Assert.Equal("amarilla", nota.Color);
        Assert.Equal(EstadoNota.Activa, nota.Estado);
    }

    [Fact]
    public async Task Importar_ignora_tablones_y_notas_sin_identificador()
    {
        var copia = Copia(
            new TablonCopia("", "Sin id", null),
            new TablonCopia(BaseDePrueba.TablonInicial, "Ideas de la app", null, new List<NotaCopia>
            {
                NotaDeCopia(""),
                NotaDeCopia(new string('x', 65)),
                NotaDeCopia("buena"),
            }));

        var resumen = await _copiaDestino.ImportarAsync(copia);

        Assert.Equal(new ResumenCopia(1, 1), resumen);
        Assert.Equal(1, _destino.ContarNotas());
    }

    [Fact]
    public async Task Importar_recorta_los_textos_demasiado_largos()
    {
        var copia = Copia(new TablonCopia(BaseDePrueba.TablonInicial, new string('N', 500), null, new List<NotaCopia>
        {
            NotaDeCopia("n1", titulo: new string('T', 500)),
        }));

        await _copiaDestino.ImportarAsync(copia);

        Assert.Equal(200, _destino.LeerNota("n1")!.Titulo.Length);
        using var db = _destino.Contextos.CreateDbContext();
        Assert.Equal(100, db.Tablones.Single(t => t.Id == BaseDePrueba.TablonInicial).Nombre.Length);
    }

    // ---------- Leer y comprobar el archivo ----------

    [Theory]
    [InlineData("esto no es json")]
    [InlineData("")]
    [InlineData("[1, 2, 3]")]
    [InlineData("{ \"version\": 1, \"app\": \"OtraApp\", \"exportado\": \"x\", \"tablones\": [] }")]
    [InlineData("{ \"version\": 1, \"app\": \"TablonNotas\", \"exportado\": \"x\" }")] // sin la lista de tablones
    public async Task Leer_rechaza_archivos_que_no_son_una_copia(string contenido)
    {
        await File.WriteAllTextAsync(Ruta("malo.json"), contenido);

        await Assert.ThrowsAsync<InvalidDataException>(() => _copiaDestino.LeerAsync(Ruta("malo.json")));
    }

    [Fact]
    public async Task Leer_rechaza_una_copia_de_una_version_mas_nueva()
    {
        string json = $"{{ \"version\": {CopiaServicio.VersionActual + 1}, \"app\": \"TablonNotas\", \"exportado\": \"x\", \"tablones\": [] }}";
        await File.WriteAllTextAsync(Ruta("nueva.json"), json);

        var error = await Assert.ThrowsAsync<InvalidDataException>(() => _copiaDestino.LeerAsync(Ruta("nueva.json")));

        Assert.Contains("versión más nueva", error.Message);
    }

    [Fact]
    public async Task Leer_no_toca_la_base_de_datos()
    {
        await _notasOrigen.GuardarAsync(Ejemplos.Datos("n1"));
        await _copiaOrigen.ExportarAsync(Ruta("copia.json"));

        await _copiaDestino.LeerAsync(Ruta("copia.json"));

        Assert.Equal(0, _destino.ContarNotas());
    }

    [Fact]
    public async Task Un_tablon_en_la_papelera_sigue_en_la_papelera_al_importar_la_copia()
    {
        var viejo = await _tablonesOrigen.CrearAsync("Viejo");
        await _notasOrigen.GuardarAsync(Ejemplos.Datos("n1", tablon: viejo.Id));
        await _tablonesOrigen.EliminarAsync(viejo.Id);

        await _copiaOrigen.ExportarAsync(Ruta("copia.json"));
        await _copiaDestino.ImportarAsync(await _copiaDestino.LeerAsync(Ruta("copia.json")));

        var tablonesDestino = new TablonServicio(_destino.Contextos);
        Assert.DoesNotContain(await tablonesDestino.ListarAsync(), t => t.Id == viejo.Id);
        Assert.Equal(viejo.Id, Assert.Single(await tablonesDestino.ListarEliminadosAsync()).Id);
        Assert.NotNull(_destino.LeerNota("n1")); // sus notas viajan con él
    }

    // ---------- Ayudas ----------

    private static CopiaSeguridad Copia(params TablonCopia[] tablones)
        => new(CopiaServicio.VersionActual, "TablonNotas", DateTime.UtcNow.ToString("o"), tablones.ToList());

    private static NotaCopia NotaDeCopia(
        string id, string titulo = "Título", int col = 1, int fila = 1, int ancho = 3, int alto = 3,
        string color = "amarilla", string estado = "Activa")
        => new(id, col, fila, ancho, alto, color, titulo, "<p>Texto</p>", estado, null, null, null, false);
}