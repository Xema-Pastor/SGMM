using SGMM.Core.Geometry;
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
    private const string Ejemplo11 = "ejemplo-formato-1.1.tmm";
    private const string Ejemplo12 = "ejemplo-formato-1.2.tmm";
    private const string Ejemplo13 = "ejemplo-formato-1.3.tmm";
    private const string Ejemplo14 = "ejemplo-formato-1.4.tmm";
    private const string Ejemplo15 = "ejemplo-formato-1.5.tmm";

    private static readonly Guid HojaA1 = Guid.Parse("11111111-1111-1111-1111-000000000030");
    private static readonly Guid RamaA = Guid.Parse("11111111-1111-1111-1111-000000000020");
    private static readonly Guid Relacion = Guid.Parse("11111111-1111-1111-1111-000000000050");
    private static readonly Guid ConexionPropia = Guid.Parse("11111111-1111-1111-1111-000000000060");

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
    public void ReadWrite_Archivo10_SeGuardaEnLaVersionActualYSeVuelveAAbrirIgual()
    {
        var mapa = Abrir(Leer(Ejemplo10)).Document.Map;

        var paquete = Guardar(mapa);
        var resultado = Abrir(paquete);

        Assert.Empty(resultado.Warnings);
        Assert.Equal(TmmFormat.CurrentVersion, resultado.FileVersion);
        Assert.Contains($"<format version=\"{TmmFormat.CurrentVersion}\" />", LeerEntrada(paquete, TmmFormat.ManifestEntry), StringComparison.Ordinal);
        Assert.Equal(Describir(mapa), Describir(resultado.Document.Map));
    }

    [Fact]
    public void Read_Archivo10_TiposDeConectorIntegrados_PasanALosPredeterminadosDe12()
    {
        var mapa = Abrir(Leer(Ejemplo10)).Document.Map;

        Assert.Equal(StylePalette.DefaultConnectorTypes, mapa.Palette.ConnectorTypes);
    }

    // ───────────────────────────── Formato 1.1 ─────────────────────────────

    [Fact]
    public void Read_Archivo11_SeAbreSinAvisosConTodosSusElementos()
    {
        var resultado = Abrir(Leer(Ejemplo11));

        Assert.Empty(resultado.Warnings);
        Assert.Equal(new FormatVersion(1, 1), resultado.FileVersion);
        var mapa = resultado.Document.Map;
        Assert.Equal(4, mapa.Nodes.Count);
        Assert.Equal(2, mapa.Connectors.Count(c => !c.IsHierarchical));
        Assert.Equal(StylePalette.DefaultNodeTypes, mapa.Palette.NodeTypes);
    }

    [Fact]
    public void Read_Archivo11_TiposDeConectorIntegradosSinCambios_PasanALosPredeterminadosDe12()
    {
        var tipos = Abrir(Leer(Ejemplo11)).Document.Map.Palette.ConnectorTypes;

        Assert.Equal(StylePalette.DefaultConnectorTypes, tipos.Take(2));
        Assert.Equal("Jerárquico", tipos[0].Name);
    }

    [Fact]
    public void Read_Archivo11_TipoPropio_SeConservaConLaFlechaCerradaYValoresNuevosPorDefecto()
    {
        var propio = Abrir(Leer(Ejemplo11)).Document.Map.Palette.FindConnectorType("conector.propio")!;

        var porDefecto = new ConnectorType { Id = "conector.propio", Name = "Propio" };
        Assert.Equal(
            porDefecto with
            {
                Color = new ColorRgba(200, 30, 30),
                Thickness = 3,
                LineStyle = LineStyle.Dotted,
                Routing = ConnectorRouting.Orthogonal,
                StartCap = LineCap.Circle,
                EndCap = LineCap.ClosedArrow,
            },
            propio);
    }

    [Fact]
    public void Read_Archivo11_FlechaEnEstilosLocales_PasaAFlechaCerrada()
    {
        var mapa = Abrir(Leer(Ejemplo11)).Document.Map;

        var rama = mapa.FindHierarchicalConnector(HojaA1)!;
        Assert.Equal(new ConnectorStyleOverride { EndCap = LineCap.ClosedArrow, Color = new ColorRgba(0, 128, 0) }, rama.StyleOverride);
        Assert.Equal(new ConnectorStyleOverride { StartCap = LineCap.None, Thickness = 2 }, mapa.FindConnector(ConexionPropia)!.StyleOverride);
    }

    [Fact]
    public void Read_Archivo11_ConservaEtiquetasYPuntosDeControl()
    {
        var mapa = Abrir(Leer(Ejemplo11)).Document.Map;

        var relacion = mapa.FindConnector(Relacion)!;
        Assert.Equal("relación", relacion.Label);
        Assert.Equal([new Point2D(500, 0), new Point2D(400, 120)], relacion.ControlPoints);
        Assert.Equal("etiqueta de rama", mapa.FindHierarchicalConnector(RamaA)!.Label);
    }

    [Fact]
    public void Read_Archivo11_TipoIntegradoCambiadoAMano_SeConserva()
    {
        var paquete = Transformar(Leer(Ejemplo11), TmmFormat.StylesEntry, xml => xml
            .Replace("name=\"Relación\" color=\"#000000FF\"", "name=\"Depende de\" color=\"#112233FF\"", StringComparison.Ordinal));

        var resultado = Abrir(paquete);

        Assert.Empty(resultado.Warnings);
        var libre = resultado.Document.Map.Palette.FindConnectorType(BuiltInStyleIds.FreeConnector)!;
        Assert.Equal("Depende de", libre.Name);
        Assert.Equal(new ColorRgba(0x11, 0x22, 0x33), libre.Color);
        Assert.Equal(LineCap.ClosedArrow, libre.EndCap);
        Assert.Equal(LineStyle.Dashed, libre.LineStyle);
        Assert.Equal(StylePalette.DefaultConnectorTypes[0], resultado.Document.Map.Palette.ConnectorTypes[0]);
    }

    [Fact]
    public void ReadWrite_Archivo11_SeGuardaEnLaVersionActualYSeVuelveAAbrirIgual()
    {
        var mapa = Abrir(Leer(Ejemplo11)).Document.Map;

        var paquete = Guardar(mapa);
        var resultado = Abrir(paquete);

        Assert.Empty(resultado.Warnings);
        Assert.Equal(TmmFormat.CurrentVersion, resultado.FileVersion);
        Assert.Equal(Describir(mapa), Describir(resultado.Document.Map));
    }

    [Fact]
    public void Read_Archivo12_NodoEnDosGrupos_SeQuedaEnElPrimeroConUnAviso()
    {
        var resultado = Abrir(Leer(Ejemplo12));
        var mapa = resultado.Document.Map;
        var entregables = mapa.Nodes.Single(n => n.Text == "Entregables");

        Assert.Equal(new FormatVersion(1, 2), resultado.FileVersion);
        Assert.Contains("varios grupos", Assert.Single(resultado.Warnings).Message, StringComparison.Ordinal);
        Assert.Equal(5, mapa.Nodes.Count);
        Assert.Equal(2, mapa.Groups.Count);
        Assert.Equal(["Alcance", "Entregables"], mapa.Groups[0].MemberIds.Select(id => mapa.GetNode(id).Text));
        Assert.Equal(["Plazos", "Hitos"], mapa.Groups[1].MemberIds.Select(id => mapa.GetNode(id).Text));
        Assert.Same(mapa.Groups[0], mapa.GetGroupOf(entregables.Id));
    }

    [Fact]
    public void Read_Archivo12_TipoDeGrupoPropio_SeConservaConLosValoresNuevosPorDefecto()
    {
        var mapa = Abrir(Leer(Ejemplo12)).Document.Map;

        var zona = mapa.Palette.FindGroupType("zona");

        Assert.NotNull(zona);
        Assert.Equal(new GroupType { Id = "zona", Name = "Zona", Shape = ShapeIds.Ellipse, Fill = new ColorRgba(255, 240, 200, 100), BorderStyle = LineStyle.Solid, Padding = 20 }, zona);
        Assert.All(mapa.Groups, g => Assert.Equal(string.Empty, g.Title));
        Assert.Empty(mapa.FloatingNodes);
    }

    [Fact]
    public void ReadWrite_Archivo12_SeGuardaEnLaVersionActualYSeVuelveAAbrirIgual()
    {
        var mapa = Abrir(Leer(Ejemplo12)).Document.Map;

        var paquete = Guardar(mapa);
        var resultado = Abrir(paquete);

        Assert.Empty(resultado.Warnings);
        Assert.Equal(TmmFormat.CurrentVersion, resultado.FileVersion);
        Assert.Equal(Describir(mapa), Describir(resultado.Document.Map));
    }

    [Fact]
    public void Read_Archivo13_SeAbreSinAvisosConDisposicionLibreYSinMoverNada()
    {
        var resultado = Abrir(Leer(Ejemplo13));
        var mapa = resultado.Document.Map;

        Assert.Empty(resultado.Warnings);
        Assert.Equal(new FormatVersion(1, 3), resultado.FileVersion);
        Assert.Equal(new LayoutSettings(), mapa.Layout);
        Assert.All(mapa.Nodes, n => Assert.Null(n.BranchLayout));
        Assert.Equal(7, mapa.Nodes.Count);
        Assert.Equal(new Point2D(-260, 0), mapa.Nodes.Single(n => n.Text == "Plazos").Position);
        Assert.True(mapa.Nodes.Single(n => n.Text == "Plazos").IsCollapsed);
        Assert.Equal("Nota", Assert.Single(mapa.FloatingNodes).Text);
        Assert.Equal("Fase 1", Assert.Single(mapa.Groups).Title);
    }

    [Fact]
    public void ReadWrite_Archivo13_SeGuardaEnLaVersionActualYSeVuelveAAbrirIgual()
    {
        var mapa = Abrir(Leer(Ejemplo13)).Document.Map;

        var paquete = Guardar(mapa);
        var resultado = Abrir(paquete);

        Assert.Empty(resultado.Warnings);
        Assert.Equal(TmmFormat.CurrentVersion, resultado.FileVersion);
        Assert.Equal(Describir(mapa), Describir(resultado.Document.Map));
        Assert.Contains("<layout kind=\"free\"", LeerEntrada(paquete, TmmFormat.MapEntry), StringComparison.Ordinal);
    }

    /// <summary>Archivo escrito por SGMM 0.12.0: iconos con solo clave, disposición automática, un nodo libre y un adjunto suelto.</summary>
    [Fact]
    public void Read_Archivo14_SeAbreSinAvisosYSusIconosTomanLosValoresPredeterminados()
    {
        var resultado = Abrir(Leer(Ejemplo14));
        var mapa = resultado.Document.Map;

        Assert.Empty(resultado.Warnings);
        Assert.Equal(new FormatVersion(1, 4), resultado.FileVersion);
        Assert.Equal(5, mapa.Nodes.Count);
        Assert.Equal(LayoutKind.MindMap, mapa.Layout.Kind);
        Assert.Equal(new IconRef("tabler:building"), mapa.Root.Icon);
        var riesgos = mapa.Nodes.Single(n => n.Text == "Riesgos").Icon!;
        Assert.Equal("tabler:alert-triangle", riesgos.Key);
        Assert.Null(riesgos.Color);
        Assert.Equal(IconRef.DefaultSize, riesgos.Size);
        Assert.Equal(IconPlacement.Left, riesgos.Placement);
        Assert.Equal("prioridad.alta", mapa.Nodes.Single(n => n.Text == "Plazos").Icon!.Key);
        Assert.All(mapa.Nodes, n => Assert.Null(n.Image));
        Assert.Equal("Nota", Assert.Single(mapa.FloatingNodes).Text);
        Assert.Equal(["logo.png"], resultado.Document.Assets.Keys);
    }

    [Fact]
    public void ReadWrite_Archivo14_SeGuardaEnLaVersionActualConSusAdjuntosYSeVuelveAAbrirIgual()
    {
        var original = Abrir(Leer(Ejemplo14)).Document;

        var paquete = Guardar(original);
        var resultado = Abrir(paquete);

        Assert.Empty(resultado.Warnings);
        Assert.Equal(TmmFormat.CurrentVersion, resultado.FileVersion);
        Assert.Equal(Describir(original.Map), Describir(resultado.Document.Map));
        Assert.Equal(original.Assets["logo.png"].ToArray(), resultado.Document.Assets["logo.png"].ToArray());
        Assert.Contains("<icon key=\"tabler:building\" />", LeerEntrada(paquete, TmmFormat.MapEntry), StringComparison.Ordinal);
    }

    /// <summary>Archivo escrito por SGMM 0.15.0: imagen incrustada, iconos con color, tamaño y lugar, vínculo, notas y un nodo libre.</summary>
    [Fact]
    public void Read_Archivo15_SeAbreSinAvisosYSinPlantillas()
    {
        var resultado = Abrir(Leer(Ejemplo15));
        var mapa = resultado.Document.Map;

        Assert.Empty(resultado.Warnings);
        Assert.Equal(new FormatVersion(1, 5), resultado.FileVersion);
        Assert.Equal(4, mapa.Nodes.Count);
        Assert.Empty(mapa.NodeTemplates);
        Assert.Equal(IconPlacement.Top, mapa.Root.Icon!.Placement);
        Assert.Equal(24, mapa.Root.Icon.Size);
        var plano = mapa.Nodes.Single(n => n.Text == "Plano");
        Assert.Equal("plano.png", plano.Image!.AssetName);
        Assert.Equal("https://www.typsa.com", Assert.Single(plano.Links).Target);
        Assert.Equal("Revisar con calidad.", mapa.Nodes.Single(n => n.Text == "Riesgos").Notes);
        Assert.Equal("Nota", Assert.Single(mapa.FloatingNodes).Text);
        Assert.Equal(["plano.png"], resultado.Document.Assets.Keys);
    }

    [Fact]
    public void ReadWrite_Archivo15_SeGuardaEnLaVersionActualYSeVuelveAAbrirIgual()
    {
        var original = Abrir(Leer(Ejemplo15)).Document;

        var paquete = Guardar(original);
        var resultado = Abrir(paquete);

        Assert.Empty(resultado.Warnings);
        Assert.Equal(TmmFormat.CurrentVersion, resultado.FileVersion);
        Assert.Equal(Describir(original.Map), Describir(resultado.Document.Map));
        Assert.Equal(original.Assets["plano.png"].ToArray(), resultado.Document.Assets["plano.png"].ToArray());
        Assert.Empty(TmmEsquemaTests.Validar(LeerEntrada(paquete, TmmFormat.MapEntry)));
    }
}
