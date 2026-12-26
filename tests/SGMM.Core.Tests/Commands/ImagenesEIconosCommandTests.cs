using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Styles;
using SGMM.Core.Tests.Model;

namespace SGMM.Core.Tests.Commands;

/// <summary>Comandos de imágenes e iconos de los nodos.</summary>
public class ImagenesEIconosCommandTests
{
    private static readonly NodeImage Foto = NodeImage.Create("images/foto.png", new Size2D(400, 200), 200);
    private static readonly NodeImage Plano = NodeImage.Create("images/plano.svg", new Size2D(100, 100), 200);
    private static readonly IconRef Casa = new("tabler:home");
    private static readonly IconRef Bandera = new("tabler:flag") { Color = new ColorRgba(200, 0, 0), Size = 32, Placement = IconPlacement.Top };

    private readonly ArbolDePrueba _arbol = new();
    private readonly UndoRedoStack _historial = new();

    private void ComprobarUndoRedo(IUndoableCommand comando)
    {
        var antes = EstadoDelMapa.De(_arbol.Mapa);
        _historial.Execute(comando);
        var despues = EstadoDelMapa.De(_arbol.Mapa);
        Assert.NotEqual(antes, despues);

        _historial.Undo();
        Assert.Equal(antes, EstadoDelMapa.De(_arbol.Mapa));
        _historial.Redo();
        Assert.Equal(despues, EstadoDelMapa.De(_arbol.Mapa));
        _historial.Undo();
        Assert.Equal(antes, EstadoDelMapa.De(_arbol.Mapa));
    }

    // ───────────────────────────── Imágenes ─────────────────────────────

    [Fact]
    public void SetNodeImage_Execute_PoneLaImagenEnTodosLosNodos()
    {
        _historial.Execute(new SetNodeImageCommand(_arbol.Mapa, [_arbol.A.Id, _arbol.B.Id], _ => Foto, "Insertar imagen"));

        Assert.Equal(Foto, _arbol.A.Image);
        Assert.Equal(Foto, _arbol.B.Image);
        Assert.Equal("Insertar imagen", _historial.UndoDescription);
    }

    [Fact]
    public void SetNodeImage_UndoRedo_VuelveExactamenteAlEstadoAnterior()
    {
        _arbol.A.Image = Plano;

        ComprobarUndoRedo(new SetNodeImageCommand(_arbol.Mapa, [_arbol.A.Id, _arbol.B.Id, _arbol.A1.Id], _ => Foto, "Cambiar la imagen"));
    }

    [Fact]
    public void SetNodeImage_Redimensionar_ConservaLaImagenYLaProporcionDeCadaNodo()
    {
        _arbol.A.Image = Foto;
        _arbol.B.Image = Plano;

        _historial.Execute(new SetNodeImageCommand(_arbol.Mapa, [_arbol.A.Id, _arbol.B.Id], i => i?.WithWidth(50), "Cambiar el tamaño de la imagen"));

        Assert.Equal(new NodeImage("images/foto.png", new Size2D(400, 200), new Size2D(50, 25)), _arbol.A.Image);
        Assert.Equal(new NodeImage("images/plano.svg", new Size2D(100, 100), new Size2D(50, 50)), _arbol.B.Image);
    }

    [Fact]
    public void SetNodeImage_Quitar_DejaElNodoSinImagenYDeshacerLaRecupera()
    {
        _arbol.A.Image = Foto;

        ComprobarUndoRedo(new SetNodeImageCommand(_arbol.Mapa, [_arbol.A.Id], _ => null, "Quitar la imagen"));
    }

    [Fact]
    public void SetNodeImage_NingunNodoCambia_Lanza()
    {
        _arbol.A.Image = Foto;

        Assert.Throws<ArgumentException>(() => new SetNodeImageCommand(_arbol.Mapa, [_arbol.A.Id, _arbol.B.Id], i => i, "Nada"));
    }

    [Fact]
    public void SetNodeImage_SoloCambiaUno_ElComandoSoloIncluyeEse()
    {
        _arbol.A.Image = Foto;

        var comando = new SetNodeImageCommand(_arbol.Mapa, [_arbol.A.Id, _arbol.B.Id], _ => Foto, "Insertar imagen");

        Assert.Equal([_arbol.B.Id], comando.NodeIds);
    }

