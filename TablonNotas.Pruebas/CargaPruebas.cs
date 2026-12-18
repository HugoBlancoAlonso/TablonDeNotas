using System.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using TablonNotas.Datos;
using TablonNotas.Servicios;

namespace TablonNotas.Pruebas;

/// <summary>
/// Pruebas con muchos datos: 5 tablones con 500 notas cada uno (2.500 notas).
/// Los límites de tiempo son muy generosos: no buscan medir milisegundos, sino avisar si alguna operación
/// se vuelve absurdamente lenta (por ejemplo, 30 segundos) o pierde datos con muchas notas.
/// </summary>
[Trait("Categoria", "Carga")]
public class CargaPruebas : IDisposable
{
    private const int Tablones = 5;
    private const int NotasPorTablon = 500;

    private readonly BaseDePrueba _base = new();
    private readonly NotaServicio _notas;
    private readonly TablonServicio _tablones;
    private readonly string _carpeta = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "TablonNotasCarga-" + Guid.NewGuid());

    public CargaPruebas()
    {
        _notas = new NotaServicio(_base.Contextos);
        _tablones = new TablonServicio(_base.Contextos);
        Directory.CreateDirectory(_carpeta);
    }

    public void Dispose()
    {
        _base.Dispose();
        if (Directory.Exists(_carpeta)) Directory.Delete(_carpeta, recursive: true);
    }

    // Crea los tablones "carga-1" ... "carga-5", cada uno con 500 notas distribuidas en una cuadrícula
    private void Rellenar(EstadoNota estado = EstadoNota.Activa, DateTime? cambioEstado = null)
    {
        var lista = new List<Tablon>();
        for (int t = 1; t <= Tablones; t++)
        {
            var tablon = new Tablon { Id = $"carga-{t}", Nombre = $"Carga {t}", Creado = DateTime.UtcNow.AddDays(-t) };
            for (int i = 0; i < NotasPorTablon; i++)
            {
                tablon.Notas.Add(new Nota
                {
                    Id = $"c{t}-{i}",
                    TablonId = tablon.Id,
                    Col = 1 + (i % 20) * 8,
                    Fila = 1 + (i / 20) * 7,
                    Ancho = 7,
                    Alto = 6,
                    Color = "azul",
                    Titulo = $"Nota {i} del tablón {t}",
                    Html = $"<p>Texto de la nota {i}</p>",
                    Estado = estado,
                    CambioEstado = cambioEstado ?? DateTime.UtcNow,
                });
            }
            lista.Add(tablon);
        }
        _base.PonerTablones(lista);
    }

    private static async Task<TimeSpan> Medir(Func<Task> operacion)
    {
        var reloj = Stopwatch.StartNew();
        await operacion();
        return reloj.Elapsed;
    }

    private static void MenosDe(int segundos, TimeSpan real, string que)
        => Assert.True(real < TimeSpan.FromSeconds(segundos), $"{que} tardó {real.TotalSeconds:F1} s (el límite es {segundos} s).");

    [Fact]
    public async Task Guardar_500_notas_una_a_una_no_pierde_ninguna_y_es_razonablemente_rapido()
    {
        var tiempo = await Medir(async () =>
        {
            for (int i = 0; i < NotasPorTablon; i++)
                await _notas.GuardarAsync(Ejemplos.Datos($"n{i}", col: 1 + (i % 20) * 8, fila: 1 + (i / 20) * 7));
        });

        Assert.Equal(NotasPorTablon, _base.ContarNotas());
        MenosDe(30, tiempo, "Guardar 500 notas");
    }

    [Fact]
    public async Task Abrir_un_tablon_con_500_notas_las_devuelve_todas()
    {
        Rellenar();

        Tablon? tablon = null;
        var tiempo = await Medir(async () => tablon = await _tablones.ObtenerConNotasAsync("carga-3"));

        Assert.NotNull(tablon);
        Assert.Equal(NotasPorTablon, tablon.Notas.Count);
        MenosDe(5, tiempo, "Abrir un tablón de 500 notas");
    }

    [Fact]
    public async Task La_lista_de_tablones_cuenta_bien_con_2500_notas()
    {
        Rellenar();

        List<TablonResumen> resumenes = new();
        var tiempo = await Medir(async () => resumenes = await _tablones.ResumenesAsync());

        // El tablón inicial (sin notas) y los 5 de la prueba
        Assert.Equal(Tablones + 1, resumenes.Count);
        Assert.All(resumenes.Where(r => r.Id.StartsWith("carga-")), r => Assert.Equal(NotasPorTablon, r.Notas));
        MenosDe(5, tiempo, "Calcular el resumen de los tablones");
    }

    [Fact]
    public async Task Buscar_entre_2500_notas_encuentra_las_correctas()
    {
        Rellenar();

        List<ResultadoBusqueda> resultados = new();
        var tiempo = await Medir(async () => resultados = await _notas.BuscarAsync("del tablon 3")); // sin tilde: debe encontrar «tablón»

        Assert.Equal(NotasPorTablon, resultados.Count);
        Assert.All(resultados, r => Assert.Equal("carga-3", r.Nota.TablonId));
        MenosDe(10, tiempo, "Buscar entre 2.500 notas");
    }

    [Fact]
    public async Task Listar_el_archivo_con_muchas_notas_archivadas()
    {
        Rellenar(EstadoNota.Archivada);

        List<NotaEnLista> lista = new();
        var tiempo = await Medir(async () => lista = await _notas.ListarAsync(EstadoNota.Archivada));

        Assert.Equal(Tablones * NotasPorTablon, lista.Count);
        MenosDe(10, tiempo, "Listar 2.500 notas archivadas");
    }

    [Fact]
    public async Task Eliminar_para_siempre_un_tablon_de_500_notas_borra_solo_las_suyas()
    {
        Rellenar();

        await _tablones.EliminarAsync("carga-2"); // primero va a la papelera, con sus notas
        Assert.Equal(Tablones * NotasPorTablon, _base.ContarNotas());

        var tiempo = await Medir(() => _tablones.EliminarParaSiempreAsync("carga-2"));

        Assert.Equal((Tablones - 1) * NotasPorTablon, _base.ContarNotas());
        Assert.Null(_base.LeerNota("c2-0"));
        Assert.NotNull(_base.LeerNota("c1-0"));
        MenosDe(10, tiempo, "Eliminar un tablón de 500 notas");
    }

    [Fact]
    public async Task Vaciar_y_purgar_una_papelera_de_2500_notas()
    {
        Rellenar(EstadoNota.EnPapelera, DateTime.UtcNow.AddDays(-40));

        var purgar = await Medir(() => _notas.PurgarPapeleraAsync(30));

        Assert.Equal(0, _base.ContarNotas());
        MenosDe(10, purgar, "Purgar la papelera");
    }

    [Fact]
    public async Task Exportar_e_importar_2500_notas_no_pierde_nada()
    {
        Rellenar();
        string ruta = System.IO.Path.Combine(_carpeta, "copia.json");
        var copiaOrigen = new CopiaServicio(_base.Contextos, NullLogger<CopiaServicio>.Instance);
        using var destino = new BaseDePrueba();
        var copiaDestino = new CopiaServicio(destino.Contextos, NullLogger<CopiaServicio>.Instance);

        ResumenCopia exportado = new(0, 0), importado = new(0, 0);
        var tiempoExportar = await Medir(async () => exportado = await copiaOrigen.ExportarAsync(ruta));
        var copia = await copiaDestino.LeerAsync(ruta);
        var tiempoImportar = await Medir(async () => importado = await copiaDestino.ImportarAsync(copia));

        Assert.Equal(Tablones * NotasPorTablon, exportado.Notas);
        Assert.Equal(exportado, importado);
        Assert.Equal(Tablones * NotasPorTablon, destino.ContarNotas());
        Assert.True(new FileInfo(ruta).Length < 20 * 1024 * 1024, "La copia de 2.500 notas debería pesar muy poco.");
        MenosDe(15, tiempoExportar, "Exportar 2.500 notas");
        MenosDe(20, tiempoImportar, "Importar 2.500 notas");
    }

    [Fact]
    public async Task Guardar_en_paralelo_sobre_un_tablon_ya_lleno_no_pierde_ni_duplica()
    {
        Rellenar();

        // 100 guardados a la vez: 50 de notas nuevas y 50 que modifican notas que ya existían
        var tareas = new List<Task>();
        for (int i = 0; i < 50; i++)
        {
            tareas.Add(_notas.GuardarAsync(Ejemplos.Datos($"nueva-{i}", tablon: "carga-1")));
            tareas.Add(_notas.GuardarAsync(Ejemplos.Datos($"c1-{i}", tablon: "carga-1", titulo: "Cambiada")));
        }
        await Task.WhenAll(tareas);

        Assert.Equal(Tablones * NotasPorTablon + 50, _base.ContarNotas());
        Assert.Equal("Cambiada", _base.LeerNota("c1-10")!.Titulo);
    }
}