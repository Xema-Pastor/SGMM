using SGMM.App.Views;
using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.App.Tests.Views;

// NodeRenderer guarda cachés estáticas pensadas para el hilo de la interfaz: sus pruebas no se ejecutan en paralelo.
[Collection(nameof(NodeRenderer))]
public sealed class NodeRendererTests
{
    private const string TextoLargo = "Un texto bastante largo que no cabe en una sola línea del nodo y tiene que pasar a la siguiente";

    private static readonly NodeType Base = new()
    {
        Id = "nodo.prueba",
        Name = "Prueba",
        Shape = ShapeIds.Rectangle,
        Padding = 8,
        FontSize = 12,
        MinWidth = 0,
        MinHeight = 0,
        MaxWidth = 200,
    };

    [Fact]
    public void Measure_TextoLargo_NoPasaDelAnchoMaximoYCreceHaciaAbajo()
    {
        var corto = NodeRenderer.Measure("Corto", Base, NodeSize.Auto);
        var largo = NodeRenderer.Measure(TextoLargo, Base, NodeSize.Auto);

        Assert.True(largo.Width <= Base.MaxWidth + 1, $"ancho {largo.Width}");
        Assert.True(largo.Height > corto.Height * 2, $"alto {largo.Height} frente a {corto.Height}");
    }

    [Fact]
    public void Measure_RespetaElTamanoMinimo()
    {
        var tamano = NodeRenderer.Measure("A", Base with { MinWidth = 150, MinHeight = 60 }, NodeSize.Auto);

        Assert.Equal(new Size2D(150, 60), tamano);
    }

    [Fact]
    public void Measure_TamanoFijo_DevuelveElTamanoFijo()
    {
        Assert.Equal(new Size2D(90, 40), NodeRenderer.Measure(TextoLargo, Base, NodeSize.Fixed(new Size2D(90, 40))));
    }

    [Fact]
    public void Measure_MasLetraYMasMargen_NodoMayor()
    {
        var normal = NodeRenderer.Measure("Texto", Base, NodeSize.Auto);
        var grande = NodeRenderer.Measure("Texto", Base with { FontSize = 20, Padding = 16 }, NodeSize.Auto);

        Assert.True(grande.Width > normal.Width && grande.Height > normal.Height);
    }

    [Fact]
    public void Measure_ElipseMayorQueRectangulo()
    {
        var rectangulo = NodeRenderer.Measure("Texto", Base, NodeSize.Auto);
        var elipse = NodeRenderer.Measure("Texto", Base with { Shape = ShapeIds.Ellipse }, NodeSize.Auto);

        Assert.True(elipse.Width > rectangulo.Width && elipse.Height > rectangulo.Height);
    }

    [Theory]
    [InlineData(ShapeIds.Hexagon)]
    [InlineData(ShapeIds.Diamond)]
    [InlineData(ShapeIds.Parallelogram)]
    [InlineData(ShapeIds.Capsule)]
    [InlineData(ShapeIds.Ellipse)]
    [InlineData(ShapeIds.Circle)]
    public void Measure_TextoCorto_UnaSolaLineaEnCualquierForma(string forma)
    {
        var estilo = Base with { Shape = forma, MaxWidth = 260 };
        var unaLinea = NodeRenderer.Measure("Texto", estilo, NodeSize.Auto);
        var dosLineas = NodeRenderer.Measure("Texto" + Environment.NewLine + "ejemplo", estilo, NodeSize.Auto);

        Assert.True(unaLinea.Height < dosLineas.Height, $"{forma}: {unaLinea} frente a {dosLineas}");
        Assert.Equal(unaLinea, NodeRenderer.Measure("Texto", estilo with { MaxWidth = 2000 }, NodeSize.Auto));
    }

    [Theory]
    [InlineData(ShapeIds.Hexagon)]
    [InlineData(ShapeIds.Diamond)]
    [InlineData(ShapeIds.Capsule)]
    public void Measure_TextoLargo_LaFormaNoPasaMuchoDelAnchoMaximo(string forma)
    {
        var tamano = NodeRenderer.Measure(TextoLargo, Base with { Shape = forma, MaxWidth = 260 }, NodeSize.Auto);

        Assert.True(tamano.Width <= 261, $"{forma}: ancho {tamano.Width}");
    }

    [Fact]
    public void Measure_ValoresNoValidos_NoFalla()
    {
        var raro = Base with { FontSize = -4, Padding = double.NaN, MaxWidth = double.PositiveInfinity, FontFamily = "", Shape = "forma.inexistente" };

        var tamano = NodeRenderer.Measure(string.Empty, raro, NodeSize.Auto);

        Assert.True(tamano.Width >= 1 && tamano.Height >= 1);
    }
}
