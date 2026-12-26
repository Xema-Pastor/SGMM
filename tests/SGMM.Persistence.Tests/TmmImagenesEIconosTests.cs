using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Styles;
using static SGMM.Persistence.Tests.MapasDePrueba;

namespace SGMM.Persistence.Tests;

/// <summary>Novedades del formato 1.5: imágenes incrustadas en los nodos e iconos con color, tamaño y lugar.</summary>
public class TmmImagenesEIconosTests
{
    private const string Foto = "images/0f8b2c1d.png";
    private const string Plano = "images/plano-planta.svg";
    private static readonly byte[] Svg = "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 10 10\"><rect width=\"10\" height=\"10\"/></svg>"u8.ToArray();

    /// <summary>
    /// Mapa con una imagen en un nodo estándar, una imagen como nodo propio, un icono libre y un icono
    /// con todos sus atributos, más sus adjuntos.
    /// </summary>
    private static TmmDocument ConImagenes()
    {
        var snapshot = MindMap.Create("Obra", "Pruebas").ToSnapshot();
        var conImagen = Nodo("Fachada") with
        {
            Image = new NodeImage(Foto, new Size2D(640, 480), new Size2D(160, 120)),
            Icon = new IconRef("tabler:camera") { Placement = IconPlacement.Right },
        };
        var imagenSola = Nodo(string.Empty) with
        {
            Kind = NodeKind.PlainText,
            NodeTypeId = BuiltInStyleIds.PlainTextNode,
            Image = NodeImage.Create(Plano, new Size2D(1000, 300), 250),
        };
        var iconoLibre = Nodo(string.Empty) with
        {
            Kind = NodeKind.PlainText,
            NodeTypeId = BuiltInStyleIds.PlainTextNode,
            Position = new Point2D(500, 500),
            Branch = null,
            Icon = new IconRef("tabler:star") { Color = new ColorRgba(255, 200, 0), Size = 48, Placement = IconPlacement.Top },
        };
        var mapa = MindMap.Restore(snapshot with
        {
            Root = snapshot.Root with { Children = [conImagen, imagenSola] },
            FloatingNodes = [iconoLibre],
        });
        return new TmmDocument(mapa, [new(Foto, Png1x1), new(Plano, Svg)]);
    }

    [Fact]
    public void ReadWrite_ImagenesEIconos_SeConservanExactamente()
    {
        var documento = ConImagenes();

        var resultado = Abrir(Guardar(documento));

        Assert.Empty(resultado.Warnings);
        Assert.Equal(Describir(documento.Map), Describir(resultado.Document.Map));
        Assert.Equal(Png1x1, resultado.Document.Assets[Foto].ToArray());
        Assert.Equal(Svg, resultado.Document.Assets[Plano].ToArray());
    }

    [Theory]
    [InlineData("manifest.xml")]
    [InlineData("map.xml")]
    [InlineData("styles.xml")]
    public void Write_ImagenesEIconos_CumplenElEsquema(string parte)
    {
        var xml = LeerEntrada(Guardar(ConImagenes()), parte);

        Assert.Empty(TmmEsquemaTests.Validar(xml));
    }

    [Fact]
    public void Write_ImagenEIcono_EscribeLosAtributosEsperados()
    {
        var xml = LeerEntrada(Guardar(ConImagenes()), TmmFormat.MapEntry);

        Assert.Contains($"<image asset=\"{Foto}\" naturalWidth=\"640\" naturalHeight=\"480\" width=\"160\" height=\"120\" />", xml, StringComparison.Ordinal);
        Assert.Contains("<icon key=\"tabler:star\" color=\"#FFC800FF\" size=\"48\" placement=\"top\" />", xml, StringComparison.Ordinal);
    }

    [Fact]
    public void Write_IconoConValoresPredeterminados_SoloEscribeLaClave()
    {
        var snapshot = MindMap.Create("Obra", "Pruebas").ToSnapshot();
        var mapa = MindMap.Restore(snapshot with { Root = snapshot.Root with { Icon = new IconRef("tabler:home") } });

        var xml = LeerEntrada(Guardar(mapa), TmmFormat.MapEntry);

        Assert.Contains("<icon key=\"tabler:home\" />", xml, StringComparison.Ordinal);
    }

    [Fact]
    public void Read_ImagenSinAdjunto_ConservaLaReferenciaYAvisa()
    {
        var documento = ConImagenes();
        var paquete = ConEntrada(Guardar(documento), TmmFormat.AssetsFolder + Foto, (byte[]?)null);

        var resultado = Abrir(paquete);

        var aviso = Assert.Single(resultado.Warnings);
        Assert.Equal(TmmFormat.AssetsFolder + Foto, aviso.Part);
        Assert.Contains(resultado.Document.Map.Nodes, n => n.Image?.AssetName == Foto);
    }

