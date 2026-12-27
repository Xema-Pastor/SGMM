using SGMM.Core.Commands;
using SGMM.Core.Model;
using SGMM.Core.Tests.Model;

namespace SGMM.Core.Tests.Commands;

/// <summary>Comando que pone, cambia o quita los vínculos de un nodo.</summary>
public class SetNodeLinksCommandTests
{
    private static readonly LinkRef Web = LinkRef.ToExternal(LinkKind.Url, "https://www.typsa.com");
    private static readonly LinkRef Carpeta = LinkRef.ToExternal(LinkKind.File, @"..\Proyectos\");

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

    [Fact]
    public void Execute_NodoSinVinculos_PoneLosVinculosEnOrden()
    {
        _historial.Execute(new SetNodeLinksCommand(_arbol.Mapa, _arbol.A.Id, [Web, Carpeta], "Insertar vínculo"));

        Assert.Equal([Web, Carpeta], _arbol.A.Links);
        Assert.Equal("Insertar vínculo", _historial.UndoDescription);
    }

    [Fact]
    public void UndoRedo_Poner_VuelveExactamenteAlEstadoAnterior()
    {
        ComprobarUndoRedo(new SetNodeLinksCommand(_arbol.Mapa, _arbol.A.Id, [Web], "Insertar vínculo"));
    }

    [Fact]
    public void UndoRedo_Cambiar_VuelveExactamenteAlEstadoAnterior()
    {
        _arbol.Mapa.AddLink(_arbol.A.Id, Web);
        _arbol.Mapa.AddLink(_arbol.A.Id, LinkRef.ToNode(_arbol.B.Id));

        ComprobarUndoRedo(new SetNodeLinksCommand(_arbol.Mapa, _arbol.A.Id, [Carpeta, LinkRef.ToNode(_arbol.B.Id)], "Cambiar vínculo"));
    }

    [Fact]
    public void UndoRedo_Quitar_DejaElNodoSinVinculosYDeshacerLosRecupera()
    {
        _arbol.Mapa.AddLink(_arbol.A.Id, Web);
        _arbol.Mapa.AddLink(_arbol.A.Id, Carpeta);

        _historial.Execute(new SetNodeLinksCommand(_arbol.Mapa, _arbol.A.Id, [], "Quitar vínculo"));
        Assert.Empty(_arbol.A.Links);

        _historial.Undo();
        Assert.Equal([Web, Carpeta], _arbol.A.Links);
    }

    [Fact]
    public void UndoRedo_VinculoInternoYBorradoDelDestino_RecuperaTodo()
    {
        var antes = EstadoDelMapa.De(_arbol.Mapa);
        _historial.Execute(new SetNodeLinksCommand(_arbol.Mapa, _arbol.A.Id, [LinkRef.ToNode(_arbol.B.Id)], "Vínculo"));
        var conVinculo = EstadoDelMapa.De(_arbol.Mapa);
        _historial.Execute(new DeleteNodesCommand(_arbol.Mapa, [_arbol.B.Id]));
        Assert.Empty(_arbol.A.Links);

        _historial.Undo();
        Assert.Equal(conVinculo, EstadoDelMapa.De(_arbol.Mapa));
        _historial.Undo();
        Assert.Equal(antes, EstadoDelMapa.De(_arbol.Mapa));
    }

    [Fact]
    public void Constructor_SinCambios_Lanza()
    {
        _arbol.Mapa.AddLink(_arbol.A.Id, Web);

        Assert.Throws<ArgumentException>(() => new SetNodeLinksCommand(_arbol.Mapa, _arbol.A.Id, [Web], "Nada"));
        Assert.Throws<ArgumentException>(() => new SetNodeLinksCommand(_arbol.Mapa, _arbol.B.Id, [], "Nada"));
    }

    [Fact]
    public void Constructor_VinculoASiMismo_Lanza()
    {
        Assert.Throws<ArgumentException>(() => new SetNodeLinksCommand(_arbol.Mapa, _arbol.A.Id, [LinkRef.ToNode(_arbol.A.Id)], "Mal"));
    }

    [Fact]
    public void Constructor_DestinoInexistente_Lanza()
    {
        Assert.Throws<ArgumentException>(() => new SetNodeLinksCommand(_arbol.Mapa, _arbol.A.Id, [LinkRef.ToNode(Guid.NewGuid())], "Mal"));
    }

    [Fact]
    public void Constructor_NodoInexistente_Lanza()
    {
        Assert.Throws<KeyNotFoundException>(() => new SetNodeLinksCommand(_arbol.Mapa, Guid.NewGuid(), [Web], "Mal"));
    }

    [Fact]
    public void WouldChange_ListaIgualODistinta_LoIndica()
    {
        _arbol.Mapa.AddLink(_arbol.A.Id, Web);

        Assert.False(SetNodeLinksCommand.WouldChange(_arbol.Mapa, _arbol.A.Id, [Web]));
        Assert.True(SetNodeLinksCommand.WouldChange(_arbol.Mapa, _arbol.A.Id, []));
        Assert.False(SetNodeLinksCommand.WouldChange(_arbol.Mapa, Guid.NewGuid(), [Web]));
    }

    [Fact]
    public void Execute_DosVeces_Lanza()
    {
        var comando = new SetNodeLinksCommand(_arbol.Mapa, _arbol.A.Id, [Web], "Vínculo");
        comando.Execute();

        Assert.Throws<InvalidOperationException>(comando.Execute);
    }
}
