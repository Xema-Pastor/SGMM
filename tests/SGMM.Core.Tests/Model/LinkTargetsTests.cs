using SGMM.Core.Model;

namespace SGMM.Core.Tests.Model;

/// <summary>Reglas de los destinos de los vínculos.</summary>
public class LinkTargetsTests
{
    // ───────────────────────────── URL en el texto ─────────────────────────────

    [Theory]
    [InlineData("Véase https://www.typsa.com", "https://www.typsa.com")]
    [InlineData("http://intranet/proyectos?id=3&v=2", "http://intranet/proyectos?id=3&v=2")]
    [InlineData("Web: www.typsa.com.", "www.typsa.com")]
    [InlineData("(https://ejemplo.es/a), y más", "https://ejemplo.es/a")]
    [InlineData("https://es.wikipedia.org/wiki/Puente_(desambiguación)", "https://es.wikipedia.org/wiki/Puente_(desambiguación)")]
    [InlineData("«https://ejemplo.es/informe»", "https://ejemplo.es/informe")]
    [InlineData("HTTPS://EJEMPLO.ES/A?", "HTTPS://EJEMPLO.ES/A")]
    public void FindUrls_TextoConUrl_DevuelveLaUrlSinPuntuacionFinal(string texto, string esperada)
    {
        Assert.Equal([esperada], LinkTargets.FindUrls(texto));
    }

