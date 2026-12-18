using TablonNotas.Datos;
using TablonNotas.Servicios;

namespace TablonNotas.Pruebas;

public class TablonServicioPruebas : IDisposable
{
    private readonly BaseDePrueba _base = new();
    private readonly TablonServicio _tablones;
    private readonly NotaServicio _notas;

    public TablonServicioPruebas()
    {
        _tablones = new TablonServicio(_base.Contextos);
        _notas = new NotaServicio(_base.Contextos);
    }

    public void Dispose() => _base.Dispose();

    [Fact]
    public async Task Al_empezar_existe_el_tablon_inicial()
    {
        var lista = await _tablones.ListarAsync();

        var unico = Assert.Single(lista);
        Assert.Equal(BaseDePrueba.TablonInicial, unico.Id);
    }

    [Theory]
    [InlineData("Mis viajes", "mis-viajes")]
    [InlineData("  Mis   viajes  ", "mis-viajes")]
    [InlineData("Camión y árbol", "camion-y-arbol")]
    [InlineData("Año 2026!", "ano-2026")]
    public async Task Crear_saca_el_identificador_del_nombre(string nombre, string idEsperado)
    {
        var tablon = await _tablones.CrearAsync(nombre);

        Assert.Equal(idEsperado, tablon.Id);
        Assert.Equal(nombre.Trim(), tablon.Nombre);
    }

    [Fact]
    public async Task Crear_con_un_nombre_repetido_anade_un_numero_al_identificador()
    {
        var segundo = await _tablones.CrearAsync("Ideas de la app"); // el tablón inicial ya usa "ideas-de-la-app"
        var tercero = await _tablones.CrearAsync("Ideas de la app");

        Assert.Equal("ideas-de-la-app-2", segundo.Id);
        Assert.Equal("ideas-de-la-app-3", tercero.Id);
    }

    [Fact]
    public async Task Crear_con_solo_simbolos_usa_un_identificador_por_defecto()
    {
        var tablon = await _tablones.CrearAsync("???");

        Assert.Equal("tablon", tablon.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Crear_con_nombre_vacio_falla(string nombre)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _tablones.CrearAsync(nombre));
    }

    [Fact]
    public async Task Renombrar_cambia_el_nombre_pero_no_el_identificador()
    {
        await _tablones.RenombrarAsync(BaseDePrueba.TablonInicial, "  Otro nombre ");

        var tablon = Assert.Single(await _tablones.ListarAsync());
        Assert.Equal(BaseDePrueba.TablonInicial, tablon.Id);
        Assert.Equal("Otro nombre", tablon.Nombre);
    }

    [Fact]
    public async Task Renombrar_un_tablon_que_no_existe_falla()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => _tablones.RenombrarAsync("no-existe", "Nombre"));
    }

    [Fact]
    public async Task Renombrar_con_nombre_vacio_falla()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _tablones.RenombrarAsync(BaseDePrueba.TablonInicial, " "));
    }

    [Fact]
    public async Task No_se_puede_eliminar_el_ultimo_tablon()
    {
        // Esta es la regla de la versión 1. En la v2 está previsto poder borrar todos los tablones:
        // cuando se cambie, esta prueba tendrá que cambiar con ella.
        await Assert.ThrowsAsync<InvalidOperationException>(() => _tablones.EliminarAsync(BaseDePrueba.TablonInicial));
    }

    [Fact]
    public async Task Eliminar_un_tablon_que_no_existe_no_hace_nada()
    {
        await _tablones.CrearAsync("Otro");

        await _tablones.EliminarAsync("no-existe"); // no lanza

        Assert.Equal(2, (await _tablones.ListarAsync()).Count);
    }

    [Fact]
    public async Task Eliminar_un_tablon_borra_tambien_sus_notas()
    {
        var otro = await _tablones.CrearAsync("Otro");
        await _notas.GuardarAsync(Ejemplos.Datos("en-otro", tablon: otro.Id));
        await _notas.GuardarAsync(Ejemplos.Datos("en-inicial"));

        await _tablones.EliminarAsync(otro.Id);

        Assert.Null(_base.LeerNota("en-otro"));
        Assert.NotNull(_base.LeerNota("en-inicial"));
    }

    [Fact]
    public async Task Listar_ordena_del_mas_antiguo_al_mas_reciente()
    {
        var a = await _tablones.CrearAsync("A");
        await Task.Delay(20); // para que las fechas de creación sean distintas
        var b = await _tablones.CrearAsync("B");

        var ids = (await _tablones.ListarAsync()).Select(t => t.Id).ToList();

        Assert.Equal(new[] { BaseDePrueba.TablonInicial, a.Id, b.Id }, ids);
    }

    [Fact]
    public async Task ObtenerConNotas_devuelve_solo_las_notas_activas()
    {
        await _notas.GuardarAsync(Ejemplos.Datos("activa"));
        await _notas.GuardarAsync(Ejemplos.Datos("archivada"));
        await _notas.GuardarAsync(Ejemplos.Datos("borrada"));
        await _notas.CambiarEstadoAsync("archivada", EstadoNota.Archivada);
        await _notas.CambiarEstadoAsync("borrada", EstadoNota.EnPapelera);

        var tablon = await _tablones.ObtenerConNotasAsync(BaseDePrueba.TablonInicial);

        Assert.NotNull(tablon);
        var nota = Assert.Single(tablon.Notas);
        Assert.Equal("activa", nota.Id);
    }

    [Fact]
    public async Task ObtenerConNotas_de_un_tablon_que_no_existe_devuelve_null()
    {
        Assert.Null(await _tablones.ObtenerConNotasAsync("no-existe"));
    }

    [Fact]
    public async Task Resumenes_cuentan_solo_las_notas_activas()
    {
        await _notas.GuardarAsync(Ejemplos.Datos("a"));
        await _notas.GuardarAsync(Ejemplos.Datos("b"));
        await _notas.GuardarAsync(Ejemplos.Datos("c"));
        await _notas.CambiarEstadoAsync("c", EstadoNota.EnPapelera);

        var resumen = Assert.Single(await _tablones.ResumenesAsync());

        Assert.Equal(2, resumen.Notas);
    }

    [Fact]
    public async Task Resumenes_traen_fechas_en_UTC_y_la_modificacion_no_es_anterior_a_la_creacion()
    {
        await _notas.GuardarAsync(Ejemplos.Datos("a"));

        var resumen = Assert.Single(await _tablones.ResumenesAsync());

        Assert.EndsWith("Z", resumen.Creado);
        Assert.EndsWith("Z", resumen.Modificado);
        Assert.True(DateTime.Parse(resumen.Modificado) >= DateTime.Parse(resumen.Creado));
    }

    [Fact]
    public async Task Resumenes_de_un_tablon_sin_notas_usan_la_fecha_de_creacion_como_modificacion()
    {
        var resumen = Assert.Single(await _tablones.ResumenesAsync());

        Assert.Equal(resumen.Creado, resumen.Modificado);
    }
}
