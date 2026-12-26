using SGMM.App.Views;
using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.App.Tests.Views;

// NodeRenderer guarda cachés estáticas pensadas para el hilo de la interfaz: sus pruebas no se ejecutan en paralelo.
[Collection(nameof(NodeRenderer))]
public sealed class NodeRendererMediaTests
{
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

    private static NodeImage Imagen(double width, double height) => new("images/a.png", new Size2D(width, height), new Size2D(width, height));

    [Fact]
    public void Measure_SoloImagenSinTexto_EsLaImagenMasLosMargenes()
    {
        var tamano = NodeRenderer.Measure(string.Empty, Base, NodeSize.Auto, new NodeMedia(Imagen(120, 80), null));

        Assert.Equal(new Size2D(136, 96), tamano);
    }

    [Fact]
    public void Measure_SoloIconoSinTexto_EsElIconoMasLosMargenes()
    {
        var tamano = NodeRenderer.Measure(string.Empty, Base, NodeSize.Auto, new NodeMedia(null, new IconRef("tabler:home") { Size = 32 }));

        Assert.Equal(new Size2D(48, 48), tamano);
    }

    [Fact]
    public void Measure_IconoALaIzquierda_EnsanchaElNodo()
    {
        var texto = NodeRenderer.Measure("Texto", Base, NodeSize.Auto);
        var conIcono = NodeRenderer.Measure("Texto", Base, NodeSize.Auto, new NodeMedia(null, new IconRef("tabler:home") { Size = 20 }));

        Assert.Equal(texto.Width + 24, conIcono.Width, 0);
        Assert.True(conIcono.Height >= texto.Height);
    }

    [Fact]
    public void Measure_IconoEncima_AlargaElNodo()
    {
        var texto = NodeRenderer.Measure("Texto", Base, NodeSize.Auto);
        var conIcono = NodeRenderer.Measure("Texto", Base, NodeSize.Auto, new NodeMedia(null, new IconRef("tabler:home") { Size = 20, Placement = IconPlacement.Top }));

        Assert.Equal(texto.Height + 24, conIcono.Height, 0);
    }

    [Fact]
    public void Measure_ImagenYTexto_LaImagenVaEncimaDelTexto()
    {
        var texto = NodeRenderer.Measure("Texto", Base, NodeSize.Auto);
        var conImagen = NodeRenderer.Measure("Texto", Base, NodeSize.Auto, new NodeMedia(Imagen(150, 50), null));

        Assert.Equal(166, conImagen.Width);
        Assert.Equal(texto.Height + 54, conImagen.Height, 0);
    }

    [Fact]
    public void ImageBounds_ImagenCentradaArribaDentroDelNodo()
    {
        var media = new NodeMedia(Imagen(150, 50), null);
        var tamano = NodeRenderer.Measure("Texto", Base, NodeSize.Auto, media);
        var nodo = new System.Windows.Rect(100, 200, tamano.Width, tamano.Height);

        var imagen = NodeRenderer.ImageBounds(nodo, "Texto", Base, NodeSize.Auto, media);

        Assert.NotNull(imagen);
        Assert.Equal(108, imagen.Value.X, 6);
        Assert.Equal(208, imagen.Value.Y, 0);
        Assert.Equal(150, imagen.Value.Width, 6);
        Assert.Equal(50, imagen.Value.Height, 6);
        Assert.Null(NodeRenderer.ImageBounds(nodo, "Texto", Base, NodeSize.Auto, default));
    }
}
