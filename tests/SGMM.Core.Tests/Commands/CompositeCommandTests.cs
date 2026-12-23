using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Tests.Model;

namespace SGMM.Core.Tests.Commands;

public class CompositeCommandTests
{
    private readonly ArbolDePrueba _arbol = new();
    private readonly UndoRedoStack _historial = new();

    [Fact]
    public void ExecuteUndoRedo_EsUnSoloPasoYRecuperaCadaEstado()
    {
        var antes = EstadoDelMapa.De(_arbol.Mapa);
        var compuesto = new CompositeCommand("Varios",
        [
            new SetNodeTextCommand(_arbol.Mapa, _arbol.A.Id, "A'"),
            new SetNodeTextCommand(_arbol.Mapa, _arbol.A.Id, "A''"),
            MoveNodesCommand.WithDescendants(_arbol.Mapa, [_arbol.B.Id], 4, 4),
        ]);

        _historial.Execute(compuesto);
        var despues = EstadoDelMapa.De(_arbol.Mapa);
        Assert.Equal("A''", _arbol.A.Text);

        _historial.Undo();
        Assert.Equal(antes, EstadoDelMapa.De(_arbol.Mapa));
        Assert.False(_historial.CanUndo);

        _historial.Redo();
        Assert.Equal(despues, EstadoDelMapa.De(_arbol.Mapa));
    }

    [Fact]
    public void Execute_UnComandoFalla_DeshaceLosAnterioresYRelanza()
    {
        var antes = EstadoDelMapa.De(_arbol.Mapa);
        var compuesto = new CompositeCommand("Falla",
        [
            new SetNodeTextCommand(_arbol.Mapa, _arbol.A.Id, "cambiado"),
            new AddChildNodeCommand(_arbol.Mapa, _arbol.B.Id, "x", Point2D.Origin, index: 7),
        ]);

        Assert.Throws<ArgumentOutOfRangeException>(() => _historial.Execute(compuesto));

        Assert.Equal(antes, EstadoDelMapa.De(_arbol.Mapa));
        Assert.False(_historial.CanUndo);
    }

    [Fact]
    public void Constructor_ConNulos_LanzaExcepcion()
    {
        Assert.Throws<ArgumentException>(() => new CompositeCommand("x", [null!]));
    }

    [Fact]
    public void Description_EsLaIndicada()
    {
        Assert.Equal("Pegar", new CompositeCommand("Pegar", []).Description);
    }
}
