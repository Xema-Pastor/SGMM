using System.Text;
using System.Windows;
using System.Windows.Media;
using SGMM.App.Svg;

namespace SGMM.App.Tests.Svg;

public sealed class SvgImageReaderTests
{
    private static byte[] Svg(string content) => Encoding.UTF8.GetBytes(content);

    [Fact]
    public void Read_SoloViewBox_UsaSuTamano()
    {
        var image = SvgImageReader.Read(Svg("""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 12"><rect width="24" height="12"/></svg>"""));

        Assert.Equal(24, image.Width);
        Assert.Equal(12, image.Height);
        Assert.Equal(0, image.IgnoredElements);
    }

    [Fact]
    public void Read_AnchoYAltoConUnidades_LosPasaAUnidadesDelLienzo()
    {
        var image = SvgImageReader.Read(Svg("""<svg xmlns="http://www.w3.org/2000/svg" width="1in" height="72pt"><circle cx="5" cy="5" r="5"/></svg>"""));

        Assert.Equal(96, image.Width, 6);
        Assert.Equal(96, image.Height, 6);
    }

    [Fact]
    public void Read_SoloAnchoYViewBox_ElAltoSigueLaProporcion()
    {
        var image = SvgImageReader.Read(Svg("""<svg xmlns="http://www.w3.org/2000/svg" width="200" viewBox="0 0 100 50"/>"""));

        Assert.Equal(200, image.Width);
        Assert.Equal(100, image.Height);
    }

    [Fact]
    public void Read_SinTamano_UsaElDeSvgPorDefecto()
    {
        var image = SvgImageReader.Read(Svg("""<svg xmlns="http://www.w3.org/2000/svg"/>"""));

        Assert.Equal(300, image.Width);
        Assert.Equal(150, image.Height);
    }

    [Fact]
    public void Read_DibujoOcupaExactamenteElRectanguloDeLaImagen()
    {
        // La forma se sale de la imagen: el dibujo se recorta a su rectángulo.
        var image = SvgImageReader.Read(Svg("""<svg xmlns="http://www.w3.org/2000/svg" width="10" height="10"><rect x="-50" y="-50" width="500" height="500"/></svg>"""));

        Assert.Equal(new Rect(0, 0, 10, 10), image.Drawing.Bounds);
        Assert.True(image.Drawing.IsFrozen);
    }

    [Fact]
    public void Read_TextoYUse_SeCuentanComoNoDibujados()
    {
        var image = SvgImageReader.Read(Svg("""
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 10 10">
              <defs><linearGradient id="g"/></defs>
              <text x="0" y="5">Hola</text>
              <use href="#g"/>
              <g><path d="M0 0L10 10" stroke="red"/></g>
            </svg>
            """));

        Assert.Equal(2, image.IgnoredElements);
    }

    [Fact]
    public void Read_EntidadDeDtd_NoSeResuelve()
    {
        // Un SVG no debe poder leer archivos del equipo con entidades externas.
        var content = Svg("""
            <?xml version="1.0"?>
            <!DOCTYPE svg [<!ENTITY secreto SYSTEM "file:///c:/windows/win.ini">]>
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 10 10"><text>&secreto;</text></svg>
            """);

        Assert.Throws<FormatException>(() => SvgImageReader.Read(content));
    }

    [Theory]
    [InlineData("<html/>")]
    [InlineData("esto no es xml")]
    public void Read_NoEsSvg_LanzaFormatException(string content)
    {
        Assert.Throws<FormatException>(() => SvgImageReader.Read(Svg(content)));
    }

    [Theory]
    [InlineData("#f00", 255, 255, 0, 0)]
    [InlineData("#00ff0080", 128, 0, 255, 0)]
    [InlineData("rgb(0, 0, 255)", 255, 0, 0, 255)]
    [InlineData("rgba(255,255,255,0.5)", 128, 255, 255, 255)]
    [InlineData("rgb(100%, 0%, 0%)", 255, 255, 0, 0)]
    [InlineData("steelblue", 255, 70, 130, 180)]
    public void ParseColor_FormatosDeCss_DaElColor(string text, byte a, byte r, byte g, byte b)
    {
        var color = SvgImageReader.ParseColor(text, Colors.Black, out var understood);

        Assert.True(understood);
        Assert.Equal(Color.FromArgb(a, r, g, b), color);
    }

    [Fact]
    public void ParseColor_NoneYCurrentColor()
    {
        Assert.Null(SvgImageReader.ParseColor("none", Colors.Black, out _));
        Assert.Equal(Colors.Red, SvgImageReader.ParseColor("currentColor", Colors.Red, out _));
    }

    [Fact]
    public void ParseColor_Degradado_UsaElColorDeReservaYAvisa()
    {
        var color = SvgImageReader.ParseColor("url(#g) #00f", Colors.Black, out var understood);

        Assert.False(understood);
        Assert.Equal(Colors.Blue, color);
    }

    [Fact]
    public void ParseTransform_Lista_SeAplicaDeDerechaAIzquierda()
    {
        // translate(10) scale(2): primero se escala y después se traslada.
        var transform = SvgImageReader.ParseTransform("translate(10,0) scale(2)");

        Assert.NotNull(transform);
        Assert.Equal(new Point(12, 2), transform.Transform(new Point(1, 1)));
    }

    [Fact]
    public void ParseTransform_NoValida_DaNull()
    {
        Assert.Null(SvgImageReader.ParseTransform("girar(5)"));
        Assert.Null(SvgImageReader.ParseTransform(null));
    }
}