    [Fact]
    public void SetNodeImage_WouldChange_IndicaSiAlgunNodoCambiaria()
    {
        _arbol.A.Image = Foto;

        Assert.False(SetNodeImageCommand.WouldChange(_arbol.Mapa, [_arbol.A.Id], _ => Foto));
        Assert.True(SetNodeImageCommand.WouldChange(_arbol.Mapa, [_arbol.A.Id, _arbol.B.Id], _ => Foto));
        Assert.False(SetNodeImageCommand.WouldChange(_arbol.Mapa, [Guid.NewGuid()], _ => Foto));
    }

    [Fact]
    public void SetNodeImage_NodoQueNoExiste_Lanza()
    {
        Assert.Throws<KeyNotFoundException>(() => new SetNodeImageCommand(_arbol.Mapa, [Guid.NewGuid()], _ => Foto, "Insertar imagen"));
    }

    // ───────────────────────────── Iconos ─────────────────────────────

    [Fact]
    public void SetNodeIcon_Execute_PoneElIconoEnTodosLosNodos()
    {
        _historial.Execute(new SetNodeIconCommand(_arbol.Mapa, [_arbol.A.Id, _arbol.A2.Id], _ => Casa, "Asociar icono"));

        Assert.Equal(Casa, _arbol.A.Icon);
        Assert.Equal(Casa, _arbol.A2.Icon);
    }

    [Fact]
    public void SetNodeIcon_UndoRedo_VuelveExactamenteAlEstadoAnterior()
    {
        _arbol.B.Icon = Bandera;

        ComprobarUndoRedo(new SetNodeIconCommand(_arbol.Mapa, [_arbol.A.Id, _arbol.B.Id], _ => Casa, "Asociar icono"));
    }

    [Fact]
    public void SetNodeIcon_CambiarElColor_ConservaElDibujoElTamanoYElLugarDeCadaUno()
    {
        var rojo = new ColorRgba(255, 0, 0);
        _arbol.A.Icon = Casa;
        _arbol.B.Icon = Bandera;

        _historial.Execute(new SetNodeIconCommand(_arbol.Mapa, [_arbol.A.Id, _arbol.B.Id], i => i is null ? null : i with { Color = rojo }, "Color del icono"));

        Assert.Equal(Casa with { Color = rojo }, _arbol.A.Icon);
        Assert.Equal(Bandera with { Color = rojo }, _arbol.B.Icon);
    }

    [Fact]
    public void SetNodeIcon_CambiarElColorDeNodosSinIcono_NoLosToca()
    {
        _arbol.A.Icon = Casa;

        var comando = new SetNodeIconCommand(_arbol.Mapa, [_arbol.A.Id, _arbol.B.Id], i => i is null ? null : i with { Size = 40 }, "Tamaño del icono");

        Assert.Equal([_arbol.A.Id], comando.NodeIds);
    }

    [Fact]
    public void SetNodeIcon_Quitar_UndoRedoVuelveAlEstadoAnterior()
    {
        _arbol.A.Icon = Bandera;

        ComprobarUndoRedo(new SetNodeIconCommand(_arbol.Mapa, [_arbol.A.Id], _ => null, "Quitar el icono"));
    }

    [Fact]
    public void SetNodeIcon_NingunNodoCambia_Lanza()
    {
        Assert.Throws<ArgumentException>(() => new SetNodeIconCommand(_arbol.Mapa, [_arbol.A.Id], _ => null, "Nada"));
    }

    [Fact]
    public void SetNodeIcon_WouldChange_IndicaSiAlgunNodoCambiaria()
    {
        _arbol.A.Icon = Casa;

        Assert.False(SetNodeIconCommand.WouldChange(_arbol.Mapa, [_arbol.A.Id], _ => Casa));
        Assert.True(SetNodeIconCommand.WouldChange(_arbol.Mapa, [_arbol.A.Id], _ => Bandera));
    }

    // ───────────────────────── Nodos de imagen o icono ─────────────────────────

