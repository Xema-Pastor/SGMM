using SGMM.Core.Commands;
using SGMM.Core.Model;
using SGMM.Core.Tests.Model;

namespace SGMM.Core.Tests.Commands;

public class DisposicionCommandTests
{
    private readonly ArbolDePrueba _arbol = new();
    private readonly UndoRedoStack _historial = new();

    [Fact]
    public void MindMapCreate_DisposicionLibrePorDefecto()
    {
        Assert.Equal(new LayoutSettings(), _arbol.Mapa.Layout);
        Assert.False(_arbol.Mapa.Layout.IsAutomatic);
        Assert.All(_arbol.Mapa.Nodes, n => Assert.Null(n.BranchLayout));
    }

    [Fact]
    public void SetLayoutSettings_ExecuteUndoRedo_VuelveExactamenteAlEstadoAnterior()
    {
        var antes = EstadoDelMapa.De(_arbol.Mapa);
        var nueva = new LayoutSettings { Kind = LayoutKind.OrgChart, HorizontalSpacing = 30, VerticalSpacing = 60 };

        _historial.Execute(new SetLayoutSettingsCommand(_arbol.Mapa, nueva));
        var despues = EstadoDelMapa.De(_arbol.Mapa);
        Assert.Equal(nueva, _arbol.Mapa.Layout);
        Assert.True(_arbol.Mapa.Layout.IsAutomatic);

        _historial.Undo();
        Assert.Equal(antes, EstadoDelMapa.De(_arbol.Mapa));
        _historial.Redo();
        Assert.Equal(despues, EstadoDelMapa.De(_arbol.Mapa));
    }

    [Fact]
    public void SetLayoutSettings_ValoresFueraDeRango_SeNormalizan()
    {
        var comando = new SetLayoutSettingsCommand(
            _arbol.Mapa,
            new LayoutSettings { Kind = (LayoutKind)99, HorizontalSpacing = -5, VerticalSpacing = double.NaN });

        Assert.Equal(LayoutKind.Free, comando.Layout.Kind);
        Assert.Equal(0, comando.Layout.HorizontalSpacing);
        Assert.Equal(LayoutSettings.DefaultVerticalSpacing, comando.Layout.VerticalSpacing);
        Assert.Equal(LayoutSettings.MaxSpacing, new LayoutSettings { HorizontalSpacing = 1e6 }.Normalized().HorizontalSpacing);
    }

    [Fact]
    public void SetLayoutSettings_UndoSinEjecutarODobleExecute_LanzaExcepcion()
    {
        var comando = new SetLayoutSettingsCommand(_arbol.Mapa, new LayoutSettings { Kind = LayoutKind.Radial });
        Assert.Throws<InvalidOperationException>(comando.Undo);
        comando.Execute();
        Assert.Throws<InvalidOperationException>(comando.Execute);
    }

    [Fact]
    public void SetBranchLayout_ExecuteUndoRedo_VuelveExactamenteAlEstadoAnterior()
    {
        _arbol.A1.BranchLayout = LayoutKind.Radial;
        var antes = EstadoDelMapa.De(_arbol.Mapa);

        _historial.Execute(new SetBranchLayoutCommand(_arbol.Mapa, [_arbol.A.Id, _arbol.A1.Id], LayoutKind.Fishbone));
        var despues = EstadoDelMapa.De(_arbol.Mapa);
        Assert.Equal(LayoutKind.Fishbone, _arbol.A.BranchLayout);
        Assert.Equal(LayoutKind.Fishbone, _arbol.A1.BranchLayout);

        for (var i = 0; i < 2; i++)
        {
            _historial.Undo();
            Assert.Equal(antes, EstadoDelMapa.De(_arbol.Mapa));
            Assert.Equal(LayoutKind.Radial, _arbol.A1.BranchLayout);
            _historial.Redo();
            Assert.Equal(despues, EstadoDelMapa.De(_arbol.Mapa));
        }
    }

