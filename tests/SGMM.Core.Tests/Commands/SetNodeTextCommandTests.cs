using SGMM.Core.Commands;
using SGMM.Core.Tests.Model;

namespace SGMM.Core.Tests.Commands;

public class SetNodeTextCommandTests
{
    private readonly ArbolDePrueba _arbol = new();
    private readonly UndoRedoStack _historial = new();

    [Fact]
    public void Execute_TextoNuevo_CambiaElTexto()
    {
        _historial.Execute(new SetNodeTextCommand(_arbol.Mapa, _arbol.A1.Id, "Texto «nuevo»\ncon dos líneas"));

        Assert.Equal("Texto «nuevo»\ncon dos líneas", _arbol.A1.Text);
    }

    [Fact]
    public void ExecuteUndoRedo_DejaElMapaEnCadaEstadoExacto()
    {
        var antes = EstadoDelMapa.De(_arbol.Mapa);
        _historial.Execute(new SetNodeTextCommand(_arbol.Mapa, _arbol.Central.Id, "Otro"));
        var despues = EstadoDelMapa.De(_arbol.Mapa);

        _historial.Undo();
        Assert.Equal(antes, EstadoDelMapa.De(_arbol.Mapa));

        _historial.Redo();
        Assert.Equal(despues, EstadoDelMapa.De(_arbol.Mapa));
    }

    [Fact]
    public void UndoEncadenado_VariosCambiosDelMismoNodo_RecuperaCadaTexto()
    {
        _historial.Execute(new SetNodeTextCommand(_arbol.Mapa, _arbol.B.Id, "B2"));
        _historial.Execute(new SetNodeTextCommand(_arbol.Mapa, _arbol.B.Id, "B3"));

        _historial.Undo();
        Assert.Equal("B2", _arbol.B.Text);
        _historial.Undo();
        Assert.Equal("B", _arbol.B.Text);
        _historial.Redo();
        _historial.Redo();
        Assert.Equal("B3", _arbol.B.Text);
    }

    [Fact]
    public void Execute_NodoCentral_CambiaTambienElTituloDelMapaYDeshacerLoRecupera()
    {
        _historial.Execute(new SetNodeTextCommand(_arbol.Mapa, _arbol.Central.Id, "Proyecto"));
        Assert.Equal("Proyecto", _arbol.Mapa.Title);

        _historial.Undo();
        Assert.Equal("Central", _arbol.Mapa.Title);
    }

    [Fact]
    public void Execute_NodoQueNoEsElCentral_NoCambiaElTitulo()
    {
        _historial.Execute(new SetNodeTextCommand(_arbol.Mapa, _arbol.B.Id, "Otro"));

        Assert.Equal("Central", _arbol.Mapa.Title);
    }

    [Fact]
    public void Execute_YaAplicado_LanzaExcepcion()
    {
        var comando = new SetNodeTextCommand(_arbol.Mapa, _arbol.B.Id, "x");
        comando.Execute();

        Assert.Throws<InvalidOperationException>(comando.Execute);
    }

    [Fact]
    public void Constructor_NodoInexistente_LanzaExcepcion()
    {
        Assert.Throws<KeyNotFoundException>(() => new SetNodeTextCommand(_arbol.Mapa, Guid.NewGuid(), "x"));
    }

    [Fact]
    public void Undo_SinEjecutar_LanzaExcepcion()
    {
        Assert.Throws<InvalidOperationException>(new SetNodeTextCommand(_arbol.Mapa, _arbol.B.Id, "x").Undo);
    }
}
