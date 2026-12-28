using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Tests.Model;

namespace SGMM.Core.Tests.Commands;

public class UndoRedoStackTests
{
    private readonly ArbolDePrueba _arbol = new();
    private readonly UndoRedoStack _historial = new();

    private SetNodeTextCommand Texto(string texto) => new(_arbol.Mapa, _arbol.B.Id, texto);

    [Fact]
    public void Nuevo_NoTieneNadaQueDeshacerNiRehacerYEstaGuardado()
    {
        Assert.False(_historial.CanUndo);
        Assert.False(_historial.CanRedo);
        Assert.Null(_historial.UndoDescription);
        Assert.Null(_historial.RedoDescription);
        Assert.True(_historial.IsAtSavePoint);
    }

    [Fact]
    public void Execute_ApilaElComandoYDejaDeEstarGuardado()
    {
        _historial.Execute(Texto("x"));

        Assert.True(_historial.CanUndo);
        Assert.Equal("Editar texto", _historial.UndoDescription);
        Assert.False(_historial.IsAtSavePoint);
    }

    [Fact]
    public void Undo_HastaElPuntoDeGuardado_VuelveAEstarGuardado()
    {
        _historial.Execute(Texto("x"));
        _historial.MarkSaved();
        _historial.Execute(Texto("y"));

        _historial.Undo();

        Assert.True(_historial.IsAtSavePoint);
    }

    [Fact]
    public void MarkUnsaved_HistorialVacio_DejaDeEstarGuardado()
    {
        var avisos = 0;
        _historial.Changed += (_, _) => avisos++;

        _historial.MarkUnsaved();

        Assert.False(_historial.IsAtSavePoint);
        Assert.Equal(1, avisos);
    }

    [Fact]
    public void MarkUnsaved_DeshacerYRehacer_NoVuelveAEstarGuardado()
    {
        _historial.MarkUnsaved();
        _historial.Execute(Texto("x"));

        _historial.Undo();
        Assert.False(_historial.IsAtSavePoint);

        _historial.Redo();
        Assert.False(_historial.IsAtSavePoint);
    }

    [Fact]
    public void MarkSaved_TrasMarkUnsaved_VuelveAEstarGuardado()
    {
        _historial.MarkUnsaved();

        _historial.MarkSaved();

        Assert.True(_historial.IsAtSavePoint);
    }

    [Fact]
    public void Execute_TrasDeshacerMasAllaDelGuardado_NoPuedeVolverAlPuntoDeGuardado()
    {
        _historial.Execute(Texto("x"));
        _historial.MarkSaved();
        _historial.Undo();

        _historial.Execute(Texto("y"));
        _historial.Undo();

        Assert.False(_historial.IsAtSavePoint);
        _historial.Redo();
        Assert.False(_historial.IsAtSavePoint);
    }

    [Fact]
    public void Execute_TrasDeshacer_VaciaLoQueHabiaParaRehacer()
    {
        _historial.Execute(Texto("x"));
        _historial.Undo();

        _historial.Execute(Texto("y"));

        Assert.False(_historial.CanRedo);
    }

    [Fact]
    public void Execute_ComandoQueFalla_NoSeApilaNiSeNotifica()
    {
        var avisos = 0;
        _historial.Changed += (_, _) => avisos++;

        Assert.ThrowsAny<Exception>(() =>
            _historial.Execute(new AddChildNodeCommand(_arbol.Mapa, _arbol.B.Id, "x", Point2D.Origin, index: 9)));

        Assert.False(_historial.CanUndo);
        Assert.Equal(0, avisos);
    }

    [Fact]
    public void ExecuteUndoRedo_NotificanCadaCambio()
    {
        var avisos = 0;
        _historial.Changed += (_, _) => avisos++;

        _historial.Execute(Texto("x"));
        _historial.Undo();
        _historial.Redo();

        Assert.Equal(3, avisos);
    }

    [Fact]
    public void UndoYRedo_SinNada_LanzanExcepcion()
    {
        Assert.Throws<InvalidOperationException>(_historial.Undo);
        Assert.Throws<InvalidOperationException>(_historial.Redo);
    }

    [Fact]
    public void Clear_VaciaElHistorialYQuedaGuardado()
    {
        _historial.Execute(Texto("x"));
        _historial.Execute(Texto("y"));
        _historial.Undo();

        _historial.Clear();

        Assert.False(_historial.CanUndo);
        Assert.False(_historial.CanRedo);
        Assert.True(_historial.IsAtSavePoint);
    }

    [Fact]
    public void Encadenado_CrearEditarYMover_DeshacerTodoRecuperaElEstadoInicial()
    {
        var inicial = EstadoDelMapa.De(_arbol.Mapa);
        var crear = new AddChildNodeCommand(_arbol.Mapa, _arbol.A2.Id, "Nuevo", new Point2D(10, 10));
        _historial.Execute(crear);
        _historial.Execute(new SetNodeTextCommand(_arbol.Mapa, crear.CreatedNode!.Id, "Renombrado"));
        _historial.Execute(MoveNodesCommand.WithDescendants(_arbol.Mapa, [_arbol.A.Id], 50, 0));
        var final = EstadoDelMapa.De(_arbol.Mapa);

        _historial.Undo();
        _historial.Undo();
        _historial.Undo();
        Assert.Equal(inicial, EstadoDelMapa.De(_arbol.Mapa));

        _historial.Redo();
        _historial.Redo();
        _historial.Redo();
        Assert.Equal(final, EstadoDelMapa.De(_arbol.Mapa));
    }
}
