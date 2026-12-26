using System.Windows;
using System.Windows.Media;
using SGMM.App.Shapes;
using SGMM.Core.Styles;

namespace SGMM.App.Tests.Shapes;

public sealed class ShapeRegistryTests
{
    [Fact]
    public void Default_TieneTodasLasFormasIntegradasEnOrden()
    {
        Assert.Equal(ShapeIds.BuiltIn, ShapeRegistry.Default.All.Select(s => s.Id));
        Assert.All(ShapeRegistry.Default.All, s => Assert.False(string.IsNullOrWhiteSpace(s.DisplayName)));
    }

    [Fact]
    public void Get_FormaNoRegistrada_DevuelveElRectangulo()
    {
        var registro = ShapeRegistry.CreateWithBuiltIns();

        Assert.Same(registro.Fallback, registro.Get("flujo.decision"));
        Assert.Same(registro.Fallback, registro.Get(null));
        Assert.Equal(ShapeIds.Rectangle, registro.Fallback.Id);
    }

    [Fact]
    public void Register_FormaNueva_SeDibujaSinTocarLasDemas()
    {
        var registro = ShapeRegistry.CreateWithBuiltIns();
        var decision = new FormaDePrueba("flujo.decision");

        registro.Register(decision);

        Assert.True(registro.Contains("flujo.decision"));
        Assert.Same(decision, registro.Get("flujo.decision"));
        Assert.Equal(ShapeIds.BuiltIn.Count + 1, registro.All.Count);
    }

    [Fact]
    public void Register_IdRepetido_Falla()
    {
        var registro = ShapeRegistry.CreateWithBuiltIns();

        Assert.Throws<ArgumentException>(() => registro.Register(new FormaDePrueba(ShapeIds.Ellipse)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("con espacios")]
    [InlineData("acentuación")]
    public void Register_IdNoValido_Falla(string id)
    {
        Assert.Throws<ArgumentException>(() => new ShapeRegistry().Register(new FormaDePrueba(id)));
    }

    public static TheoryData<string> FormasIntegradas() => [.. ShapeIds.BuiltIn];

    // El círculo se mide por la diagonal del contenido (más ajustado que su cuadrado inscrito): tiene su propia prueba.
    public static TheoryData<string> FormasIntegradasSalvoCirculo() => [.. ShapeIds.BuiltIn.Where(id => id != ShapeIds.Circle)];

    [Theory]
    [MemberData(nameof(FormasIntegradasSalvoCirculo))]
    public void GetOuterSize_ElContenidoCabeDentroDeLaForma(string id)
    {
        var forma = ShapeRegistry.Default.Get(id);
        var contenido = new Size(120, 40);

        var exterior = forma.GetOuterSize(contenido);
        var zona = forma.GetContentBounds(new Rect(new Point(10, 20), exterior));

        Assert.True(exterior.Width >= contenido.Width && exterior.Height >= contenido.Height);
        Assert.True(zona.Width >= contenido.Width - 0.01, $"{id}: ancho {zona.Width}");
        Assert.True(zona.Height >= contenido.Height - 0.01, $"{id}: alto {zona.Height}");
        Assert.True(zona.Left >= 10 && zona.Top >= 20 && zona.Right <= 10 + exterior.Width + 0.01 && zona.Bottom <= 20 + exterior.Height + 0.01);
    }

    [Theory]
    [MemberData(nameof(FormasIntegradas))]
    public void CreateOutline_QuedaDentroDelRectangulo(string id)
    {
        var rect = new Rect(5, 5, 160, 60);

        var contorno = ShapeRegistry.Default.Get(id).CreateOutline(rect, 8).Bounds;

        Assert.False(contorno.IsEmpty);
        Assert.True(contorno.Left >= rect.Left - 0.01 && contorno.Right <= rect.Right + 0.01);
        Assert.True(contorno.Top >= rect.Top - 0.01 && contorno.Bottom <= rect.Bottom + 0.01);
    }

    [Fact]
    public void Circulo_LasEsquinasDelContenidoQuedanDentroDelCirculo()
    {
        var circulo = ShapeRegistry.Default.Get(ShapeIds.Circle);
        var contenido = new Size(120, 40);

        var exterior = circulo.GetOuterSize(contenido);
        var contorno = circulo.CreateOutline(new Rect(exterior), 0);
        var caja = new Rect((exterior.Width - contenido.Width) / 2, (exterior.Height - contenido.Height) / 2, contenido.Width, contenido.Height);
        caja.Inflate(-0.5, -0.5);

        Assert.Equal(exterior.Width, exterior.Height);
        Assert.All([caja.TopLeft, caja.TopRight, caja.BottomLeft, caja.BottomRight], esquina => Assert.True(contorno.FillContains(esquina)));
    }

    private sealed class FormaDePrueba(string id) : ShapeRenderer(id, "Prueba")
    {
        public override Geometry CreateOutline(Rect bounds, double cornerRadius) => new RectangleGeometry(bounds);
    }
}
