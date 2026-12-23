using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Tests.Model;

namespace SGMM.Core.Tests.Commands;

public class TransaccionesTests
{
    private readonly ArbolDePrueba _arbol = new();
    private readonly UndoRedoStack _historial = new();

    private SetNodeTextCommand Texto(string texto) => new(_arbol.Mapa, _arbol.B.Id, texto);

    [Fact]
    public void Commit_VariosComandos_SonUnSoloPasoConLaDescripcionDeLaTransaccion()
    {
        var antes = EstadoDelMapa.De(_arbol.Mapa);
        using (var transaccion = _historial.BeginTransaction("Mover 10 nodos"))
        {
            for (var i = 0; i < 10; i++)
            {
                _historial.Execute(MoveNodesCommand.WithDescendants(_arbol.Mapa, [_arbol.B.Id], 1, 0));
            }

            transaccion.Commit();
        }

        Assert.Equal(new Point2D(10, 0), _arbol.B.Position);
        Assert.Equal("Mover 10 nodos", _historial.UndoDescription);

        _historial.Undo();

        Assert.Equal(antes, EstadoDelMapa.De(_arbol.Mapa));
        Assert.False(_historial.CanUndo);
    }

    [Fact]
    public void Commit_RehacerAplicaTodosLosComandos()
    {
        using (var transaccion = _historial.BeginTransaction("Varios"))
        {
            _historial.Execute(Texto("x"));
            _historial.Execute(new ReparentNodeCommand(_arbol.Mapa, _arbol.B.Id, _arbol.A2.Id));
            transaccion.Commit();
        }

        var despues = EstadoDelMapa.De(_arbol.Mapa);
        _historial.Undo();
        _historial.Redo();

        Assert.Equal(despues, EstadoDelMapa.De(_arbol.Mapa));
    }

    [Fact]
    public void Dispose_SinConfirmar_DeshaceLosComandosYNoApilaNada()
    {
        var antes = EstadoDelMapa.De(_arbol.Mapa);

        using (_historial.BeginTransaction("Descartada"))
        {
            _historial.Execute(Texto("x"));
            _historial.Execute(new DeleteNodesCommand(_arbol.Mapa, [_arbol.A.Id]));
        }

        Assert.Equal(antes, EstadoDelMapa.De(_arbol.Mapa));
        Assert.False(_historial.CanUndo);
        Assert.False(_historial.IsInTransaction);
    }

    [Fact]
    public void Commit_SinComandos_NoApilaNada()
    {
        using (var transaccion = _historial.BeginTransaction("Vacía"))
        {
            transaccion.Commit();
        }

        Assert.False(_historial.CanUndo);
        Assert.True(_historial.IsAtSavePoint);
    }

    [Fact]
    public void Execute_DentroDeUnaTransaccion_SoloNotificaAlConfirmar()
    {
        var avisos = 0;
        _historial.Changed += (_, _) => avisos++;

        using (var transaccion = _historial.BeginTransaction("Varios"))
        {
            _historial.Execute(Texto("x"));
            _historial.Execute(Texto("y"));
            Assert.Equal(0, avisos);
            transaccion.Commit();
        }

        Assert.Equal(1, avisos);
        Assert.False(_historial.IsAtSavePoint);
    }

    [Fact]
    public void Anidadas_LaInteriorSeIntegraEnLaExterior()
    {
        var antes = EstadoDelMapa.De(_arbol.Mapa);
        using (var exterior = _historial.BeginTransaction("Exterior"))
        {
            _historial.Execute(Texto("x"));
            using (var interior = _historial.BeginTransaction("Interior"))
            {
                _historial.Execute(new SetNodeTextCommand(_arbol.Mapa, _arbol.A.Id, "y"));
                interior.Commit();
            }

            exterior.Commit();
        }

        Assert.Equal("Exterior", _historial.UndoDescription);
        _historial.Undo();
        Assert.Equal(antes, EstadoDelMapa.De(_arbol.Mapa));
        Assert.False(_historial.CanUndo);
    }

    [Fact]
    public void Anidadas_InteriorDescartada_SoloDeshaceLaInterior()
    {
        using (var exterior = _historial.BeginTransaction("Exterior"))
        {
            _historial.Execute(Texto("x"));
            using (_historial.BeginTransaction("Interior"))
            {
                _historial.Execute(new SetNodeTextCommand(_arbol.Mapa, _arbol.A.Id, "y"));
            }

            exterior.Commit();
        }

        Assert.Equal("x", _arbol.B.Text);
        Assert.Equal("A", _arbol.A.Text);
    }

    [Fact]
    public void UndoRedoYClear_ConTransaccionAbierta_LanzanExcepcion()
    {
        _historial.Execute(Texto("x"));
        _historial.Undo();

        using var transaccion = _historial.BeginTransaction("Abierta");

        Assert.Throws<InvalidOperationException>(_historial.Undo);
        Assert.Throws<InvalidOperationException>(_historial.Redo);
        Assert.Throws<InvalidOperationException>(_historial.Clear);
    }

    [Fact]
    public void Commit_DeUnaTransaccionQueNoEsLaMasReciente_LanzaExcepcion()
    {
        using var exterior = _historial.BeginTransaction("Exterior");
        using var interior = _historial.BeginTransaction("Interior");

        Assert.Throws<InvalidOperationException>(exterior.Commit);
    }

    [Fact]
    public void Commit_DosVeces_LanzaExcepcion()
    {
        var transaccion = _historial.BeginTransaction("Una");
        transaccion.Commit();

        Assert.Throws<InvalidOperationException>(transaccion.Commit);
    }

    [Fact]
    public void Commit_TrasDeshacer_VaciaLoQueHabiaParaRehacer()
    {
        _historial.Execute(Texto("x"));
        _historial.Undo();

        using (var transaccion = _historial.BeginTransaction("Nueva"))
        {
            _historial.Execute(Texto("y"));
            transaccion.Commit();
        }

        Assert.False(_historial.CanRedo);
    }
}