    [Fact]
    public void SetBranchLayout_IgnoraElCentralYLosQueNoCambian()
    {
        _arbol.B.BranchLayout = LayoutKind.Radial;

        var comando = new SetBranchLayoutCommand(_arbol.Mapa, [_arbol.Central.Id, _arbol.A.Id, _arbol.B.Id, _arbol.A.Id], LayoutKind.Radial);

        Assert.Equal([_arbol.A.Id], comando.NodeIds);
        Assert.Throws<ArgumentException>(() => new SetBranchLayoutCommand(_arbol.Mapa, [_arbol.Central.Id], LayoutKind.Radial));
        Assert.Throws<ArgumentException>(() => new SetBranchLayoutCommand(_arbol.Mapa, [_arbol.A.Id], null));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SetBranchLayoutCommand(_arbol.Mapa, [_arbol.A.Id], (LayoutKind)42));
        Assert.Throws<KeyNotFoundException>(() => new SetBranchLayoutCommand(_arbol.Mapa, [Guid.NewGuid()], LayoutKind.Radial));
    }

    [Fact]
    public void SetBranchLayout_Null_QuitaLaDisposicionPropia()
    {
        _arbol.A.BranchLayout = LayoutKind.OrgChart;

        var comando = new SetBranchLayoutCommand(_arbol.Mapa, [_arbol.A.Id], null);
        _historial.Execute(comando);

        Assert.Null(_arbol.A.BranchLayout);
        Assert.Equal("Quitar la disposición de la rama", comando.Description);
    }

    [Fact]
    public void WouldChange_SoloSiAlgunaRamaNoCentralCambia()
    {
        Assert.True(SetBranchLayoutCommand.WouldChange(_arbol.Mapa, [_arbol.A.Id], LayoutKind.Radial));
        Assert.False(SetBranchLayoutCommand.WouldChange(_arbol.Mapa, [_arbol.A.Id], null));
        Assert.False(SetBranchLayoutCommand.WouldChange(_arbol.Mapa, [_arbol.Central.Id], LayoutKind.Radial));
        Assert.False(SetBranchLayoutCommand.WouldChange(_arbol.Mapa, [Guid.NewGuid()], LayoutKind.Radial));
    }

    [Fact]
    public void GetChildrenLayout_UsaLaDelAntepasadoMasCercanoOLaDelMapa()
    {
        _arbol.Mapa.Layout = new LayoutSettings { Kind = LayoutKind.MindMap };
        _arbol.A.BranchLayout = LayoutKind.OrgChart;
        _arbol.A1a.BranchLayout = LayoutKind.Free;

        Assert.Equal(LayoutKind.MindMap, _arbol.Mapa.GetChildrenLayout(_arbol.Central.Id));
        Assert.Equal(LayoutKind.MindMap, _arbol.Mapa.GetChildrenLayout(_arbol.B.Id));
        Assert.Equal(LayoutKind.OrgChart, _arbol.Mapa.GetChildrenLayout(_arbol.A.Id));
        Assert.Equal(LayoutKind.OrgChart, _arbol.Mapa.GetChildrenLayout(_arbol.A1.Id));
        Assert.Equal(LayoutKind.Free, _arbol.Mapa.GetChildrenLayout(_arbol.A1a.Id));
        Assert.Throws<KeyNotFoundException>(() => _arbol.Mapa.GetChildrenLayout(Guid.NewGuid()));
    }

    [Fact]
    public void GetChildrenLayout_NodoLibre_UsaLaSuyaOLaDelMapa()
    {
        var libre = _arbol.Mapa.AddFloatingNode("Libre");
        var hijo = _arbol.Mapa.AddChild(libre.Id, "Hijo");
        _arbol.Mapa.Layout = new LayoutSettings { Kind = LayoutKind.Radial };

        Assert.Equal(LayoutKind.Radial, _arbol.Mapa.GetChildrenLayout(hijo.Id));
        libre.BranchLayout = LayoutKind.HorizontalTree;
        Assert.Equal(LayoutKind.HorizontalTree, _arbol.Mapa.GetChildrenLayout(hijo.Id));
    }

    [Fact]
    public void Duplicar_CopiaLaDisposicionDeLaRama()
    {
        _arbol.A.BranchLayout = LayoutKind.Fishbone;

        var duplicar = new DuplicateNodesCommand(_arbol.Mapa, [_arbol.A.Id], _ => (0, 100));
        _historial.Execute(duplicar);

        Assert.Equal(LayoutKind.Fishbone, duplicar.Copies[0].BranchLayout);
    }
}
