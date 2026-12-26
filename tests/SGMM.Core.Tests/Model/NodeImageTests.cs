using SGMM.Core.Geometry;
using SGMM.Core.Model;

namespace SGMM.Core.Tests.Model;

/// <summary>Imagen de un nodo: tamaño inicial, proporción y límites.</summary>
public class NodeImageTests
{
    private static readonly Size2D Apaisada = new(800, 400);

    [Fact]
    public void Constructor_NombreVacio_Lanza()
    {
        Assert.Throws<ArgumentException>(() => new NodeImage(" ", Apaisada, Apaisada));
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(10, 0)]
    [InlineData(double.PositiveInfinity, 10)]
    public void Constructor_TamanoNoValido_Lanza(double ancho, double alto)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new NodeImage("images/a.png", new Size2D(ancho, alto), Apaisada));
        Assert.Throws<ArgumentOutOfRangeException>(() => new NodeImage("images/a.png", Apaisada, new Size2D(ancho, alto)));
    }

    [Fact]
    public void Create_ImagenGrande_LaReduceManteniendoLaProporcion()
    {
        var imagen = NodeImage.Create("images/a.png", Apaisada, 300);

        Assert.Equal(new Size2D(300, 150), imagen.Size);
        Assert.Equal(Apaisada, imagen.NaturalSize);
    }

    [Fact]
    public void Create_ImagenPequena_ConservaSuTamano()
    {
        var imagen = NodeImage.Create("images/a.png", new Size2D(64, 32), 300);

        Assert.Equal(new Size2D(64, 32), imagen.Size);
    }

    [Fact]
    public void WithWidth_CualquierAncho_MantieneLaProporcionOriginal()
    {
        var imagen = NodeImage.Create("images/a.png", Apaisada, 300).WithWidth(123);

        Assert.Equal(123, imagen.Size.Width, 9);
        Assert.Equal(61.5, imagen.Size.Height, 9);
    }

    [Fact]
    public void WithWidth_AnchoDemasiadoPequeno_LoAcotaParaQueElAltoNoBajeDelMinimo()
    {
        var imagen = NodeImage.Create("images/a.png", Apaisada, 300).WithWidth(1);

        Assert.Equal(NodeImage.MinSide, imagen.Size.Height, 9);
        Assert.Equal(2 * NodeImage.MinSide, imagen.Size.Width, 9);
    }

    [Fact]
    public void WithWidth_AnchoDemasiadoGrande_LoAcotaAlMaximo()
    {
        var imagen = NodeImage.Create("images/a.png", Apaisada, 300).WithWidth(1e9);

        Assert.Equal(NodeImage.MaxSide, imagen.Size.Width, 9);
    }

    [Fact]
    public void WithWidth_NoEsUnNumero_ConservaElTamano()
    {
        var imagen = NodeImage.Create("images/a.png", Apaisada, 300);

        Assert.Equal(imagen, imagen.WithWidth(double.NaN));
    }

    [Fact]
    public void WithNaturalSize_ImagenReducida_VuelveAlTamanoOriginal()
    {
        var imagen = NodeImage.Create("images/a.png", Apaisada, 300).WithNaturalSize();

        Assert.Equal(Apaisada, imagen.Size);
    }

    [Fact]
    public void WithAsset_OtraImagen_ConservaElAnchoYTomaLaNuevaProporcion()
    {
        var imagen = NodeImage.Create("images/a.png", Apaisada, 300).WithAsset("images/b.png", new Size2D(100, 100));

        Assert.Equal("images/b.png", imagen.AssetName);
        Assert.Equal(new Size2D(300, 300), imagen.Size);
    }

    [Fact]
    public void Igualdad_MismosDatos_SonIguales()
    {
        Assert.Equal(new NodeImage("images/a.png", Apaisada, Apaisada), new NodeImage("images/a.png", Apaisada, Apaisada));
    }
}

/// <summary>Referencia a un icono: clave, biblioteca y tamaño.</summary>
public class IconRefTests
{
    [Fact]
    public void MakeKey_BibliotecaYNombre_LosUneConDosPuntos()
    {
        Assert.Equal("tabler:home", IconRef.MakeKey("tabler", "home"));
    }

    [Fact]
    public void MakeKey_BibliotecaConDosPuntos_Lanza()
    {
        Assert.Throws<ArgumentException>(() => IconRef.MakeKey("a:b", "home"));
    }

    [Fact]
    public void LibraryYName_ClaveCompleta_LaSeparan()
    {
        var icono = new IconRef("tabler:arrow-right");

        Assert.Equal("tabler", icono.Library);
        Assert.Equal("arrow-right", icono.Name);
    }

    [Fact]
    public void LibraryYName_ClaveSinBiblioteca_DejanLaBibliotecaVacia()
    {
        var icono = new IconRef("prioridad.alta");

        Assert.Equal(string.Empty, icono.Library);
        Assert.Equal("prioridad.alta", icono.Name);
    }

    [Theory]
    [InlineData(1, IconRef.MinSize)]
    [InlineData(10000, IconRef.MaxSize)]
    [InlineData(double.NaN, IconRef.DefaultSize)]
    [InlineData(32, 32)]
    public void ClampedSize_CualquierValor_LoAcota(double tamano, double esperado)
    {
        Assert.Equal(esperado, new IconRef("tabler:home") { Size = tamano }.ClampedSize);
    }

    [Fact]
    public void ValoresPredeterminados_IconoNuevo_SinColorTamanoVeinteYALaIzquierda()
    {
        var icono = new IconRef("tabler:home");

        Assert.Null(icono.Color);
        Assert.Equal(IconRef.DefaultSize, icono.Size);
        Assert.Equal(IconPlacement.Left, icono.Placement);
    }
}
