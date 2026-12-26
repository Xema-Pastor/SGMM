using SGMM.Core.Model;
using SGMM.Persistence.Xml;
using static SGMM.Persistence.Tests.MapasDePrueba;

namespace SGMM.Persistence.Tests;

public class TmmIdaYVueltaTests
{
    public static TheoryData<string> Tamanos => [.. Nombres];

    [Theory]
    [MemberData(nameof(Tamanos))]
    public void WriteRead_MapaDeCadaTamano_RecuperaElMismoMapaSinAvisos(string nombre)
    {
        var original = Crear(nombre);

        var resultado = Abrir(Guardar(original));

        Assert.Empty(resultado.Warnings);
        Assert.Equal(TmmFormat.CurrentVersion, resultado.FileVersion);
        Assert.Equal(Describir(original), Describir(resultado.Document.Map));
    }

    [Theory]
    [MemberData(nameof(Tamanos))]
    public void SaveLoad_MapaDeCadaTamanoEnDisco_RecuperaElMismoMapa(string nombre)
    {
        using var carpeta = new CarpetaTemporal();
        var ruta = carpeta.Archivo($"{nombre}{TmmFormat.FileExtension}");
        var original = Crear(nombre);

        TmmFile.Save(new TmmDocument(original), ruta, new RelojFijo(original.Metadata.ModifiedAt));
        var resultado = TmmFile.Load(ruta);

        Assert.Empty(resultado.Warnings);
        Assert.Equal(Describir(original), Describir(resultado.Document.Map));
    }

    [Fact]
    public void WriteRead_DosVeces_ProduceElMismoXml()
    {
        var primero = Guardar(Completo());
        var segundo = Guardar(Abrir(primero).Document.Map);

        Assert.Equal(LeerEntrada(primero, TmmFormat.MapEntry), LeerEntrada(segundo, TmmFormat.MapEntry));
        Assert.Equal(LeerEntrada(primero, TmmFormat.StylesEntry), LeerEntrada(segundo, TmmFormat.StylesEntry));
    }

    [Fact]
    public void Write_Paquete_ContieneLasPartesConEspacioDeNombresYVersion()
    {
        var paquete = Guardar(Minimo());

        var manifiesto = LeerEntrada(paquete, TmmFormat.ManifestEntry);
        Assert.Contains("xmlns=\"urn:typsa:sgmm:tmm\"", manifiesto, StringComparison.Ordinal);
        Assert.Contains("<format version=\"1.4\" />", manifiesto, StringComparison.Ordinal);
        Assert.Contains($"<application name=\"SGMM\" version=\"{TmmFormat.ApplicationVersion}\" />", manifiesto, StringComparison.Ordinal);
        Assert.Contains("schemaVersion=\"1.4\"", LeerEntrada(paquete, TmmFormat.MapEntry), StringComparison.Ordinal);
        Assert.Contains("schemaVersion=\"1.4\"", LeerEntrada(paquete, TmmFormat.StylesEntry), StringComparison.Ordinal);
    }

    [Fact]
    public void ApplicationVersion_EsLaVersionSemanticaSinSufijo()
    {
        Assert.Matches(@"^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$", TmmFormat.ApplicationVersion);
    }

    [Fact]
    public void Write_Xml_EsLegibleConSangria()
    {
        var mapa = LeerEntrada(Guardar(Completo()), TmmFormat.MapEntry);

        Assert.StartsWith("<?xml version=\"1.0\" encoding=\"utf-8\"?>", mapa, StringComparison.Ordinal);
        Assert.Contains("\n  <title>", mapa, StringComparison.Ordinal);
        Assert.Contains("\n  <node ", mapa, StringComparison.Ordinal);
        Assert.Contains("\n    <node ", mapa, StringComparison.Ordinal);
        Assert.Contains("<text>Hijo con&#xD;\nsalto de línea", mapa, StringComparison.Ordinal);
    }

    [Fact]
    public void Write_TextoConCaracteresDeControl_LosQuitaYGuarda()
    {
        var mapa = MindMap.Restore(MindMap.Create("x", "y").ToSnapshot() is var s
            ? s with { Root = s.Root with { Text = "a\u0001b\u0008c\uD800d😀" } }
            : throw new InvalidOperationException());

        var resultado = Abrir(Guardar(mapa));

        Assert.Equal("abcd😀", resultado.Document.Map.Root.Text);
    }

    [Fact]
    public void EnumMap_TodosLosValoresDeLasEnumeraciones_TienenNombreEnElFormato()
    {
        AssertCompleto(XmlValues.NodeKinds);
        AssertCompleto(XmlValues.FillStyles);
        AssertCompleto(XmlValues.TextAligns);
        AssertCompleto(XmlValues.LineStyles);
        AssertCompleto(XmlValues.Routings);
        AssertCompleto(XmlValues.LineCaps);
        AssertCompleto(XmlValues.MenuThemes);
        AssertCompleto(XmlValues.LinkKinds);
    }

    private static void AssertCompleto<T>(EnumMap<T> mapa)
        where T : struct, Enum
    {
        foreach (var valor in Enum.GetValues<T>())
        {
            Assert.True(mapa.TryParse(mapa.ToXml(valor), out var leido));
            Assert.Equal(valor, leido);
        }
    }
}
