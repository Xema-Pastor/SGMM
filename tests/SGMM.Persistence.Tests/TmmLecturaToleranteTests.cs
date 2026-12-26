using SGMM.Core.Styles;
using static SGMM.Persistence.Tests.MapasDePrueba;

namespace SGMM.Persistence.Tests;

public class TmmLecturaToleranteTests
{
    private static TmmLoadResult AbrirConMapa(Func<string, string> cambio) =>
        Abrir(Transformar(Guardar(Completo()), TmmFormat.MapEntry, cambio));

    [Fact]
    public void Read_AtributoYElementoDesconocidos_AvisaYConservaElResto()
    {
        var original = Completo();
        var paquete = Transformar(Guardar(original), TmmFormat.MapEntry, xml => xml
            .Replace("<text>Nieto</text>", "<text>Nieto</text><futuro valor=\"1\" />", StringComparison.Ordinal)
            .Replace("kind=\"plainText\" type=\"nodo.texto\" x=\"-250\"", "kind=\"plainText\" prioridad=\"alta\" type=\"nodo.texto\" x=\"-250\"", StringComparison.Ordinal));

        var resultado = Abrir(paquete);

        Assert.Equal(2, resultado.Warnings.Count);
        Assert.All(resultado.Warnings, a => Assert.Equal(TmmFormat.MapEntry, a.Part));
        Assert.Contains(resultado.Warnings, a => a.Message.Contains("<futuro>", StringComparison.Ordinal));
        Assert.Contains(resultado.Warnings, a => a.Message.Contains("«prioridad»", StringComparison.Ordinal));
        Assert.Equal(Describir(original), Describir(resultado.Document.Map));
    }

