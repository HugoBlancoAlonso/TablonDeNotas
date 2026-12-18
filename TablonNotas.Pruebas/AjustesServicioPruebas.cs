using TablonNotas.Servicios;

namespace TablonNotas.Pruebas;

public class AjustesServicioPruebas : IDisposable
{
    private readonly string _carpeta = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "TablonNotasPruebas-" + Guid.NewGuid());
    private string Archivo => System.IO.Path.Combine(_carpeta, "ajustes.json");

    public void Dispose()
    {
        if (Directory.Exists(_carpeta)) Directory.Delete(_carpeta, recursive: true);
    }

    [Fact]
    public void Sin_archivo_se_usan_los_valores_por_defecto()
    {
        var ajustes = new AjustesServicio(Archivo).Actuales;

        Assert.Equal("sistema", ajustes.Tema);
        Assert.Equal("clasico", ajustes.Estilo);
        Assert.False(ajustes.BarraOculta);
        Assert.True(ajustes.CerrarABandeja);
        Assert.Null(ajustes.UltimoTablon);
        Assert.Null(ajustes.Ventana);
    }

    [Fact]
    public async Task Los_cambios_se_guardan_y_otra_instancia_los_lee()
    {
        var servicio = new AjustesServicio(Archivo);

        await servicio.CambiarAsync(new CambioAjustes("oscuro", "moderno", true, false));

        var leidos = new AjustesServicio(Archivo).Actuales;
        Assert.Equal("oscuro", leidos.Tema);
        Assert.Equal("moderno", leidos.Estilo);
        Assert.True(leidos.BarraOculta);
        Assert.False(leidos.CerrarABandeja);
    }

    [Fact]
    public async Task Un_cambio_parcial_solo_toca_los_campos_que_vienen()
    {
        var servicio = new AjustesServicio(Archivo);
        await servicio.CambiarAsync(new CambioAjustes("oscuro", "moderno"));

        await servicio.CambiarAsync(new CambioAjustes(BarraOculta: true));

        var leidos = new AjustesServicio(Archivo).Actuales;
        Assert.Equal("oscuro", leidos.Tema);
        Assert.Equal("moderno", leidos.Estilo);
        Assert.True(leidos.BarraOculta);
    }

    [Fact]
    public async Task Los_valores_no_validos_que_llegan_de_la_pagina_se_ignoran()
    {
        var servicio = new AjustesServicio(Archivo);

        await servicio.CambiarAsync(new CambioAjustes("fucsia", "retro"));

        Assert.Equal("sistema", servicio.Actuales.Tema);
        Assert.Equal("clasico", servicio.Actuales.Estilo);
    }

    [Fact]
    public void Un_archivo_roto_no_impide_arrancar()
    {
        Directory.CreateDirectory(_carpeta);
        File.WriteAllText(Archivo, "{ esto no es json");

        var ajustes = new AjustesServicio(Archivo).Actuales;

        Assert.Equal("sistema", ajustes.Tema);
    }

    [Fact]
    public void Un_valor_raro_escrito_a_mano_vuelve_al_de_por_defecto()
    {
        Directory.CreateDirectory(_carpeta);
        File.WriteAllText(Archivo, "{ \"tema\": \"fucsia\", \"estilo\": \"retro\", \"barraOculta\": true }");

        var ajustes = new AjustesServicio(Archivo).Actuales;

        Assert.Equal("sistema", ajustes.Tema);
        Assert.Equal("clasico", ajustes.Estilo);
        Assert.True(ajustes.BarraOculta); // lo demás se respeta
    }

    [Fact]
    public async Task La_posicion_de_la_ventana_se_recuerda()
    {
        var servicio = new AjustesServicio(Archivo);

        await servicio.GuardarVentanaAsync(new PosicionVentana
        {
            Izquierda = 120, Arriba = 80, Ancho = 1000, Alto = 640, Maximizada = true,
        });

        var ventana = new AjustesServicio(Archivo).Actuales.Ventana;
        Assert.NotNull(ventana);
        Assert.Equal((120, 80, 1000, 640, true), (ventana.Izquierda, ventana.Arriba, ventana.Ancho, ventana.Alto, ventana.Maximizada));
    }

    [Fact]
    public async Task El_ultimo_tablon_abierto_se_recuerda()
    {
        var servicio = new AjustesServicio(Archivo);

        await servicio.RecordarTablonAsync("cocina");

        Assert.Equal("cocina", new AjustesServicio(Archivo).Actuales.UltimoTablon);
    }

    [Fact]
    public async Task Guardar_no_deja_archivos_temporales_y_crea_la_carpeta_si_falta()
    {
        var servicio = new AjustesServicio(Archivo);
        Assert.False(Directory.Exists(_carpeta));

        await servicio.GuardarAsync();

        Assert.True(File.Exists(Archivo));
        Assert.False(File.Exists(Archivo + ".tmp"));
    }

    [Fact]
    public async Task Varios_guardados_a_la_vez_dejan_un_archivo_valido()
    {
        var servicio = new AjustesServicio(Archivo);

        await Task.WhenAll(Enumerable.Range(0, 20).Select(i =>
            servicio.CambiarAsync(new CambioAjustes(Tema: i % 2 == 0 ? "claro" : "oscuro"))));

        var leidos = new AjustesServicio(Archivo).Actuales; // si el archivo estuviera roto, volvería a "sistema"
        Assert.Contains(leidos.Tema, new[] { "claro", "oscuro" });
    }
}
