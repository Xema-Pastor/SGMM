using SGMM.Core.Commands;
using SGMM.Core.Styles;
using SGMM.Core.Tests.Model;

namespace SGMM.Core.Tests.Commands;

public class GruposCommandTests
{
    private readonly ArbolDePrueba _arbol = new();
    private readonly UndoRedoStack _historial = new();

    private string Estado => EstadoDelMapa.De(_arbol.Mapa);

    private GroupType Zona()
    {
        var zona = new GroupType { Id = "zona", Name = "Zona", Shape = ShapeIds.Hull };
        _arbol.Mapa.Palette.AddGroupType(zona);
        return zona;
    }

    [Fact]
    public void Group_NodosSinGrupo_CreaUnGrupoPredeterminadoYUndoRedoExactos()
    {
        var antes = Estado;
        var comando = new GroupNodesCommand(_arbol.Mapa, [_arbol.A.Id, _arbol.B.Id]);

        _historial.Execute(comando);
        var despues = Estado;
        var grupo = comando.CreatedGroup!;
        Assert.Equal([_arbol.A.Id, _arbol.B.Id], grupo.MemberIds);
        Assert.Equal(BuiltInStyleIds.DefaultGroup, grupo.GroupTypeId);
        Assert.Equal(string.Empty, grupo.Title);
        Assert.Equal("Agrupar", comando.Description);

        _historial.Undo();
        Assert.Equal(antes, Estado);

        _historial.Redo();
        Assert.Equal(despues, Estado);
        Assert.Same(grupo, _arbol.Mapa.GetGroupOf(_arbol.A.Id));
    }

    [Fact]
    public void Group_ConNodosDeOtrosGrupos_LosFundeEnElNuevoYUndoLosDevuelve()
    {
        var zona = Zona();
        var otro = _arbol.Mapa.AddGroup([_arbol.A2.Id]);
        var primero = _arbol.Mapa.AddGroup([_arbol.A.Id, _arbol.A1.Id], zona.Id);
        primero.Title = "Zona norte";
        var segundo = _arbol.Mapa.AddGroup([_arbol.B.Id]);
        var antes = Estado;
        var comando = new GroupNodesCommand(_arbol.Mapa, [_arbol.B.Id, _arbol.A1a.Id], [primero.Id]);

        _historial.Execute(comando);
        var despues = Estado;
        var grupo = comando.CreatedGroup!;
        Assert.Equal([otro, grupo], _arbol.Mapa.Groups);
        Assert.Equal([_arbol.A.Id, _arbol.A1.Id, _arbol.B.Id, _arbol.A1a.Id], grupo.MemberIds);
        Assert.Equal(zona.Id, grupo.GroupTypeId);
        Assert.Equal("Zona norte", grupo.Title);

        _historial.Undo();
        Assert.Equal(antes, Estado);
        Assert.Equal([otro, primero, segundo], _arbol.Mapa.Groups);

        _historial.Redo();
        Assert.Equal(despues, Estado);
    }

    [Fact]
    public void Group_SoloUnGrupoEntero_NoSePuede()
    {
        var grupo = _arbol.Mapa.AddGroup([_arbol.A.Id, _arbol.B.Id]);

        Assert.False(GroupNodesCommand.CanGroup(_arbol.Mapa, [_arbol.A.Id], [grupo.Id]));
        Assert.False(GroupNodesCommand.CanGroup(_arbol.Mapa, []));
        Assert.True(GroupNodesCommand.CanGroup(_arbol.Mapa, [_arbol.A2.Id], [grupo.Id]));
        Assert.Throws<ArgumentException>(() => new GroupNodesCommand(_arbol.Mapa, [_arbol.A.Id, _arbol.B.Id]));
    }

    [Fact]
    public void Group_NodoQueNoExiste_Lanza()
    {
        Assert.Throws<KeyNotFoundException>(() => new GroupNodesCommand(_arbol.Mapa, [Guid.NewGuid()]));
        Assert.Throws<KeyNotFoundException>(() => new GroupNodesCommand(_arbol.Mapa, [_arbol.A.Id], [Guid.NewGuid()]));
    }

    [Fact]
    public void Ungroup_ExecuteUndoRedo_EstadoExacto()
    {
        var primero = _arbol.Mapa.AddGroup([_arbol.A.Id]);
        var segundo = _arbol.Mapa.AddGroup([_arbol.B.Id]);
        var tercero = _arbol.Mapa.AddGroup([_arbol.A2.Id]);
        var antes = Estado;

        _historial.Execute(new UngroupCommand(_arbol.Mapa, [tercero.Id, primero.Id]));
        var despues = Estado;
        Assert.Equal([segundo], _arbol.Mapa.Groups);
        Assert.True(_arbol.Mapa.ContainsNode(_arbol.A.Id));

        _historial.Undo();
        Assert.Equal(antes, Estado);

        _historial.Redo();
        Assert.Equal(despues, Estado);
    }

    [Fact]
    public void Ungroup_SinGrupos_Lanza()
    {
        Assert.Throws<ArgumentException>(() => new UngroupCommand(_arbol.Mapa, []));
        Assert.Throws<KeyNotFoundException>(() => new UngroupCommand(_arbol.Mapa, [Guid.NewGuid()]));
    }

