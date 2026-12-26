using SGMM.Core.Model;
using SGMM.Core.Styles;
using static SGMM.Persistence.Tests.MapasDePrueba;

namespace SGMM.Persistence.Tests;

/// <summary>
/// Archivos guardados con versiones anteriores del formato (carpeta <c>Compatibilidad/</c>, que no se
/// modifica nunca): se abren sin avisos y se convierten a la versión actual.
/// </summary>
public class TmmCompatibilidadTests
{
    private const string Ejemplo10 = "ejemplo-formato-1.0.tmm";

    private static byte[] Leer(string nombre) => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Compatibilidad", nombre));

    [Fact]
    public void Read_Archivo10_SeAbreSinAvisosConTodosSusNodos()
    {
        var resultado = Abrir(Leer(Ejemplo10));

        Assert.Empty(resultado.Warnings);
        Assert.Equal(new FormatVersion(1, 0), resultado.FileVersion);
        Assert.Equal(30, resultado.Document.Map.Nodes.Count);
    }

    [Fact]
    public void Read_Archivo10_TiposIntegradosSinCambios_PasanALosPredeterminadosDe11()
    {
        var mapa = Abrir(Leer(Ejemplo10)).Document.Map;

        Assert.Equal(StylePalette.DefaultNodeTypes, mapa.Palette.NodeTypes);
    }

    [Fact]
    public void Read_Archivo10_HijosDelCentral_PasanAPrincipalYLosDemasSiguenEnSecundario()
    {
        var mapa = Abrir(Leer(Ejemplo10)).Document.Map;

        Assert.All(mapa.GetChildren(mapa.Root.Id), n => Assert.Equal(BuiltInStyleIds.MainNode, n.NodeTypeId));
        var profundos = mapa.Nodes.Where(n => mapa.GetDepth(n.Id) >= 2).ToList();
        Assert.NotEmpty(profundos);
        Assert.All(profundos, n => Assert.Equal(BuiltInStyleIds.SecondaryNode, n.NodeTypeId));
    }

    [Fact]
    public void Read_Archivo10_TipoIntegradoCambiadoAMano_SeConservaConLosValoresNuevosPorDefecto()
    {
        var paquete = Transformar(Leer(Ejemplo10), TmmFormat.StylesEntry, xml => xml
            .Replace("name=\"Central\" shape=\"roundedRectangle\" fill=\"#005493FF\"", "name=\"Raíz\" shape=\"hexagon\" fill=\"#112233FF\"", StringComparison.Ordinal));

        var resultado = Abrir(paquete);

        Assert.Empty(resultado.Warnings);
        var central = resultado.Document.Map.Palette.FindNodeType(BuiltInStyleIds.CentralNode)!;
        Assert.Equal("Raíz", central.Name);
        Assert.Equal(ShapeIds.Hexagon, central.Shape);
        Assert.Equal(new ColorRgba(0x11, 0x22, 0x33), central.Fill);
        Assert.Equal(16, central.FontSize);
        Assert.Equal(new NodeType { Id = "x", Name = "x" }.MaxWidth, central.MaxWidth);
        Assert.Equal("Principal", resultado.Document.Map.Palette.NodeTypes[1].Name);
    }

    [Fact]
    public void Read_Archivo10_HijoDeTextoSimpleDelCentral_ConservaSuTipo()
    {
        var paquete = Transformar(Leer(Ejemplo10), TmmFormat.MapEntry, xml =>
        {
            const string Estandar = "kind=\"standard\" type=\"nodo.estandar\"";
            var primero = xml.IndexOf(Estandar, StringComparison.Ordinal);
            return string.Concat(xml.AsSpan(0, primero), "kind=\"plainText\" type=\"nodo.estandar\"", xml.AsSpan(primero + Estandar.Length));
        });

        var mapa = Abrir(paquete).Document.Map;

        var hijo = mapa.GetChildren(mapa.Root.Id)[0];
        Assert.Equal(NodeKind.PlainText, hijo.Kind);
        Assert.Equal(BuiltInStyleIds.SecondaryNode, hijo.NodeTypeId);
    }

    [Fact]
    public void ReadWrite_Archivo10_SeGuardaComo11YSeVuelveAAbrirIgual()
    {
        var mapa = Abrir(Leer(Ejemplo10)).Document.Map;

        var paquete = Guardar(mapa);
        var resultado = Abrir(paquete);

        Assert.Empty(resultado.Warnings);
        Assert.Equal(TmmFormat.CurrentVersion, resultado.FileVersion);
        Assert.Contains("<format version=\"1.1\" />", LeerEntrada(paquete, TmmFormat.ManifestEntry), StringComparison.Ordinal);
        Assert.Equal(Describir(mapa), Describir(resultado.Document.Map));
    }
}