    [Fact]
    public void FindUrls_VariasUrl_LasDevuelveEnOrden()
    {
        Assert.Equal(
            ["https://a.es", "www.b.com/x"],
            LinkTargets.FindUrls("Primero https://a.es y luego\nwww.b.com/x"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Sin direcciones")]
    [InlineData("https:// suelto")]
    [InlineData("www.")]
    [InlineData("correo@typsa.es")]
    public void FindUrls_SinUrl_DevuelveListaVacia(string texto)
    {
        Assert.Empty(LinkTargets.FindUrls(texto));
    }

    [Theory]
    [InlineData("www.typsa.com", "https://www.typsa.com")]
    [InlineData("  typsa.com  ", "https://typsa.com")]
    [InlineData("http://intranet", "http://intranet")]
    [InlineData("mailto:alguien@typsa.es", "mailto:alguien@typsa.es")]
    public void NormalizeUrl_ConOSinEsquema_ComplementaSoloSiFalta(string url, string esperada)
    {
        Assert.Equal(esperada, LinkTargets.NormalizeUrl(url));
    }

    [Theory]
    [InlineData("https://www.typsa.com", true)]
    [InlineData("http://intranet/a", true)]
    [InlineData("mailto:alguien@typsa.es", true)]
    [InlineData("ftp://servidor/archivo", true)]
    [InlineData("file:///C:/Windows/System32/calc.exe", false)]
    [InlineData("ms-settings:privacy", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("no es una url", false)]
    public void IsSafeUrl_SegunElEsquema_LoIndica(string url, bool esperado)
    {
        Assert.Equal(esperado, LinkTargets.IsSafeUrl(url));
    }

    // ───────────────────────────── Vínculo efectivo ─────────────────────────────

    [Fact]
    public void EffectiveLink_NodoConEnlace_DevuelveElPrimero()
    {
        var arbol = new ArbolDePrueba();
        var carpeta = LinkRef.ToExternal(LinkKind.File, @"C:\Proyectos\");
        arbol.Mapa.AddLink(arbol.A.Id, carpeta);
        arbol.Mapa.AddLink(arbol.A.Id, LinkRef.ToNode(arbol.B.Id));
        arbol.A.Text = "Ver https://otra.es";

        Assert.Equal(carpeta, LinkTargets.EffectiveLink(arbol.A));
    }

    [Fact]
    public void EffectiveLink_SinEnlaceConUrlEnElTexto_DevuelveLaUrlCompletada()
    {
        var arbol = new ArbolDePrueba();
        arbol.A.Text = "Web de la empresa: www.typsa.com";

        Assert.Equal(LinkRef.ToExternal(LinkKind.Url, "https://www.typsa.com"), LinkTargets.EffectiveLink(arbol.A));
    }

    [Fact]
    public void EffectiveLink_SinEnlaceNiUrl_DevuelveNull()
    {
        Assert.Null(LinkTargets.EffectiveLink(new ArbolDePrueba().A));
    }

    // ───────────────────────────── Ejecutables y carpetas ─────────────────────────────

    [Theory]
    [InlineData(@"C:\Programas\instalar.exe", true)]
    [InlineData(@"\\servidor\scripts\copia.BAT", true)]
    [InlineData(@"..\script.ps1", true)]
    [InlineData(@"C:\a\macro.vbs", true)]
    [InlineData(@"C:\a\acceso.lnk", true)]
    [InlineData(@"C:\a\programa.exe.", true)]
    [InlineData(@"C:\a\informe.pdf", false)]
    [InlineData(@"C:\a\presupuesto.xlsx", false)]
    [InlineData(@"C:\a\carpeta.exe\", false)]
    [InlineData(@"C:\a\sin_extension", false)]
    public void IsExecutable_SegunLaExtension_LoIndica(string ruta, bool esperado)
    {
        Assert.Equal(esperado, LinkTargets.IsExecutable(ruta));
    }

    [Theory]
    [InlineData(@"C:\Proyectos\", true)]
    [InlineData("C:/Proyectos/", true)]
    [InlineData(@"C:\Proyectos", false)]
    public void IsFolder_SegunElSeparadorFinal_LoIndica(string ruta, bool esperado)
    {
        Assert.Equal(esperado, LinkTargets.IsFolder(ruta));
    }

    [Fact]
    public void AsFolder_ConOSinSeparador_TerminaEnUnSoloSeparador()
    {
        Assert.Equal(@"C:\Proyectos\", LinkTargets.AsFolder(@"C:\Proyectos"));
        Assert.Equal(@"C:\Proyectos\", LinkTargets.AsFolder(@"C:\Proyectos\"));
    }

    // ───────────────────────────── Rutas relativas ─────────────────────────────

    [Theory]
    [InlineData(@"C:\Proyectos\informe.pdf", @"C:\Proyectos\informe.pdf")]
    [InlineData(@"\\servidor\obras\plano.dwg", @"\\servidor\obras\plano.dwg")]
    [InlineData(@"Anexos\tabla.xlsx", @"C:\Mapas\Obra\Anexos\tabla.xlsx")]
    [InlineData(@"..\Informes\", @"C:\Mapas\Informes\")]
    [InlineData(@" .\leeme.txt ", @"C:\Mapas\Obra\leeme.txt")]
    public void ResolvePath_AbsolutaORelativa_DevuelveLaRutaAbsoluta(string destino, string esperada)
    {
        Assert.Equal(esperada, LinkTargets.ResolvePath(destino, @"C:\Mapas\Obra\mapa.tmm"));
    }

    [Theory]
    [InlineData(@"Anexos\tabla.xlsx", null)]
    [InlineData(@"\raiz\a.txt", @"C:\Mapas\mapa.tmm")]
    [InlineData("", @"C:\Mapas\mapa.tmm")]
    public void ResolvePath_SinPoderResolver_DevuelveNull(string destino, string? mapa)
    {
        Assert.Null(LinkTargets.ResolvePath(destino, mapa));
    }

    [Theory]
    [InlineData(@"C:\Mapas\Obra\Anexos\tabla.xlsx", @"Anexos\tabla.xlsx")]
    [InlineData(@"C:\Mapas\Informes\final.docx", @"..\Informes\final.docx")]
    [InlineData(@"C:\Mapas\Informes\", @"..\Informes\")]
    [InlineData(@"C:\Mapas\Obra\", @".\")]
    public void MakeRelative_MismaUnidad_DevuelveLaRutaRelativa(string ruta, string esperada)
    {
        Assert.Equal(esperada, LinkTargets.MakeRelative(ruta, @"C:\Mapas\Obra\mapa.tmm"));
    }

    [Theory]
    [InlineData(@"D:\Otros\a.pdf")]
    [InlineData(@"\\servidor\obras\a.pdf")]
    [InlineData(@"relativa\a.pdf")]
    public void MakeRelative_OtraUnidadOServidor_DevuelveNull(string ruta)
    {
        Assert.Null(LinkTargets.MakeRelative(ruta, @"C:\Mapas\Obra\mapa.tmm"));
    }

    [Fact]
    public void MakeRelative_YResolvePath_SonInversas()
    {
        const string Mapa = @"C:\Mapas\Obra\mapa.tmm";
        const string Ruta = @"C:\Datos\Fotos\obra 1.jpg";

        Assert.Equal(Ruta, LinkTargets.ResolvePath(LinkTargets.MakeRelative(Ruta, Mapa)!, Mapa));
    }
}
