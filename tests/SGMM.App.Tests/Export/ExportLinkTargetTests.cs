using System.IO;
using System.Windows;
using SGMM.App.Export;
using SGMM.Core.Model;

namespace SGMM.App.Tests.Export;

public sealed class ExportLinkTargetTests
{
    private static readonly string Mapa = Path.Combine(Path.GetTempPath(), "Proyecto", "mapa.tmm");

    private static ExportLinkTarget? Resolver(LinkRef vinculo, string? mapa = null, Func<Guid, Rect?>? nodos = null) =>
        ExportLinkTarget.Resolve(vinculo, mapa, nodos ?? (_ => null));

    [Theory]
    [InlineData("https://www.typsa.com", "https://www.typsa.com")]
    [InlineData("www.typsa.com", "https://www.typsa.com")]
    [InlineData("mailto:alguien@example.com", "mailto:alguien@example.com")]
    public void Resolve_UrlSegura_DevuelveLaDireccion(string destino, string esperado)
    {
        var resultado = Resolver(LinkRef.ToExternal(LinkKind.Url, destino));

        Assert.Equal(esperado, resultado?.Uri);
        Assert.Null(resultado?.Point);
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("ms-settings:privacy")]
    public void Resolve_EsquemaNoSeguro_NoSeExporta(string destino) =>
        Assert.Null(Resolver(LinkRef.ToExternal(LinkKind.Url, destino)));

    [Fact]
    public void Resolve_ArchivoRelativo_SeResuelveDesdeLaCarpetaDelMapa()
    {
        var resultado = Resolver(LinkRef.ToExternal(LinkKind.File, @"Informes\informe.pdf"), Mapa);

        var esperado = new Uri(Path.Combine(Path.GetTempPath(), "Proyecto", "Informes", "informe.pdf")).AbsoluteUri;
        Assert.Equal(esperado, resultado?.Uri);
        Assert.StartsWith("file:///", resultado?.Uri, StringComparison.Ordinal);
    }

    [Fact]
    public void Resolve_CarpetaRelativa_ConservaElSeparadorFinal()
    {
        var resultado = Resolver(LinkRef.ToExternal(LinkKind.File, @"Planos\"), Mapa);

        Assert.EndsWith("/Planos/", resultado?.Uri, StringComparison.Ordinal);
    }

    [Fact]
    public void Resolve_ArchivoRelativoDeUnMapaSinGuardar_NoSeExporta() =>
        Assert.Null(Resolver(LinkRef.ToExternal(LinkKind.File, @"Informes\informe.pdf")));

    [Fact]
    public void Resolve_Ejecutable_NoSeExporta() =>
        Assert.Null(Resolver(LinkRef.ToExternal(LinkKind.File, @"C:\Herramientas\programa.exe")));

    [Fact]
    public void Resolve_NodoExportado_DevuelveSuEsquina()
    {
        var destino = Guid.NewGuid();

        var resultado = Resolver(LinkRef.ToNode(destino), nodos: id => id == destino ? new Rect(10, 20, 100, 40) : null);

        Assert.Equal(new Point(10, 20), resultado?.Point);
        Assert.Null(resultado?.Uri);
    }

    [Fact]
    public void Resolve_NodoQueNoSeExporta_NoSeExporta() =>
        Assert.Null(Resolver(LinkRef.ToNode(Guid.NewGuid())));
}
