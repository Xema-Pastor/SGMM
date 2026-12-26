using SGMM.Core.Model;
using SGMM.Core.Styles;
using static SGMM.Core.Tests.Model.DescripcionDeMapa;

namespace SGMM.Core.Tests.Model;

public class MindMapGruposTests
{
    private readonly ArbolDePrueba _arbol = new();

    [Fact]
    public void AddGroup_NodoQueYaEstaEnOtroGrupo_Lanza()
    {
        _arbol.Mapa.AddGroup([_arbol.A.Id, _arbol.B.Id]);

        Assert.Throws<InvalidOperationException>(() => _arbol.Mapa.AddGroup([_arbol.B.Id, _arbol.A1.Id]));
        Assert.Single(_arbol.Mapa.Groups);
    }

    [Fact]
    public void GetGroupOf_NodoAgrupadoYSinGrupo_DevuelveSuGrupoONulo()
    {
        var grupo = _arbol.Mapa.AddGroup([_arbol.A.Id]);

        Assert.Same(grupo, _arbol.Mapa.GetGroupOf(_arbol.A.Id));
        Assert.Null(_arbol.Mapa.GetGroupOf(_arbol.B.Id));
        Assert.Same(grupo, _arbol.Mapa.GetGroup(grupo.Id));
        Assert.Throws<KeyNotFoundException>(() => _arbol.Mapa.GetGroup(Guid.NewGuid()));
    }

    [Fact]
    public void RemoveGroupEInsertGroup_DevuelvenElGrupoASuSitio()
    {
        var primero = _arbol.Mapa.AddGroup([_arbol.A.Id]);
        var segundo = _arbol.Mapa.AddGroup([_arbol.B.Id]);

        var indice = _arbol.Mapa.RemoveGroup(primero);
        _arbol.Mapa.InsertGroup(indice, primero);

        Assert.Equal([primero, segundo], _arbol.Mapa.Groups);
        Assert.Throws<InvalidOperationException>(() => _arbol.Mapa.InsertGroup(0, primero));
    }

    [Fact]
    public void SetGroupMembers_NodoDeOtroGrupo_Lanza()
    {
        var grupo = _arbol.Mapa.AddGroup([_arbol.A.Id]);
        _arbol.Mapa.AddGroup([_arbol.B.Id]);

        Assert.Throws<InvalidOperationException>(() => _arbol.Mapa.SetGroupMembers(grupo, [_arbol.A.Id, _arbol.B.Id]));
        Assert.Equal([_arbol.A.Id], grupo.MemberIds);
    }

    [Fact]
    public void ToSnapshotYRestore_TituloDelGrupo_IdaYVuelta()
    {
        var grupo = _arbol.Mapa.AddGroup([_arbol.A.Id]);
        grupo.Title = "Fase 1";

        var restaurado = MindMap.Restore(_arbol.Mapa.ToSnapshot());

        Assert.Equal("Fase 1", restaurado.GetGroup(grupo.Id).Title);
    }

    [Fact]
    public void Restore_NodoEnVariosGrupos_LoConservaSoloEnElPrimeroYAvisa()
    {
        var a = Nodo("A");
        var b = Nodo("B");
        var avisos = new List<string>();
        var descripcion = Mapa(a, b) with
        {
            Groups =
            [
                new GroupSnapshot { Id = Guid.NewGuid(), MemberIds = [a.Id], GroupTypeId = BuiltInStyleIds.DefaultGroup },
                new GroupSnapshot { Id = Guid.NewGuid(), MemberIds = [a.Id, b.Id], GroupTypeId = BuiltInStyleIds.DefaultGroup },
                new GroupSnapshot { Id = Guid.NewGuid(), MemberIds = [b.Id], GroupTypeId = BuiltInStyleIds.DefaultGroup },
            ],
        };

        var mapa = MindMap.Restore(descripcion, avisos);

        Assert.Equal(2, mapa.Groups.Count);
        Assert.Equal([a.Id], mapa.Groups[0].MemberIds);
        Assert.Equal([b.Id], mapa.Groups[1].MemberIds);
        Assert.Equal(2, avisos.Count(t => t.Contains("varios grupos", StringComparison.Ordinal)));
    }

    [Fact]
    public void Restore_NodoEnVariosGruposEnModoEstricto_Lanza()
    {
        var a = Nodo("A");
        var descripcion = Mapa(a) with
        {
            Groups =
            [
                new GroupSnapshot { Id = Guid.NewGuid(), MemberIds = [a.Id], GroupTypeId = BuiltInStyleIds.DefaultGroup },
                new GroupSnapshot { Id = Guid.NewGuid(), MemberIds = [a.Id], GroupTypeId = BuiltInStyleIds.DefaultGroup },
            ],
        };

        Assert.Throws<ArgumentException>(() => MindMap.Restore(descripcion));
    }

    [Fact]
    public void GroupType_ValoresPredeterminados_TituloYFormasDeGrupo()
    {
        var tipo = new GroupType { Id = "g", Name = "G" };

        Assert.Equal(ShapeIds.RoundedRectangle, tipo.Shape);
        Assert.Equal(10, tipo.CornerRadius);
        Assert.True(tipo.TitleIsBold);
        Assert.Equal(12, tipo.TitleFontSize);
        Assert.Equal([ShapeIds.Rectangle, ShapeIds.RoundedRectangle, ShapeIds.Ellipse, ShapeIds.Hull], ShapeIds.GroupShapes);
        Assert.DoesNotContain(ShapeIds.Hull, ShapeIds.BuiltIn);
    }
}
