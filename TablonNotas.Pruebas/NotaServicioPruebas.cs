using TablonNotas.Datos;
using TablonNotas.Servicios;

namespace TablonNotas.Pruebas;

public class NotaServicioPruebas : IDisposable
{
    private readonly BaseDePrueba _base = new();
    private readonly NotaServicio _notas;
    private readonly TablonServicio _tablones;

    public NotaServicioPruebas()
    {
        _notas = new NotaServicio(_base.Contextos);
        _tablones = new TablonServicio(_base.Contextos);
    }

    public void Dispose() => _base.Dispose();

    // ---------- Guardar ----------

    [Fact]
    public async Task Guardar_crea_una_nota_nueva_con_todos_sus_datos()
    {
        await _notas.GuardarAsync(Ejemplos.Datos("n1", titulo: "Compra", html: "<p>Leche</p>", color: "azul",
            col: 2, fila: 4, ancho: 5, alto: 6));

        var nota = _base.LeerNota("n1");
        Assert.NotNull(nota);
        Assert.Equal(BaseDePrueba.TablonInicial, nota.TablonId);
        Assert.Equal("Compra", nota.Titulo);
        Assert.Equal("<p>Leche</p>", nota.Html);
        Assert.Equal("azul", nota.Color);
        Assert.Equal((2, 4, 5, 6), (nota.Col, nota.Fila, nota.Ancho, nota.Alto));
        Assert.Equal(EstadoNota.Activa, nota.Estado);
    }

    [Fact]
    public async Task Guardar_una_nota_que_ya_existe_la_actualiza_sin_duplicarla()
    {
        await _notas.GuardarAsync(Ejemplos.Datos("n1", titulo: "Antes"));
        await _notas.GuardarAsync(Ejemplos.Datos("n1", titulo: "Después", col: 7));

        Assert.Equal(1, _base.ContarNotas());
        var nota = _base.LeerNota("n1");
        Assert.Equal("Después", nota!.Titulo);
        Assert.Equal(7, nota.Col);
    }

    [Fact]
    public async Task Guardar_actualiza_la_fecha_de_modificacion()
    {
        var antes = DateTime.UtcNow.AddSeconds(-1);

        await _notas.GuardarAsync(Ejemplos.Datos("n1"));

        Assert.True(_base.LeerNota("n1")!.Modificada >= antes);
    }