    [Fact]
    public void RemoveFromGroup_ReduceUnGrupoYVaciaOtro_UndoRedoExactos()
    {
        var grande = _arbol.Mapa.AddGroup([_arbol.A.Id, _arbol.A1.Id, _arbol.A2.Id]);
        var pequeno = _arbol.Mapa.AddGroup([_arbol.B.Id]);
        var antes = Estado;

        _historial.Execute(new RemoveFromGroupCommand(_arbol.Mapa, [_arbol.A1.Id, _arbol.B.Id, _arbol.Central.Id]));
        var despues = Estado;
        Assert.Equal([grande], _arbol.Mapa.Groups);
        Assert.Equal([_arbol.A.Id, _arbol.A2.Id], grande.MemberIds);

        _historial.Undo();
        Assert.Equal(antes, Estado);
        Assert.Equal([grande, pequeno], _arbol.Mapa.Groups);

        _historial.Redo();
        Assert.Equal(despues, Estado);
    }

    [Fact]
    public void RemoveFromGroup_NingunNodoAgrupado_LanzaYCanRemoveFalso()
    {
        Assert.False(RemoveFromGroupCommand.CanRemove(_arbol.Mapa, [_arbol.A.Id]));
        Assert.Throws<ArgumentException>(() => new RemoveFromGroupCommand(_arbol.Mapa, [_arbol.A.Id]));
    }

    [Fact]
    public void SetGroupTitle_ExecuteUndoRedo_YVacioQuitaElTitulo()
    {
        var grupo = _arbol.Mapa.AddGroup([_arbol.A.Id]);
        var antes = Estado;

        _historial.Execute(new SetGroupTitleCommand(_arbol.Mapa, grupo.Id, "  Riesgos  "));
        Assert.Equal("Riesgos", grupo.Title);
        var despues = Estado;

        _historial.Undo();
        Assert.Equal(antes, Estado);
        _historial.Redo();
        Assert.Equal(despues, Estado);

        var quitar = new SetGroupTitleCommand(_arbol.Mapa, grupo.Id, " ");
        Assert.Equal("Quitar el título del grupo", quitar.Description);
        _historial.Execute(quitar);
        Assert.Equal(string.Empty, grupo.Title);
        Assert.Throws<ArgumentException>(() => new SetGroupTitleCommand(_arbol.Mapa, grupo.Id, ""));
    }

    [Fact]
    public void SetGroupType_ExecuteUndoRedo_EstadoExacto()
    {
        var zona = Zona();
        var primero = _arbol.Mapa.AddGroup([_arbol.A.Id]);
        var segundo = _arbol.Mapa.AddGroup([_arbol.B.Id], zona.Id);
        var antes = Estado;

        _historial.Execute(new SetGroupTypeCommand(_arbol.Mapa, [primero.Id, segundo.Id], zona.Id));
        var despues = Estado;
        Assert.Equal(zona.Id, primero.GroupTypeId);

        _historial.Undo();
        Assert.Equal(antes, Estado);
        _historial.Redo();
        Assert.Equal(despues, Estado);

        Assert.Throws<ArgumentException>(() => new SetGroupTypeCommand(_arbol.Mapa, [primero.Id], zona.Id));
        Assert.Throws<KeyNotFoundException>(() => new SetGroupTypeCommand(_arbol.Mapa, [primero.Id], "no.existe"));
    }

    [Fact]
    public void RemoveGroupType_GruposQueLoUsan_PasanAlPredeterminadoYUndoRedoExactos()
    {
        var zona = Zona();
        var grupo = _arbol.Mapa.AddGroup([_arbol.A.Id], zona.Id);
        var antes = Estado;

        _historial.Execute(new RemoveGroupTypeCommand(_arbol.Mapa, zona.Id));
        var despues = Estado;
        Assert.Null(_arbol.Mapa.Palette.FindGroupType(zona.Id));
        Assert.Equal(BuiltInStyleIds.DefaultGroup, grupo.GroupTypeId);

        _historial.Undo();
        Assert.Equal(antes, Estado);
        _historial.Redo();
        Assert.Equal(despues, Estado);
    }

    [Fact]
    public void RemoveGroupType_Predeterminado_Lanza()
    {
        Assert.Throws<InvalidOperationException>(() => new RemoveGroupTypeCommand(_arbol.Mapa, BuiltInStyleIds.DefaultGroup));
    }

    [Fact]
    public void Delete_UltimoMiembroDeUnGrupoFundido_UndoDejaElGrupoNuevo()
    {
        var comando = new GroupNodesCommand(_arbol.Mapa, [_arbol.B.Id]);
        _historial.Execute(comando);
        var antes = Estado;

        _historial.Execute(new DeleteNodesCommand(_arbol.Mapa, [_arbol.B.Id]));
        Assert.Empty(_arbol.Mapa.Groups);

        _historial.Undo();
        Assert.Equal(antes, Estado);
        Assert.Same(comando.CreatedGroup, _arbol.Mapa.GetGroupOf(_arbol.B.Id));
    }
}