    [Fact]
    public void AddChildNode_ConImagen_CreaUnNodoDeTextoSimpleConLaImagen()
    {
        var comando = new AddChildNodeCommand(_arbol.Mapa, _arbol.A.Id, string.Empty, new Point2D(10, 20), kind: NodeKind.PlainText) { Image = Foto };

        _historial.Execute(comando);

        var nodo = comando.CreatedNode!;
        Assert.Equal(Foto, nodo.Image);
        Assert.Equal(NodeKind.PlainText, nodo.Kind);
        Assert.Equal(BuiltInStyleIds.PlainTextNode, nodo.NodeTypeId);
        Assert.Equal(string.Empty, nodo.Text);
        Assert.Equal("Insertar imagen", comando.Description);
    }

    [Fact]
    public void AddChildNode_ConImagen_UndoRedoVuelveAlEstadoAnteriorConElMismoNodo()
    {
        var comando = new AddChildNodeCommand(_arbol.Mapa, _arbol.A.Id, string.Empty, new Point2D(10, 20), kind: NodeKind.PlainText) { Image = Foto };

        ComprobarUndoRedo(comando);
        _historial.Redo();

        Assert.Equal(Foto, _arbol.Mapa.GetNode(comando.CreatedNode!.Id).Image);
    }

    [Fact]
    public void AddChildNode_ConIconoYSinTexto_DescribeInsertarIcono()
    {
        var comando = new AddChildNodeCommand(_arbol.Mapa, _arbol.A.Id, string.Empty, default, kind: NodeKind.PlainText) { Icon = Bandera };

        _historial.Execute(comando);

        Assert.Equal(Bandera, comando.CreatedNode!.Icon);
        Assert.Equal("Insertar icono", comando.Description);
    }

    [Fact]
    public void AddChildNode_ConIconoYTexto_DescribeInsertarNodo()
    {
        var comando = new AddChildNodeCommand(_arbol.Mapa, _arbol.A.Id, "Texto", default) { Icon = Bandera };

        Assert.Equal("Insertar nodo", comando.Description);
    }

    [Fact]
    public void AddFloatingNode_ConIcono_CreaUnIconoLibreYDeshacerLoQuita()
    {
        var comando = new AddFloatingNodeCommand(_arbol.Mapa, string.Empty, new Point2D(500, 500)) { Icon = Bandera };

        ComprobarUndoRedo(comando);
        _historial.Redo();

        var nodo = comando.CreatedNode!;
        Assert.True(nodo.IsFloating);
        Assert.Equal(Bandera, nodo.Icon);
        Assert.Equal("Insertar icono", comando.Description);
    }

    [Fact]
    public void AddFloatingNode_ConImagen_CreaUnaImagenLibre()
    {
        var comando = new AddFloatingNodeCommand(_arbol.Mapa, string.Empty, new Point2D(500, 500)) { Image = Foto };

        _historial.Execute(comando);

        Assert.Equal(Foto, comando.CreatedNode!.Image);
        Assert.Contains(comando.CreatedNode, _arbol.Mapa.FloatingNodes);
        Assert.Equal("Insertar imagen", comando.Description);
    }

    // ───────────────────────── Otras operaciones ─────────────────────────

    [Fact]
    public void Duplicate_NodoConImagenEIcono_LaCopiaLosConserva()
    {
        _arbol.A1.Image = Foto;
        _arbol.A1.Icon = Bandera;

        var duplicar = new DuplicateNodesCommand(_arbol.Mapa, [_arbol.A1.Id], _ => (0, 100));
        _historial.Execute(duplicar);

        Assert.Equal(Foto, duplicar.Copies[0].Image);
        Assert.Equal(Bandera, duplicar.Copies[0].Icon);
    }

    [Fact]
    public void Snapshot_NodoConImagenEIcono_RestaurarLosConserva()
    {
        _arbol.A1.Image = Foto;
        _arbol.A1.Icon = Bandera;

        var restaurado = MindMap.Restore(_arbol.Mapa.ToSnapshot());

        Assert.Equal(Foto, restaurado.GetNode(_arbol.A1.Id).Image);
        Assert.Equal(Bandera, restaurado.GetNode(_arbol.A1.Id).Icon);
        Assert.Equal(EstadoDelMapa.De(_arbol.Mapa), EstadoDelMapa.De(restaurado));
    }
}