    [Fact]
    public async Task Guardar_en_un_tablon_que_no_existe_falla_y_no_guarda_nada()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _notas.GuardarAsync(Ejemplos.Datos("n1", tablon: "no-existe")));

        Assert.Equal(0, _base.ContarNotas());
    }

    [Fact]
    public async Task Guardar_recorta_el_titulo_a_200_caracteres()
    {
        await _notas.GuardarAsync(Ejemplos.Datos("n1", titulo: new string('a', 500)));

        Assert.Equal(200, _base.LeerNota("n1")!.Titulo.Length);
    }

    [Theory]
    [InlineData("", BaseDePrueba.TablonInicial, 1, 1, 1, 1, "amarilla")]                  // sin identificador
    [InlineData("   ", BaseDePrueba.TablonInicial, 1, 1, 1, 1, "amarilla")]
    [InlineData("n1", "", 1, 1, 1, 1, "amarilla")]                                         // sin tablón
    [InlineData("n1", BaseDePrueba.TablonInicial, 0, 1, 1, 1, "amarilla")]                 // columna 0
    [InlineData("n1", BaseDePrueba.TablonInicial, 1, 0, 1, 1, "amarilla")]                 // fila 0
    [InlineData("n1", BaseDePrueba.TablonInicial, 1, 1, 0, 1, "amarilla")]                 // sin ancho
    [InlineData("n1", BaseDePrueba.TablonInicial, 1, 1, 1, 0, "amarilla")]                 // sin alto
    [InlineData("n1", BaseDePrueba.TablonInicial, -3, 1, 1, 1, "amarilla")]                // posición negativa
    [InlineData("n1", BaseDePrueba.TablonInicial, 1, 1, 1, 1, "")]                         // sin color
    public async Task Guardar_rechaza_datos_que_no_tienen_sentido(
        string id, string tablon, int col, int fila, int ancho, int alto, string color)
    {
        var datos = Ejemplos.Datos(id, tablon, col: col, fila: fila, ancho: ancho, alto: alto, color: color);

        await Assert.ThrowsAsync<ArgumentException>(() => _notas.GuardarAsync(datos));
        Assert.Equal(0, _base.ContarNotas());
    }

    [Fact]
    public async Task Guardar_rechaza_un_identificador_demasiado_largo()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => _notas.GuardarAsync(Ejemplos.Datos(new string('x', 65))));
    }

    [Fact]
    public async Task Guardar_varias_notas_a_la_vez_no_pierde_ninguna()
    {
        var tareas = Enumerable.Range(1, 30).Select(i => _notas.GuardarAsync(Ejemplos.Datos("n" + i)));

        await Task.WhenAll(tareas);

        Assert.Equal(30, _base.ContarNotas());
    }

    // ---------- Recordatorios ----------

    [Fact]
    public async Task Un_recordatorio_futuro_no_esta_pendiente()
    {
        string futuro = DateTime.UtcNow.AddDays(1).ToString("o");
        await _notas.GuardarAsync(Ejemplos.Datos("n1", recordatorio: futuro));

        Assert.Empty(await _notas.PendientesDeAvisarAsync());
    }

    [Fact]
    public async Task Un_recordatorio_pasado_esta_pendiente_hasta_que_se_marca_como_avisado()
    {
        await _notas.GuardarAsync(Ejemplos.Datos("n1", recordatorio: "2020-01-01T10:00:00Z"));

        var pendiente = Assert.Single(await _notas.PendientesDeAvisarAsync());
        Assert.Equal("n1", pendiente.Id);

        await _notas.MarcarAvisadaAsync("n1");

        Assert.Empty(await _notas.PendientesDeAvisarAsync());
    }

    [Fact]
    public async Task Guardar_con_la_misma_fecha_no_vuelve_a_avisar_pero_con_otra_fecha_si()
    {
        await _notas.GuardarAsync(Ejemplos.Datos("n1", recordatorio: "2020-01-01T10:00:00Z"));
        await _notas.MarcarAvisadaAsync("n1");

        await _notas.GuardarAsync(Ejemplos.Datos("n1", titulo: "Editada", recordatorio: "2020-01-01T10:00:00Z"));
        Assert.Empty(await _notas.PendientesDeAvisarAsync());

        await _notas.GuardarAsync(Ejemplos.Datos("n1", recordatorio: "2020-02-01T10:00:00Z"));
        Assert.Single(await _notas.PendientesDeAvisarAsync());
    }

    [Fact]
    public async Task El_recordatorio_se_guarda_en_UTC_y_recortado_al_segundo()
    {
        await _notas.GuardarAsync(Ejemplos.Datos("n1", recordatorio: "2020-01-01T12:00:00.9Z"));

        var nota = _base.LeerNota("n1")!;
        Assert.Equal(new DateTime(2020, 1, 1, 12, 0, 0, DateTimeKind.Utc), nota.Recordatorio);
    }

    [Theory]
    [InlineData("esto no es una fecha")]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Un_recordatorio_que_no_es_una_fecha_se_deja_vacio(string texto)
    {
        await _notas.GuardarAsync(Ejemplos.Datos("n1", recordatorio: texto));

        Assert.Null(_base.LeerNota("n1")!.Recordatorio);
    }

    [Fact]
    public async Task Quitar_el_recordatorio_lo_deja_vacio()
    {
        await _notas.GuardarAsync(Ejemplos.Datos("n1", recordatorio: "2020-01-01T10:00:00Z"));

        await _notas.GuardarAsync(Ejemplos.Datos("n1", recordatorio: null));

        Assert.Null(_base.LeerNota("n1")!.Recordatorio);
    }

    [Fact]
    public async Task Las_notas_archivadas_o_en_la_papelera_no_avisan()
    {
        await _notas.GuardarAsync(Ejemplos.Datos("a", recordatorio: "2020-01-01T10:00:00Z"));
        await _notas.GuardarAsync(Ejemplos.Datos("b", recordatorio: "2020-01-01T10:00:00Z"));
        await _notas.CambiarEstadoAsync("a", EstadoNota.Archivada);
        await _notas.CambiarEstadoAsync("b", EstadoNota.EnPapelera);

        Assert.Empty(await _notas.PendientesDeAvisarAsync());
    }

    [Fact]
    public async Task Marcar_como_avisada_una_nota_que_no_existe_no_falla()
    {
        await _notas.MarcarAvisadaAsync("no-existe");
    }

    // ---------- Archivo y papelera ----------

    [Fact]
    public async Task CambiarEstado_cambia_el_estado_y_la_fecha_del_cambio()
    {
        await _notas.GuardarAsync(Ejemplos.Datos("n1"));
        var antes = DateTime.UtcNow.AddSeconds(-1);

        var nota = await _notas.CambiarEstadoAsync("n1", EstadoNota.EnPapelera);

        Assert.Equal(EstadoNota.EnPapelera, nota.Estado);
        Assert.Equal(EstadoNota.EnPapelera, _base.LeerNota("n1")!.Estado);
        Assert.True(_base.LeerNota("n1")!.CambioEstado >= antes);
    }

    [Fact]
    public async Task Una_nota_de_la_papelera_se_puede_restaurar()
    {
        await _notas.GuardarAsync(Ejemplos.Datos("n1"));
        await _notas.CambiarEstadoAsync("n1", EstadoNota.EnPapelera);

        await _notas.CambiarEstadoAsync("n1", EstadoNota.Activa);

        Assert.Equal(EstadoNota.Activa, _base.LeerNota("n1")!.Estado);
    }

    [Fact]
    public async Task CambiarEstado_de_una_nota_que_no_existe_falla()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _notas.CambiarEstadoAsync("no-existe", EstadoNota.Archivada));
    }

    [Fact]
    public async Task Eliminar_solo_borra_notas_que_estan_en_la_papelera()
    {
        await _notas.GuardarAsync(Ejemplos.Datos("n1"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => _notas.EliminarAsync("n1"));
        Assert.NotNull(_base.LeerNota("n1"));

        await _notas.CambiarEstadoAsync("n1", EstadoNota.EnPapelera);
        await _notas.EliminarAsync("n1");
        Assert.Null(_base.LeerNota("n1"));
    }

    [Fact]
    public async Task Eliminar_una_nota_que_no_existe_no_falla()
    {
        await _notas.EliminarAsync("no-existe");
    }

    [Fact]
    public async Task VaciarPapelera_borra_la_papelera_y_deja_lo_demas()
    {
        await _notas.GuardarAsync(Ejemplos.Datos("activa"));
        await _notas.GuardarAsync(Ejemplos.Datos("archivada"));
        await _notas.GuardarAsync(Ejemplos.Datos("borrada"));
        await _notas.CambiarEstadoAsync("archivada", EstadoNota.Archivada);
        await _notas.CambiarEstadoAsync("borrada", EstadoNota.EnPapelera);

        await _notas.VaciarPapeleraAsync();

        Assert.NotNull(_base.LeerNota("activa"));
        Assert.NotNull(_base.LeerNota("archivada"));
        Assert.Null(_base.LeerNota("borrada"));
    }

    [Fact]
    public async Task PurgarPapelera_borra_solo_lo_que_lleva_mas_de_los_dias_indicados()
    {
        await _notas.GuardarAsync(Ejemplos.Datos("vieja"));
        await _notas.GuardarAsync(Ejemplos.Datos("reciente"));
        await _notas.GuardarAsync(Ejemplos.Datos("archivada-vieja"));
        await _notas.CambiarEstadoAsync("vieja", EstadoNota.EnPapelera);
        await _notas.CambiarEstadoAsync("reciente", EstadoNota.EnPapelera);
        await _notas.CambiarEstadoAsync("archivada-vieja", EstadoNota.Archivada);
        PonerCambioEstado("vieja", DateTime.UtcNow.AddDays(-40));
        PonerCambioEstado("archivada-vieja", DateTime.UtcNow.AddDays(-40));

        await _notas.PurgarPapeleraAsync(30);

        Assert.Null(_base.LeerNota("vieja"));
        Assert.NotNull(_base.LeerNota("reciente"));
        Assert.NotNull(_base.LeerNota("archivada-vieja")); // el archivo nunca caduca
    }

    private void PonerCambioEstado(string id, DateTime fecha)
    {
        using var db = _base.Contextos.CreateDbContext();
        db.Notas.Single(n => n.Id == id).CambioEstado = fecha;
        db.SaveChanges();
    }

    [Fact]
    public async Task Listar_devuelve_solo_el_estado_pedido_con_lo_mas_reciente_primero()
    {
        await _notas.GuardarAsync(Ejemplos.Datos("a"));
        await _notas.GuardarAsync(Ejemplos.Datos("b"));
        await _notas.GuardarAsync(Ejemplos.Datos("c"));
        await _notas.CambiarEstadoAsync("a", EstadoNota.Archivada);
        await _notas.CambiarEstadoAsync("b", EstadoNota.Archivada);
        PonerCambioEstado("a", DateTime.UtcNow.AddDays(-2));
        PonerCambioEstado("b", DateTime.UtcNow.AddDays(-1));

        var lista = await _notas.ListarAsync(EstadoNota.Archivada);

        Assert.Equal(new[] { "b", "a" }, lista.Select(n => n.Nota.Id).ToArray());
        Assert.All(lista, n => Assert.Equal("Ideas de la app", n.TablonNombre));
    }

    // ---------- Búsqueda ----------

    [Fact]
    public async Task Buscar_no_distingue_mayusculas_ni_tildes()
    {
        await _notas.GuardarAsync(Ejemplos.Datos("n1", titulo: "Viaje", html: "<p>Alquilar un CAMIÓN</p>"));

        var resultados = await _notas.BuscarAsync("camion");

        Assert.Equal("n1", Assert.Single(resultados).Nota.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("a")] // con una sola letra no se busca
    public async Task Buscar_con_menos_de_dos_letras_no_devuelve_nada(string consulta)
    {
        await _notas.GuardarAsync(Ejemplos.Datos("n1", titulo: "a", html: "<p>aaa</p>"));

        Assert.Empty(await _notas.BuscarAsync(consulta));
    }

    [Fact]
    public async Task Buscar_ignora_las_etiquetas_del_formato()
    {
        await _notas.GuardarAsync(Ejemplos.Datos("n1", titulo: "Nota", html: "<strong>negrita</strong>"));

        Assert.Empty(await _notas.BuscarAsync("strong"));
        Assert.Single(await _notas.BuscarAsync("negrita"));
    }

    [Fact]
    public async Task Buscar_solo_mira_las_notas_activas()
    {
        await _notas.GuardarAsync(Ejemplos.Datos("activa", html: "<p>pizza</p>"));
        await _notas.GuardarAsync(Ejemplos.Datos("archivada", html: "<p>pizza</p>"));
        await _notas.GuardarAsync(Ejemplos.Datos("borrada", html: "<p>pizza</p>"));
        await _notas.CambiarEstadoAsync("archivada", EstadoNota.Archivada);
        await _notas.CambiarEstadoAsync("borrada", EstadoNota.EnPapelera);

        var resultados = await _notas.BuscarAsync("pizza");

        Assert.Equal("activa", Assert.Single(resultados).Nota.Id);
    }

    [Fact]
    public async Task Buscar_pone_primero_las_notas_con_la_palabra_en_el_titulo()
    {
        await _notas.GuardarAsync(Ejemplos.Datos("en-texto", titulo: "Otra cosa", html: "<p>receta de tortilla</p>"));
        await _notas.GuardarAsync(Ejemplos.Datos("en-titulo", titulo: "Tortilla", html: "<p>sin más</p>"));

        var ids = (await _notas.BuscarAsync("tortilla")).Select(r => r.Nota.Id).ToArray();

        Assert.Equal(new[] { "en-titulo", "en-texto" }, ids);
    }

    [Fact]
    public async Task Buscar_encuentra_notas_de_todos_los_tablones_e_indica_cual()
    {
        var otro = await _tablones.CrearAsync("Cocina");
        await _notas.GuardarAsync(Ejemplos.Datos("n1", tablon: otro.Id, html: "<p>harina</p>"));

        var resultado = Assert.Single(await _notas.BuscarAsync("harina"));

        Assert.Equal("Cocina", resultado.TablonNombre);
    }

    [Fact]
    public async Task El_extracto_de_un_texto_largo_se_recorta_alrededor_de_lo_buscado()
    {
        string relleno = string.Join(" ", Enumerable.Repeat("palabra", 60));
        await _notas.GuardarAsync(Ejemplos.Datos("n1", html: $"<p>{relleno} AGUJA {relleno}</p>"));

        var extracto = Assert.Single(await _notas.BuscarAsync("aguja")).Extracto;

        Assert.Contains("AGUJA", extracto);
        Assert.StartsWith("…", extracto);
        Assert.EndsWith("…", extracto);
        Assert.True(extracto.Length < 300);
    }

    // ---------- Texto plano ----------

    [Theory]
    [InlineData("<p>Hola</p><p>mundo</p>", "Hola mundo")]
    [InlineData("Una<br>línea", "Una línea")]
    [InlineData("<ul><li>uno</li><li>dos</li></ul>", "uno dos")]
    [InlineData("<b>negrita</b> y <i>cursiva</i>", "negrita y cursiva")]
    [InlineData("Tom &amp; Jerry", "Tom & Jerry")]
    [InlineData("  muchos     espacios \n y saltos ", "muchos espacios y saltos")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void TextoPlano_quita_el_formato_y_deja_el_texto(string? html, string esperado)
    {
        Assert.Equal(esperado, NotaServicio.TextoPlano(html));
    }

    [Fact]
    public async Task Las_notas_se_pasan_a_datos_con_fechas_en_UTC()
    {
        await _notas.GuardarAsync(Ejemplos.Datos("n1", recordatorio: "2020-01-01T10:00:00Z"));

        var datos = _base.LeerNota("n1")!.ADatos();

        Assert.EndsWith("Z", datos.Modificada);
        Assert.StartsWith("2020-01-01T10:00:00", datos.Recordatorio);
        Assert.EndsWith("Z", datos.Recordatorio);
    }

    [Fact]
    public async Task Una_nota_sin_recordatorio_se_pasa_a_datos_con_el_recordatorio_vacio()
    {
        await _notas.GuardarAsync(Ejemplos.Datos("n1"));

        Assert.Null(_base.LeerNota("n1")!.ADatos().Recordatorio);
    }
}
