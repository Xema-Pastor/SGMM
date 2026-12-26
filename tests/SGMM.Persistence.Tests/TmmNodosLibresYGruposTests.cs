using System.Xml.Linq;
using SGMM.Core.Model;
using SGMM.Core.Styles;
using static SGMM.Persistence.Tests.MapasDePrueba;

namespace SGMM.Persistence.Tests;

/// <summary>Novedades del formato 1.3: nodos libres, título de los grupos y estilos de grupo ampliados.</summary>
public class TmmNodosLibresYGruposTests
{
    private static readonly XNamespace Ns = TmmFormat.XmlNamespace;

    [Fact]
    public void Write_NodosLibres_VanEnFloatingNodesSinRamaYConSuSubarbol()
    {
        var mapa = Completo();

        var xml = XDocument.Parse(LeerEntrada(Guardar(mapa), TmmFormat.MapEntry));

        var libres = xml.Root!.Element(Ns + "floatingNodes")!.Elements(Ns + "node").ToList();
        Assert.Equal(["Nota libre", "Idea libre"], libres.Select(n => n.Element(Ns + "text")!.Value));
        Assert.All(libres, n => Assert.Null(n.Element(Ns + "branch")));
        Assert.Equal("Hijo de un nodo libre", libres[0].Element(Ns + "node")!.Element(Ns + "text")!.Value);
        Assert.NotNull(libres[0].Element(Ns + "node")!.Element(Ns + "branch"));
    }

    [Fact]
    public void Write_SinNodosLibresNiTitulo_NoEscribeElElementoNiElAtributo()
    {
        var mapa = Minimo();

        var xml = XDocument.Parse(LeerEntrada(Guardar(mapa), TmmFormat.MapEntry));

        Assert.Null(xml.Root!.Element(Ns + "floatingNodes"));
        Assert.All(xml.Descendants(Ns + "group"), g => Assert.Null(g.Attribute("title")));
    }

    [Fact]
    public void WriteRead_NodosLibresYGrupos_IdaYVueltaExacta()
    {
        var original = Completo();

        var leido = Abrir(Guardar(original)).Document.Map;

        Assert.Equal(2, leido.FloatingNodes.Count);
        Assert.True(leido.FloatingNodes[0].IsFloating);
        Assert.Equal("Fase 1 & <revisión>", leido.Groups[0].Title);
        Assert.Equal(original.Palette.FindGroupType("grupo.zona"), leido.Palette.FindGroupType("grupo.zona"));
        Assert.Equal(Describir(original), Describir(leido));
    }

    [Fact]
    public void Read_NodoLibreConRama_DescartaLaRamaConUnAviso()
    {
        var paquete = Transformar(Guardar(Completo()), TmmFormat.MapEntry, xml =>
        {
            var documento = XDocument.Parse(xml);
            var libre = documento.Root!.Element(Ns + "floatingNodes")!.Elements(Ns + "node").Last();
            libre.Add(new XElement(Ns + "branch", new XAttribute("id", Guid.NewGuid()), new XAttribute("type", BuiltInStyleIds.HierarchicalConnector)));
            return documento.ToString();
        });

        var resultado = Abrir(paquete);

        Assert.Contains("libre", Assert.Single(resultado.Warnings).Message, StringComparison.Ordinal);
        Assert.Null(resultado.Document.Map.FindHierarchicalConnector(resultado.Document.Map.FloatingNodes[^1].Id));
    }

    [Fact]
    public void Read_EstiloDeGrupoSinAtributosNuevos_UsaLosValoresPorDefecto()
    {
        var paquete = Transformar(Guardar(Completo()), TmmFormat.StylesEntry, xml =>
        {
            var documento = XDocument.Parse(xml);
            foreach (var tipo in documento.Descendants(Ns + "groupType"))
            {
                foreach (var nombre in new[] { "cornerRadius", "titleFontFamily", "titleFontSize", "titleBold", "titleColor" })
                {
                    tipo.Attribute(nombre)?.Remove();
                }
            }

            return documento.ToString();
        });

        var resultado = Abrir(paquete);
        var zona = resultado.Document.Map.Palette.FindGroupType("grupo.zona")!;

        Assert.Empty(resultado.Warnings);
        var predeterminado = new GroupType { Id = "x", Name = "x" };
        Assert.Equal(ShapeIds.Hull, zona.Shape);
        Assert.Equal(predeterminado.CornerRadius, zona.CornerRadius);
        Assert.Equal(predeterminado.TitleColor, zona.TitleColor);
        Assert.Equal(predeterminado.TitleIsBold, zona.TitleIsBold);
    }

    [Fact]
    public void Read_NodoLibreDuplicadoEnDosGrupos_SeQuedaEnElPrimero()
    {
        var mapa = Completo();
        var libre = mapa.FloatingNodes[1];
        var paquete = Transformar(Guardar(mapa), TmmFormat.MapEntry, xml =>
        {
            var documento = XDocument.Parse(xml);
            foreach (var grupo in documento.Descendants(Ns + "group").Take(2))
            {
                grupo.Add(new XElement(Ns + "member", new XAttribute("node", libre.Id)));
            }

            return documento.ToString();
        });

        var resultado = Abrir(paquete);
        var leido = resultado.Document.Map;

        Assert.Contains("varios grupos", Assert.Single(resultado.Warnings).Message, StringComparison.Ordinal);
        Assert.Same(leido.Groups[0], leido.GetGroupOf(libre.Id));
    }
}
