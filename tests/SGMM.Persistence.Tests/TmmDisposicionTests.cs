using System.Xml.Linq;
using SGMM.Core.Model;
using static SGMM.Persistence.Tests.MapasDePrueba;

namespace SGMM.Persistence.Tests;

/// <summary>Novedades del formato 1.4: disposición del mapa y disposición propia de las ramas.</summary>
public class TmmDisposicionTests
{
    private static readonly XNamespace Ns = TmmFormat.XmlNamespace;

    [Fact]
    public void Write_Disposicion_VaDespuesDeLosMetadatosYEnElAtributoDeLosNodos()
    {
        var xml = XDocument.Parse(LeerEntrada(Guardar(Completo()), TmmFormat.MapEntry));

        var layout = xml.Root!.Element(Ns + "layout")!;
        Assert.Equal("metadata", ((XElement)layout.PreviousNode!).Name.LocalName);
        Assert.Equal("orgChart", (string?)layout.Attribute("kind"));
        Assert.Equal("12.25", (string?)layout.Attribute("horizontalSpacing"));
        Assert.Equal("0", (string?)layout.Attribute("verticalSpacing"));
        var conDisposicion = xml.Descendants(Ns + "node").Where(n => n.Attribute("layout") is not null).ToList();
        Assert.Equal(["Padre", "Nota libre"], conDisposicion.Select(n => n.Element(Ns + "text")!.Value));
        Assert.Equal(["fishbone", "radial"], conDisposicion.Select(n => (string)n.Attribute("layout")!));
    }

    [Fact]
    public void Write_MapaNuevo_EscribeLaDisposicionLibrePredeterminada()
    {
        var xml = XDocument.Parse(LeerEntrada(Guardar(Minimo()), TmmFormat.MapEntry));

        var layout = xml.Root!.Element(Ns + "layout")!;
        Assert.Equal("free", (string?)layout.Attribute("kind"));
        Assert.Equal("50", (string?)layout.Attribute("horizontalSpacing"));
        Assert.Equal("25", (string?)layout.Attribute("verticalSpacing"));
        Assert.DoesNotContain(xml.Descendants(Ns + "node"), n => n.Attribute("layout") is not null);
    }

    [Theory]
    [InlineData(LayoutKind.Free)]
    [InlineData(LayoutKind.MindMap)]
    [InlineData(LayoutKind.VerticalTree)]
    [InlineData(LayoutKind.HorizontalTree)]
    [InlineData(LayoutKind.OrgChart)]
    [InlineData(LayoutKind.Fishbone)]
    [InlineData(LayoutKind.Radial)]
    public void WriteRead_CadaDisposicion_IdaYVueltaExacta(LayoutKind disposicion)
    {
        var original = MindMap.Restore(Completo().ToSnapshot() with
        {
            Layout = new LayoutSettings { Kind = disposicion, HorizontalSpacing = 500, VerticalSpacing = 0.5 },
        });

        var resultado = Abrir(Guardar(original));

        Assert.Empty(resultado.Warnings);
        Assert.Equal(original.Layout, resultado.Document.Map.Layout);
        Assert.Equal(Describir(original), Describir(resultado.Document.Map));
    }

    [Fact]
    public void Read_DisposicionDesconocida_UsaLaLibreYAvisa()
    {
        var paquete = Transformar(Guardar(Minimo()), TmmFormat.MapEntry, xml => xml.Replace("kind=\"free\"", "kind=\"espiral\"", StringComparison.Ordinal));

        var resultado = Abrir(paquete);

        Assert.Equal(LayoutKind.Free, resultado.Document.Map.Layout.Kind);
        Assert.Contains("espiral", Assert.Single(resultado.Warnings).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Read_SeparacionFueraDeRango_SeCorrigeYAvisa()
    {
        var paquete = Transformar(Guardar(Minimo()), TmmFormat.MapEntry, xml => xml.Replace("horizontalSpacing=\"50\"", "horizontalSpacing=\"-3\"", StringComparison.Ordinal));

        var resultado = Abrir(paquete);

        Assert.Equal(0, resultado.Document.Map.Layout.HorizontalSpacing);
        Assert.Single(resultado.Warnings);
    }

    [Fact]
    public void Read_DisposicionDeRamaDesconocida_SigueLaDeSuPadreYAvisa()
    {
        var paquete = Transformar(Guardar(Completo()), TmmFormat.MapEntry, xml => xml.Replace("layout=\"fishbone\"", "layout=\"zigzag\"", StringComparison.Ordinal));

        var resultado = Abrir(paquete);

        Assert.Null(resultado.Document.Map.Nodes.Single(n => n.Text == "Padre").BranchLayout);
        Assert.Contains("zigzag", Assert.Single(resultado.Warnings).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Read_SinElementoLayout_DisposicionLibreSinAvisos()
    {
        var paquete = Transformar(Guardar(Minimo()), TmmFormat.MapEntry, xml =>
        {
            var documento = XDocument.Parse(xml);
            documento.Root!.Element(Ns + "layout")!.Remove();
            return documento.ToString();
        });

        var resultado = Abrir(paquete);

        Assert.Empty(resultado.Warnings);
        Assert.Equal(new LayoutSettings(), resultado.Document.Map.Layout);
    }
}