    [Fact]
    public void Read_ElementoDeOtroEspacioDeNombres_AvisaYLoIgnora()
    {
        var resultado = AbrirConMapa(xml => xml.Replace("<title>", "<x:extra xmlns:x=\"urn:otro\" /><title>", StringComparison.Ordinal));

        var aviso = Assert.Single(resultado.Warnings);
        Assert.Contains("<extra>", aviso.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Read_ValorNoValido_AvisaYUsaElPredeterminado()
    {
        var paquete = Transformar(Guardar(Completo()), TmmFormat.StylesEntry, xml => xml
            .Replace("background=\"#FAFAF0FF\"", "background=\"amarillo\"", StringComparison.Ordinal)
            .Replace("routing=\"straight\"", "routing=\"zigzag\"", StringComparison.Ordinal));

        var resultado = Abrir(paquete);

        Assert.Equal(2, resultado.Warnings.Count);
        Assert.All(resultado.Warnings, a => Assert.Equal(TmmFormat.StylesEntry, a.Part));
        var mapa = resultado.Document.Map;
        Assert.Equal(new GeneralSettings().Background, mapa.Settings.Background);
        Assert.Equal(new ConnectorType { Id = "x", Name = "x" }.Routing, mapa.Palette.FindConnectorType("conector.critico")!.Routing);
        Assert.Equal(3, mapa.Palette.FindConnectorType("conector.critico")!.Thickness);
    }

    [Fact]
    public void Read_ColorSinOpacidad_LoAceptaComoOpaco()
    {
        var paquete = Transformar(Guardar(Completo()), TmmFormat.StylesEntry, xml => xml.Replace("background=\"#FAFAF0FF\"", "background=\"#fafaf0\"", StringComparison.Ordinal));

        var resultado = Abrir(paquete);

        Assert.Empty(resultado.Warnings);
        Assert.Equal(new ColorRgba(250, 250, 240), resultado.Document.Map.Settings.Background);
    }

    [Fact]
    public void Read_ConexionANodoInexistente_AvisaYLaDescarta()
    {
        var original = Completo();
        var conexion = original.Connectors.First(c => !c.IsHierarchical);
        var paquete = Transformar(Guardar(original), TmmFormat.MapEntry, xml => xml.Replace(
            $"source=\"{conexion.SourceId}\" target=\"{conexion.TargetId}\"",
            $"source=\"{conexion.SourceId}\" target=\"{Guid.NewGuid()}\"",
            StringComparison.Ordinal));

        var resultado = Abrir(paquete);

        Assert.Single(resultado.Warnings);
        Assert.Null(resultado.Document.Map.FindConnector(conexion.Id));
        Assert.Equal(original.Nodes.Count, resultado.Document.Map.Nodes.Count);
    }

    [Fact]
    public void Read_EstiloDeNodoQueNoEstaEnLaPaleta_AvisaYAsignaElIntegrado()
    {
        var resultado = AbrirConMapa(xml => xml.Replace("type=\"nodo.aviso\"", "type=\"nodo.borrado\"", StringComparison.Ordinal));

        var aviso = Assert.Single(resultado.Warnings);
        Assert.Contains("nodo.borrado", aviso.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(resultado.Document.Map.Nodes, n => n.NodeTypeId == "nodo.borrado");
    }

    [Fact]
    public void Read_SinPaletaDeEstilos_AvisaYUsaLaPredeterminada()
    {
        var original = Minimo();
        var paquete = ConEntrada(Guardar(original), TmmFormat.StylesEntry, (byte[]?)null);

        var resultado = Abrir(paquete);

        Assert.Contains(resultado.Warnings, a => a.Part == TmmFormat.StylesEntry);
        Assert.Equal(original.Palette.NodeTypes, resultado.Document.Map.Palette.NodeTypes);
        Assert.Equal(original.Root.Text, resultado.Document.Map.Root.Text);
    }

    [Fact]
    public void Read_NodosFueraDelCentral_AvisaYLosCuelgaDelCentral()
    {
        var resultado = AbrirConMapa(xml => xml.Replace(
            "<connectors>",
            $"<node id=\"{Guid.NewGuid()}\" kind=\"standard\" type=\"nodo.estandar\" x=\"0\" y=\"0\"><text>Suelto</text></node><connectors>",
            StringComparison.Ordinal));

        var mapa = resultado.Document.Map;
        var suelto = mapa.Nodes.Single(n => n.Text == "Suelto");
        Assert.Equal(mapa.Root.Id, suelto.ParentId);
        Assert.Equal(suelto, mapa.GetChildren(mapa.Root.Id)[^1]);
        Assert.Equal(2, resultado.Warnings.Count); // nodo fuera del central + rama creada
    }

    [Fact]
    public void Read_NodoSinIdentificador_AvisaYLeAsignaUnoNuevo()
    {
        var original = Completo();
        var nieto = original.Nodes.Single(n => n.Text == "Nieto");
        var paquete = Transformar(Guardar(original), TmmFormat.MapEntry, xml => xml.Replace($"<node id=\"{nieto.Id}\"", "<node", StringComparison.Ordinal));

        var resultado = Abrir(paquete);

        var mapa = resultado.Document.Map;
        Assert.NotEqual(nieto.Id, mapa.Nodes.Single(n => n.Text == "Nieto").Id);
        Assert.NotEmpty(resultado.Warnings);
        Assert.Equal(original.Nodes.Count, mapa.Nodes.Count);
    }

    [Fact]
    public void Read_EntradaDesconocidaEnElPaquete_AvisaYLaIgnora()
    {
        var paquete = ConEntrada(Guardar(Minimo()), "thumbnails/preview.png", Png1x1);

        var resultado = Abrir(paquete);

        var aviso = Assert.Single(resultado.Warnings);
        Assert.Equal("thumbnails/preview.png", aviso.Part);
        Assert.Empty(resultado.Document.Assets);
    }

    [Fact]
    public void Read_EnlaceConClaseDesconocida_AvisaYLoDescarta()
    {
        var original = Completo();
        var hijo = original.Nodes.Single(n => n.Links.Count == 4);
        var resultado = AbrirConMapa(xml => xml.Replace("kind=\"map\"", "kind=\"ftp\"", StringComparison.Ordinal));

        Assert.Single(resultado.Warnings);
        Assert.Equal(3, resultado.Document.Map.Nodes.Single(n => n.Text == hijo.Text).Links.Count);
    }

    [Fact]
    public void Read_TamanoFijoIncompleto_AvisaYUsaTamanoAutomatico()
    {
        var resultado = AbrirConMapa(xml => xml.Replace("width=\"120.5\" ", string.Empty, StringComparison.Ordinal));

        Assert.Single(resultado.Warnings);
        Assert.All(resultado.Document.Map.Nodes, n => Assert.True(n.Size.IsAuto));
    }

    [Fact]
    public void Read_FormaConIdentificadorNoValido_AvisaYUsaLaPredeterminada()
    {
        var paquete = Transformar(Guardar(Completo()), TmmFormat.StylesEntry, xml => xml
            .Replace("shape=\"flujo.decision\"", "shape=\"forma con espacios\"", StringComparison.Ordinal));

        var resultado = Abrir(paquete);

        var aviso = Assert.Single(resultado.Warnings);
        Assert.Contains("«shape»", aviso.Message, StringComparison.Ordinal);
        Assert.Equal(ShapeIds.RoundedRectangle, resultado.Document.Map.Palette.FindNodeType("nodo.biblioteca")!.Shape);
    }

    [Fact]
    public void Read_FormaDesconocidaConIdentificadorValido_SeConservaSinAvisos()
    {
        var resultado = Abrir(Guardar(Completo()));

        Assert.Empty(resultado.Warnings);
        Assert.Equal("flujo.decision", resultado.Document.Map.Palette.FindNodeType("nodo.biblioteca")!.Shape);
    }
}