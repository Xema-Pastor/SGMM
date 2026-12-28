using System.Text;
using SGMM.Core.Model;
using SGMM.Core.Templates;
using static SGMM.Persistence.Tests.MapasDePrueba;

namespace SGMM.Persistence.Tests;

/// <summary>Novedad del formato 1.6: plantillas de nodo en <c>map.xml</c>.</summary>
public class TmmPlantillasTests
{
    private static byte[] ConPlantillas(string xml) =>
        Transformar(Guardar(Minimo()), TmmFormat.MapEntry, mapa => mapa.Replace("</map>", $"<nodeTemplates>{xml}</nodeTemplates></map>", StringComparison.Ordinal));

    [Fact]
    public void WriteRead_PlantillaCompleta_SeConservaExactamente()
    {
        var original = Completo();

        var resultado = Abrir(Guardar(original));

        Assert.Empty(resultado.Warnings);
        Assert.Equal(["riesgo.v2", "minima"], resultado.Document.Map.NodeTemplates.Select(t => t.Id));
        Assert.Equal(Describir(original), Describir(resultado.Document.Map));
    }

    [Fact]
    public void Write_PlantillaCompleta_CumpleElEsquema()
    {
        var xml = LeerEntrada(Guardar(Completo()), TmmFormat.MapEntry);

        Assert.Contains("<nodeTemplates>", xml, StringComparison.Ordinal);
        Assert.Contains("<templateNode kind=\"standard\" type=\"nodo.aviso\"", xml, StringComparison.Ordinal);
        Assert.Empty(TmmEsquemaTests.Validar(xml));
    }

    [Fact]
    public void Write_MapaSinPlantillas_NoEscribeElElemento()
    {
        Assert.DoesNotContain("nodeTemplates", LeerEntrada(Guardar(Minimo()), TmmFormat.MapEntry), StringComparison.Ordinal);
    }

    [Fact]
    public void Esquema_PlantillaConIdNoValidoOAtributoRepetido_NoLoCumple()
    {
        var idMalo = LeerEntrada(Guardar(Completo()), TmmFormat.MapEntry).Replace("id=\"riesgo.v2\"", "id=\"riesgo v2\"", StringComparison.Ordinal);
        var repetido = LeerEntrada(Guardar(Completo()), TmmFormat.MapEntry).Replace("key=\"responsable\"", "key=\"titulo\"", StringComparison.Ordinal);

        Assert.NotEmpty(TmmEsquemaTests.Validar(idMalo));
        Assert.NotEmpty(TmmEsquemaTests.Validar(repetido));
    }

    [Fact]
    public void Read_PlantillaSinNodos_SeDescartaConUnAviso()
    {
        var resultado = Abrir(ConPlantillas("<nodeTemplate id=\"vacia\" name=\"Vacía\" />"));

        Assert.Empty(resultado.Document.Map.NodeTemplates);
        Assert.Contains(resultado.Warnings, a => a.Message.Contains("no tiene nodos", StringComparison.Ordinal));
    }

    [Fact]
    public void Read_PlantillaConIdNoValido_SeDescartaConUnAviso()
    {
        var resultado = Abrir(ConPlantillas("<nodeTemplate id=\"con espacio\" name=\"X\"><templateNode kind=\"standard\" dx=\"0\" dy=\"0\"><text>x</text></templateNode></nodeTemplate>"));

        Assert.Empty(resultado.Document.Map.NodeTemplates);
        Assert.Single(resultado.Warnings);
    }

    [Fact]
    public void Read_PlantillaRepetida_SeConservaLaPrimeraConUnAviso()
    {
        const string plantilla = "<nodeTemplate id=\"a\" name=\"{0}\"><templateNode kind=\"standard\" dx=\"0\" dy=\"0\"><text>x</text></templateNode></nodeTemplate>";
        var resultado = Abrir(ConPlantillas(string.Format(null, plantilla, "Primera") + string.Format(null, plantilla, "Segunda")));

        Assert.Equal("Primera", Assert.Single(resultado.Document.Map.NodeTemplates).Name);
        Assert.Contains(resultado.Warnings, a => a.Message.Contains("repetida", StringComparison.Ordinal));
    }

    [Fact]
    public void Read_DatosDesconocidosYValoresMalos_SeIgnoranOSeCorrigenConAvisos()
    {
        var resultado = Abrir(ConPlantillas(
            "<nodeTemplate id=\"a\" name=\"A\" extra=\"1\"><otro /><templateNode kind=\"rara\" dx=\"no\" dy=\"5\" width=\"-1\" height=\"10\"><text>x</text><raro />" +
            "<templateNode kind=\"plainText\" dx=\"1\" dy=\"2\" /></templateNode><templateNode kind=\"standard\" dx=\"0\" dy=\"0\"><text>segundo</text></templateNode></nodeTemplate>"));

        var plantilla = Assert.Single(resultado.Document.Map.NodeTemplates);
        Assert.Equal(NodeKind.Standard, plantilla.Root.Kind);
        Assert.Equal(new SGMM.Core.Geometry.Point2D(0, 5), plantilla.Root.Offset);
        Assert.True(plantilla.Root.Size.IsAuto);
        var hijo = Assert.Single(plantilla.Root.Children);
        Assert.Equal(NodeKind.PlainText, hijo.Kind);
        Assert.Equal(string.Empty, hijo.Text);
        Assert.True(resultado.Warnings.Count >= 6);
        Assert.Contains(resultado.Warnings, a => a.Message.Contains("nodos superiores", StringComparison.Ordinal));
    }

    [Fact]
    public void Read_PlantillaConDemasiadosNodos_SeDescartaConUnAviso()
    {
        var xml = new StringBuilder("<nodeTemplate id=\"grande\" name=\"Grande\"><templateNode kind=\"standard\" dx=\"0\" dy=\"0\"><text>raíz</text>");
        for (var i = 0; i < NodeTemplate.MaxNodes; i++)
        {
            xml.Append("<templateNode kind=\"standard\" dx=\"0\" dy=\"0\"><text>").Append(i).Append("</text></templateNode>");
        }

        xml.Append("</templateNode></nodeTemplate>");

        var resultado = Abrir(ConPlantillas(xml.ToString()));

        Assert.Empty(resultado.Document.Map.NodeTemplates);
        Assert.Contains(resultado.Warnings, a => a.Message.Contains("más de", StringComparison.Ordinal));
    }

    [Fact]
    public void Read_EstructuraMuyProfunda_NoAgotaLaPila()
    {
        var xml = new StringBuilder("<nodeTemplate id=\"profunda\" name=\"Profunda\">");
        for (var i = 0; i < 400; i++)
        {
            xml.Append("<templateNode kind=\"standard\" dx=\"1\" dy=\"0\"><text>").Append(i).Append("</text>");
        }

        xml.Insert(xml.Length, "</templateNode>", 400).Append("</nodeTemplate>");

        var resultado = Abrir(ConPlantillas(xml.ToString()));

        Assert.Equal(400, Assert.Single(resultado.Document.Map.NodeTemplates).CountNodes());
    }
}
