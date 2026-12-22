using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.Core.Tests;

public class ValoresTests
{
    [Theory]
    [InlineData(-1, 10)]
    [InlineData(10, -1)]
    [InlineData(double.NaN, 10)]
    public void Size2D_DimensionInvalida_LanzaExcepcion(double ancho, double alto)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Size2D(ancho, alto));
    }

    [Fact]
    public void Rect2D_Contains_IncluyeLosBordes()
    {
        var rect = new Rect2D(new Point2D(10, 20), new Size2D(100, 50));

        Assert.True(rect.Contains(new Point2D(10, 20)));
        Assert.True(rect.Contains(new Point2D(110, 70)));
        Assert.False(rect.Contains(new Point2D(111, 70)));
        Assert.Equal(new Point2D(60, 45), rect.Center);
    }

    [Fact]
    public void NodeSize_Fixed_GuardaElTamano()
    {
        var tamano = NodeSize.Fixed(new Size2D(120, 40));

        Assert.False(tamano.IsAuto);
        Assert.Equal(NodeSizeMode.Fixed, tamano.Mode);
        Assert.Equal(new Size2D(120, 40), tamano.FixedSize);
    }

    [Fact]
    public void NodeSize_FixedConDimensionCero_LanzaExcepcion()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NodeSize.Fixed(new Size2D(0, 40)));
    }

    [Fact]
    public void LinkRef_ExternoConDestinoVacio_LanzaExcepcion()
    {
        Assert.Throws<ArgumentException>(() => LinkRef.ToExternal(LinkKind.Url, " "));
    }

    [Fact]
    public void LinkRef_ExternoDeClaseNodo_LanzaExcepcion()
    {
        Assert.Throws<ArgumentException>(() => LinkRef.ToExternal(LinkKind.Node, Guid.NewGuid().ToString()));
    }

    [Fact]
    public void LinkRef_ToNode_GuardaElIdDelNodo()
    {
        var id = Guid.NewGuid();

        var enlace = LinkRef.ToNode(id);

        Assert.Equal(LinkKind.Node, enlace.Kind);
        Assert.Equal(id, enlace.TargetNodeId);
        Assert.Equal(id.ToString(), enlace.Target);
    }

    [Fact]
    public void LinkRef_Externo_NoTieneIdDeNodo()
    {
        Assert.Null(LinkRef.ToExternal(LinkKind.Url, "https://www.typsa.com").TargetNodeId);
    }

    [Fact]
    public void ColorRgba_ToHex_DevuelveFormatoRRGGBBAA()
    {
        Assert.Equal("#0054937F", new ColorRgba(0, 84, 147, 127).ToHex());
    }
}