    [Fact]
    public void Read_ImagenConNombreNoValido_SeDescartaConUnAviso()
    {
        var paquete = Transformar(Guardar(ConImagenes()), TmmFormat.MapEntry, xml => xml.Replace($"asset=\"{Foto}\"", "asset=\"../fuera.png\"", StringComparison.Ordinal));

        var resultado = Abrir(paquete);

        Assert.Contains(resultado.Warnings, a => a.Message.Contains("no indica un adjunto válido", StringComparison.Ordinal));
        Assert.DoesNotContain(resultado.Document.Map.Nodes, n => n.Image?.AssetName == Foto);
        Assert.Contains(resultado.Document.Map.Nodes, n => n.Text == "Fachada");
    }

    [Fact]
    public void Read_ImagenSinTamanoOriginal_UsaElTamanoDibujadoConUnAviso()
    {
        var paquete = Transformar(Guardar(ConImagenes()), TmmFormat.MapEntry, xml => xml.Replace(" naturalWidth=\"640\" naturalHeight=\"480\"", string.Empty, StringComparison.Ordinal));

        var resultado = Abrir(paquete);

        Assert.Single(resultado.Warnings);
        var imagen = resultado.Document.Map.Nodes.Single(n => n.Text == "Fachada").Image!;
        Assert.Equal(new Size2D(160, 120), imagen.NaturalSize);
        Assert.Equal(new Size2D(160, 120), imagen.Size);
    }

    [Fact]
    public void Read_ImagenSinNingunTamano_SeDescartaConUnAviso()
    {
        var paquete = Transformar(Guardar(ConImagenes()), TmmFormat.MapEntry, xml => xml
            .Replace(" naturalWidth=\"640\" naturalHeight=\"480\"", string.Empty, StringComparison.Ordinal)
            .Replace(" width=\"160\" height=\"120\"", " width=\"0\" height=\"-3\"", StringComparison.Ordinal));

        var resultado = Abrir(paquete);

        Assert.Contains(resultado.Warnings, a => a.Message.Contains("no tiene un tamaño válido", StringComparison.Ordinal));
        Assert.Null(resultado.Document.Map.Nodes.Single(n => n.Text == "Fachada").Image);
    }

    [Fact]
    public void Read_ImagenDeformada_RecuperaLaProporcionConUnAviso()
    {
        var paquete = Transformar(Guardar(ConImagenes()), TmmFormat.MapEntry, xml => xml.Replace("width=\"160\" height=\"120\"", "width=\"160\" height=\"500\"", StringComparison.Ordinal));

        var resultado = Abrir(paquete);

        Assert.Single(resultado.Warnings);
        Assert.Equal(new Size2D(160, 120), resultado.Document.Map.Nodes.Single(n => n.Text == "Fachada").Image!.Size);
    }

    [Theory]
    [InlineData("size=\"48\"", "size=\"2\"", IconRef.MinSize)]
    [InlineData("size=\"48\"", "size=\"9000\"", IconRef.MaxSize)]
    public void Read_TamanoDeIconoFueraDeRango_LoAcotaConUnAviso(string original, string cambiado, double esperado)
    {
        var paquete = Transformar(Guardar(ConImagenes()), TmmFormat.MapEntry, xml => xml.Replace(original, cambiado, StringComparison.Ordinal));

        var resultado = Abrir(paquete);

        Assert.Single(resultado.Warnings);
        Assert.Equal(esperado, resultado.Document.Map.FloatingNodes[0].Icon!.Size);
    }

    [Fact]
    public void Read_LugarYColorDeIconoNoValidos_UsaLosPredeterminadosConAvisos()
    {
        var paquete = Transformar(Guardar(ConImagenes()), TmmFormat.MapEntry, xml => xml
            .Replace("placement=\"top\"", "placement=\"diagonal\"", StringComparison.Ordinal)
            .Replace("color=\"#FFC800FF\"", "color=\"amarillo\"", StringComparison.Ordinal));

        var resultado = Abrir(paquete);

        Assert.Equal(2, resultado.Warnings.Count);
        var icono = resultado.Document.Map.FloatingNodes[0].Icon!;
        Assert.Equal(IconPlacement.Left, icono.Placement);
        Assert.Null(icono.Color);
        Assert.Equal(48, icono.Size);
    }

    [Fact]
    public void Read_AtributoDesconocidoEnLaImagen_SeIgnoraConUnAviso()
    {
        var paquete = Transformar(Guardar(ConImagenes()), TmmFormat.MapEntry, xml => xml.Replace($"<image asset=\"{Foto}\"", $"<image rotation=\"90\" asset=\"{Foto}\"", StringComparison.Ordinal));

        var resultado = Abrir(paquete);

        Assert.Single(resultado.Warnings);
        Assert.NotNull(resultado.Document.Map.Nodes.Single(n => n.Text == "Fachada").Image);
    }
}
