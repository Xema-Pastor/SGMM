using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Styles;
using SGMM.Core.Tests.Model;

namespace SGMM.Core.Tests.Commands;

/// <summary>
/// Secuencias largas con todos los comandos: deshacer y rehacer encadenados deben pasar por
/// exactamente los mismos estados del mapa.
/// </summary>
public class EncadenadoTests
{
    private readonly ArbolDePrueba _arbol = new();
    private readonly UndoRedoStack _historial = new();

    [Fact]
    public void TodosLosComandos_DeshacerYRehacerPasoAPaso_RecorrenLosMismosEstados()
    {
        var mapa = _arbol.Mapa;
        mapa.AddLink(_arbol.B.Id, LinkRef.ToNode(_arbol.A1a.Id));
        mapa.AddGroup([_arbol.A1.Id, _arbol.B.Id]);
        var estados = new List<string> { EstadoDelMapa.De(mapa) };

        void Paso(IUndoableCommand comando)
        {
            _historial.Execute(comando);
            estados.Add(EstadoDelMapa.De(mapa));
        }

        var crear = new AddChildNodeCommand(mapa, _arbol.B.Id, "Nuevo", new Point2D(200, 50));
        Paso(crear);
        var nuevo = crear.CreatedNode!.Id;
        Paso(new SetNodeTextCommand(mapa, nuevo, "Renombrado"));
        Paso(new AddFreeConnectorCommand(mapa, nuevo, _arbol.A1a.Id));
        Paso(new ReparentNodeCommand(mapa, _arbol.A1.Id, nuevo));
        Paso(MoveNodesCommand.WithDescendants(mapa, [nuevo], 30, -10));
        Paso(new SetNodeKindCommand(mapa, [nuevo, _arbol.A2.Id], NodeKind.PlainText));
        Paso(new SetNodeTextCommand(mapa, _arbol.Central.Id, "Proyecto"));
        var duplicar = new DuplicateNodesCommand(mapa, [_arbol.A.Id], _ => (0, 120));
        Paso(duplicar);
        Paso(new SetCollapsedCommand(mapa, [_arbol.A.Id, duplicar.Copies[0].Id], collapsed: true));
        Paso(new SetLayoutSettingsCommand(mapa, new LayoutSettings { Kind = LayoutKind.MindMap, VerticalSpacing = 40 }));
        Paso(new SetBranchLayoutCommand(mapa, [_arbol.A.Id, nuevo], LayoutKind.OrgChart));
        Paso(new SetNodeStyleOverrideCommand(mapa, [nuevo, _arbol.A2.Id], o => (o ?? new NodeStyleOverride()) with { IsBold = true }, "Negrita"));
        Paso(new SetConnectorStyleOverrideCommand(mapa, [mapa.FindHierarchicalConnector(nuevo)!.Id], o => (o ?? new ConnectorStyleOverride()) with { Thickness = 3 }, "Grosor"));
        Paso(SetNodeStyleOverrideCommand.Clear(mapa, [_arbol.A2.Id]));
        var imagen = NodeImage.Create("images/foto.png", new Size2D(300, 200), 150);
        Paso(new SetNodeImageCommand(mapa, [nuevo, _arbol.A2.Id], _ => imagen, "Imagen"));
        Paso(new SetNodeImageCommand(mapa, [nuevo], i => i?.WithWidth(60), "Tamaño de la imagen"));
        Paso(new SetNodeIconCommand(mapa, [nuevo, _arbol.A1a.Id], _ => new IconRef("tabler:flag") { Size = 24 }, "Icono"));
        Paso(new SetNodeIconCommand(mapa, [nuevo], i => i! with { Placement = IconPlacement.Right }, "Lugar del icono"));
        var icono = new AddFloatingNodeCommand(mapa, string.Empty, new Point2D(400, 400)) { Icon = new IconRef("tabler:star") };
        Paso(icono);
        Paso(new SetNodeLinksCommand(mapa, nuevo, [LinkRef.ToExternal(LinkKind.File, @"..\Informes\"), LinkRef.ToNode(_arbol.A2.Id)], "Vínculo"));
        Paso(new SetNodeLinksCommand(mapa, _arbol.B.Id, [LinkRef.ToExternal(LinkKind.Url, "https://www.typsa.com")], "Cambiar vínculo"));
        Paso(new DeleteNodesCommand(mapa, [_arbol.A1a.Id, _arbol.A2.Id]));
        Paso(new ReparentNodeCommand(mapa, _arbol.B.Id, _arbol.A.Id, index: 0));
        Paso(new DeleteNodesCommand(mapa, [_arbol.B.Id]));

        for (var i = estados.Count - 2; i >= 0; i--)
        {
            _historial.Undo();
            Assert.Equal(estados[i], EstadoDelMapa.De(mapa));
        }

        for (var i = 1; i < estados.Count; i++)
        {
            _historial.Redo();
            Assert.Equal(estados[i], EstadoDelMapa.De(mapa));
        }
    }

    [Fact]
    public void Transaccion_ReconectarYRecolocar_SeDeshaceComoUnPaso()
    {
        var mapa = _arbol.Mapa;
        var antes = EstadoDelMapa.De(mapa);

        using (var transaccion = _historial.BeginTransaction("Reconectar nodo"))
        {
            _historial.Execute(new ReparentNodeCommand(mapa, _arbol.A1.Id, _arbol.B.Id));
            _historial.Execute(MoveNodesCommand.WithDescendants(mapa, [_arbol.A1.Id], 100, 40));
            transaccion.Commit();
        }

        var despues = EstadoDelMapa.De(mapa);
        _historial.Undo();
        Assert.Equal(antes, EstadoDelMapa.De(mapa));
        _historial.Redo();
        Assert.Equal(despues, EstadoDelMapa.De(mapa));
    }

    [Fact]
    public void DeshacerParcialYRamaNueva_ElHistorialSigueSiendoCoherente()
    {
        var mapa = _arbol.Mapa;
        var inicial = EstadoDelMapa.De(mapa);
        _historial.Execute(new DeleteNodesCommand(mapa, [_arbol.A1.Id]));
        _historial.Execute(new AddFreeConnectorCommand(mapa, _arbol.A2.Id, _arbol.B.Id));
        _historial.Undo();
        _historial.Undo();

        _historial.Execute(new ReparentNodeCommand(mapa, _arbol.A1.Id, _arbol.B.Id));
        _historial.Execute(new DeleteNodesCommand(mapa, [_arbol.B.Id]));
        Assert.False(_historial.CanRedo);

        _historial.Undo();
        _historial.Undo();
        Assert.Equal(inicial, EstadoDelMapa.De(mapa));
    }

    [Fact]
    public void MarcaDeModificado_SigueAlHistorial()
    {
        var mapa = _arbol.Mapa;
        _historial.Execute(new DeleteNodesCommand(mapa, [_arbol.B.Id]));
        _historial.MarkSaved();
        Assert.True(_historial.IsAtSavePoint);

        _historial.Execute(new ReparentNodeCommand(mapa, _arbol.A2.Id, _arbol.A1.Id));
        Assert.False(_historial.IsAtSavePoint);

        _historial.Undo();
        Assert.True(_historial.IsAtSavePoint);

        _historial.Undo();
        Assert.False(_historial.IsAtSavePoint);
    }
}
