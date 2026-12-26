using SGMM.Core.Styles;
using SGMM.Core.Tests.Model;

namespace SGMM.Core.Tests.Styles;

public class EstiloLocalTests
{
    private static readonly ColorRgba Rojo = new(200, 0, 0);

    [Fact]
    public void NodeTypeWith_SinCambiosLocales_DevuelveElMismoEstilo()
    {
        var estilo = new NodeType { Id = "n", Name = "N" };

        Assert.Same(estilo, estilo.With(null));
        Assert.Equal(estilo, estilo.With(new NodeStyleOverride()));
    }

    [Fact]
    public void NodeTypeWith_ConCambiosLocales_SoloSustituyeLoIndicado()
    {
        var estilo = new NodeType { Id = "n", Name = "N", FontSize = 12, Shape = ShapeIds.Rectangle };

        var efectivo = estilo.With(new NodeStyleOverride { Fill = Rojo, Shape = ShapeIds.Ellipse });

        Assert.Equal(Rojo, efectivo.Fill);
        Assert.Equal(ShapeIds.Ellipse, efectivo.Shape);
        Assert.Equal(12, efectivo.FontSize);
        Assert.Equal(estilo.BorderColor, efectivo.BorderColor);
        Assert.Equal("n", efectivo.Id);
    }

    [Fact]
    public void NodeTypeWith_TodasLasPropiedades_SeSustituyen()
    {
        var estilo = new NodeType { Id = "n", Name = "N" };
        var cambios = new NodeStyleOverride
        {
            Shape = ShapeIds.Parallelogram,
            CornerRadius = 3,
            Fill = Rojo,
            FillStyle = FillStyle.HorizontalGradient,
            FillEnd = ColorRgba.Black,
            BorderColor = Rojo,
            BorderThickness = 4,
            BorderStyle = LineStyle.Dashed,
            HasShadow = true,
            Padding = 1,
            FontFamily = "Consolas",
            FontSize = 30,
            IsBold = true,
            IsItalic = true,
            TextColor = Rojo,
            TextAlignment = TextAlign.Right,
            MinWidth = 11,
            MinHeight = 12,
            MaxWidth = 13,
        };

        var efectivo = estilo.With(cambios);

        Assert.Equal(
            estilo with
            {
                Shape = ShapeIds.Parallelogram,
                CornerRadius = 3,
                Fill = Rojo,
                FillStyle = FillStyle.HorizontalGradient,
                FillEnd = ColorRgba.Black,
                BorderColor = Rojo,
                BorderThickness = 4,
                BorderStyle = LineStyle.Dashed,
                HasShadow = true,
                Padding = 1,
                FontFamily = "Consolas",
                FontSize = 30,
                IsBold = true,
                IsItalic = true,
                TextColor = Rojo,
                TextAlignment = TextAlign.Right,
                MinWidth = 11,
                MinHeight = 12,
                MaxWidth = 13,
            },
            efectivo);
    }

    [Theory]
    [InlineData("rectangle", true)]
    [InlineData("flujo.decision", true)]
    [InlineData("img_logo-2", true)]
    [InlineData("", false)]
    [InlineData(null, false)]
    [InlineData("con espacio", false)]
    [InlineData("ñandú", false)]
    public void ShapeIdsIsValid_SegunLaSintaxis(string? id, bool valido)
    {
        Assert.Equal(valido, ShapeIds.IsValid(id));
    }

    [Fact]
    public void ShapeIds_Integradas_SonValidasYNoSeRepiten()
    {
        Assert.Equal(10, ShapeIds.BuiltIn.Count);
        Assert.All(ShapeIds.BuiltIn, id => Assert.True(ShapeIds.IsValid(id)));
        Assert.Equal(ShapeIds.BuiltIn.Count, ShapeIds.BuiltIn.Distinct().Count());
        Assert.False(ShapeIds.IsValid(new string('a', ShapeIds.MaxLength + 1)));
    }

    [Fact]
    public void ConnectorTypeWith_ConCambiosLocales_SoloSustituyeLoIndicado()
    {
        var estilo = new ConnectorType { Id = "c", Name = "C", Thickness = 1.5, LineStyle = LineStyle.Solid };

        var efectivo = estilo.With(new ConnectorStyleOverride { Color = Rojo, LineStyle = LineStyle.Dotted });

        Assert.Equal(Rojo, efectivo.Color);
        Assert.Equal(LineStyle.Dotted, efectivo.LineStyle);
        Assert.Equal(1.5, efectivo.Thickness);
        Assert.Same(estilo, estilo.With(null));
    }

    [Fact]
    public void GetEffectiveStyle_NodoConCambiosLocales_CombinaPaletaYCambios()
    {
        var arbol = new ArbolDePrueba();
        arbol.A.StyleOverride = new NodeStyleOverride { Fill = Rojo, IsBold = true };

        var efectivo = arbol.Mapa.GetEffectiveStyle(arbol.A.Id);
        var dePaleta = arbol.Mapa.Palette.FindNodeType(arbol.A.NodeTypeId)!;

        Assert.Equal(Rojo, efectivo.Fill);
        Assert.True(efectivo.IsBold);
        Assert.Equal(dePaleta.Shape, efectivo.Shape);
        Assert.Equal(dePaleta.Fill, arbol.Mapa.GetEffectiveStyle(arbol.B.Id).Fill);
    }

    [Fact]
    public void GetEffectiveStyle_CambioEnLaPaleta_AfectaATodosLosNodosQueLaUsan()
    {
        var arbol = new ArbolDePrueba();
        var estandar = arbol.Mapa.Palette.FindNodeType(BuiltInStyleIds.SecondaryNode)!;

        arbol.Mapa.Palette.ReplaceNodeType(estandar with { Shape = ShapeIds.Hexagon });

        Assert.Equal(ShapeIds.Hexagon, arbol.Mapa.GetEffectiveStyle(arbol.A1.Id).Shape);
        Assert.Equal(ShapeIds.Hexagon, arbol.Mapa.GetEffectiveStyle(arbol.A2.Id).Shape);
        Assert.NotEqual(ShapeIds.Hexagon, arbol.Mapa.GetEffectiveStyle(arbol.A.Id).Shape);
    }

    [Fact]
    public void GetEffectiveStyle_RamaConCambiosLocales_EsIndependienteDelEstiloDeLosNodos()
    {
        var arbol = new ArbolDePrueba();
        var rama = arbol.Mapa.FindHierarchicalConnector(arbol.A.Id)!;
        arbol.A.StyleOverride = new NodeStyleOverride { BorderColor = Rojo };
        rama.StyleOverride = new ConnectorStyleOverride { Thickness = 4 };

        var efectivo = arbol.Mapa.GetEffectiveStyle(rama);

        Assert.Equal(BuiltInStyleIds.HierarchicalConnector, efectivo.Id);
        Assert.Equal(4, efectivo.Thickness);
        Assert.NotEqual(Rojo, efectivo.Color);
    }
}
