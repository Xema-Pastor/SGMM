using SGMM.App.Services;
using SGMM.App.ViewModels;
using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Layout;

namespace SGMM.App.Tests.ViewModels;

/// <summary>
/// Disposición automática desde el documento: cambiar la del mapa o la de una rama, recolocar tras cada
/// cambio en el mismo paso de deshacer y reordenar hermanos al arrastrar.
/// </summary>
public sealed class DocumentoDisposicionTests
{
    private readonly DialogosDePrueba _dialogos = new();
    private readonly MedidorPorTexto _medidor = new();
    private readonly DocumentViewModel _documento;
    private readonly Node _a;
    private readonly Node _b;
    private readonly Node _c;

    public DocumentoDisposicionTests()
    {
        _documento = new DocumentViewModel(MindMap.Create("Central", "Pruebas"), null, null, _medidor, _dialogos);

        // Los tres hijos empiezan montados unos sobre otros: solo una disposición los separa.
        _a = Hijo(Mapa.Root, "A");
        _b = Hijo(Mapa.Root, "B");
        _c = Hijo(Mapa.Root, "C");
    }

    private MindMap Mapa => _documento.Map;

    private Node Hijo(Node padre, string texto)
    {
        var comando = new AddChildNodeCommand(Mapa, padre.Id, texto, new Point2D(300, 0));
        _documento.History.Execute(comando);
        return comando.CreatedNode!;
    }

    private Size2D TamanoDe(Node nodo) => _medidor.SizeOf(Mapa, nodo);

    private Rect2D Rect(Node nodo) => new(nodo.Position, TamanoDe(nodo));

    private Dictionary<Guid, Point2D> Posiciones() => Mapa.Nodes.ToDictionary(n => n.Id, n => n.Position);

    private List<Guid> OrdenDe(Node padre) => [.. Mapa.GetChildren(padre.Id).Select(n => n.Id)];

    private void SinSolapes()
    {
        var visibles = Mapa.Nodes.Where(n => !Mapa.IsHidden(n.Id)).ToList();
        for (var i = 0; i < visibles.Count; i++)
        {
            for (var j = i + 1; j < visibles.Count; j++)
            {
                Assert.False(SeSolapan(Rect(visibles[i]), Rect(visibles[j])), $"«{visibles[i].Text}» se solapa con «{visibles[j].Text}».");
            }
        }
    }

    private static bool SeSolapan(Rect2D a, Rect2D b)
    {
        const double Tolerancia = 1e-6;
        return a.Left < b.Right - Tolerancia && b.Left < a.Right - Tolerancia && a.Top < b.Bottom - Tolerancia && b.Top < a.Bottom - Tolerancia;
    }

    /// <summary>Comprueba que el mapa está exactamente donde lo pondría su disposición.</summary>
    private void Colocado()
    {
        foreach (var (id, posicion) in MapLayout.Arrange(Mapa, TamanoDe))
        {
            var nodo = Mapa.GetNode(id);
            Assert.Equal(posicion.X, nodo.Position.X, 6);
            Assert.Equal(posicion.Y, nodo.Position.Y, 6);
        }
    }

    [Fact]
    public void SetLayout_MapaLibre_ColocaElMapaSinSolapesYSeDeshaceEnUnPaso()
    {
        var antes = Posiciones();

        Assert.True(_documento.SetLayout(LayoutKind.MindMap));

        Assert.Equal(LayoutKind.MindMap, Mapa.Layout.Kind);
        SinSolapes();
        Colocado();

        _documento.UndoCommand.Execute(null);

        Assert.Equal(LayoutKind.Free, Mapa.Layout.Kind);
        Assert.Equal(antes, Posiciones());
    }

    [Fact]
    public void SetLayout_LaMismaDisposicion_NoHaceNada()
    {
        var pasos = _documento.History.UndoDescription;

        Assert.False(_documento.SetLayout(LayoutKind.Free));

        Assert.Equal(pasos, _documento.History.UndoDescription);
    }

    [Fact]
    public void SetLayoutCommand_MarcaLaDisposicionElegidaYActivaReorganizar()
    {
        Assert.True(_documento.LayoutChoices.Single(c => c.IsChecked).Kind == LayoutKind.Free);
        Assert.False(_documento.ArrangeNowCommand.CanExecute(null));

        _documento.SetLayoutCommand.Execute(_documento.LayoutChoices.Single(c => c.Kind == LayoutKind.OrgChart));

        Assert.Equal(LayoutKind.OrgChart, _documento.LayoutChoices.Single(c => c.IsChecked).Kind);
        Assert.True(_documento.ArrangeNowCommand.CanExecute(null));
    }

    [Fact]
    public void MoveNodes_Libre_SoloMueveLoArrastrado()
    {
        var antes = Posiciones();

        _documento.MoveNodes([_a.Id], 40, 70);

        Assert.Equal(new Point2D(antes[_a.Id].X + 40, antes[_a.Id].Y + 70), _a.Position);
        Assert.Equal(antes[_b.Id], _b.Position);
        Assert.Equal(antes[_c.Id], _c.Position);
        Assert.Equal([_a.Id, _b.Id, _c.Id], OrdenDe(Mapa.Root));
    }

    [Fact]
    public void MoveNodes_Automatico_CambiaElOrdenDeLosHermanosYSeDeshaceEnUnPaso()
    {
        _documento.SetLayout(LayoutKind.VerticalTree);
        var colocado = Posiciones();
        Assert.True(_a.Position.X < _b.Position.X && _b.Position.X < _c.Position.X);

        // C se suelta a la izquierda de A: pasa a ser el primero.
        _documento.MoveNodes([_c.Id], _a.Position.X - _c.Position.X - 150, 0);

        Assert.Equal([_c.Id, _a.Id, _b.Id], OrdenDe(Mapa.Root));
        Assert.True(_c.Position.X < _a.Position.X);
        SinSolapes();
        Colocado();

        _documento.UndoCommand.Execute(null);

        Assert.Equal([_a.Id, _b.Id, _c.Id], OrdenDe(Mapa.Root));
        Assert.Equal(colocado, Posiciones());
        Assert.Equal(LayoutKind.VerticalTree, Mapa.Layout.Kind);
    }

    [Fact]
    public void MoveNodes_AutomaticoSoltadoEnSuSitio_VuelveAlSitioSinPasoDeDeshacer()
    {
        _documento.SetLayout(LayoutKind.VerticalTree);
        var colocado = Posiciones();
        var paso = _documento.History.UndoDescription;

        _documento.MoveNodes([_b.Id], 5, 30);

        Assert.Equal(colocado, Posiciones());
        Assert.Equal(paso, _documento.History.UndoDescription);
        _documento.UndoCommand.Execute(null);
        Assert.Equal(LayoutKind.Free, Mapa.Layout.Kind);
    }

    [Fact]
    public void MoveNodes_RamaLibreEnUnMapaAutomatico_SeQuedaDondeSeSuelta()
    {
        var a1 = Hijo(_a, "A1");
        var a2 = Hijo(_a, "A2");
        _documento.SetLayout(LayoutKind.VerticalTree);
        _documento.SelectOnly(_a.Id);
        _documento.SetBranchLayout(LayoutKind.Free);
        var antes = a1.Position;

        _documento.MoveNodes([a1.Id], 0, 200);

        Assert.Equal(new Point2D(antes.X, antes.Y + 200), a1.Position);
        Assert.Equal([a1.Id, a2.Id], OrdenDe(_a));
    }

    [Fact]
    public void MoveNodes_MapaMental_RamaSoltadaAlOtroLado_CambiaDeLado()
    {
        _documento.SetLayout(LayoutKind.MindMap);
        var centro = Rect(Mapa.Root).Center.X;
        var derecha = Mapa.GetChildren(Mapa.Root.Id).First(n => Rect(n).Center.X > centro);

        _documento.MoveNodes([derecha.Id], centro - Rect(derecha).Center.X - 300, 0);

        Assert.True(Rect(derecha).Center.X < centro);
        SinSolapes();
        Colocado();
    }

    [Fact]
    public void CommitEdit_Automatico_RecolocaEnElMismoPaso()
    {
        _documento.SetLayout(LayoutKind.VerticalTree);
        var colocado = Posiciones();

        _documento.BeginEdit(_b.Id);
        _documento.CommitEdit("Un texto bastante más largo que antes");

        Assert.True(_c.Position.X > colocado[_c.Id].X, "C deja sitio al texto más largo de B.");
        SinSolapes();

        _documento.UndoCommand.Execute(null);

        Assert.Equal("B", _b.Text);
        Assert.Equal(colocado, Posiciones());
    }

    [Fact]
    public void AddChildCommand_Automatico_ColocaElNodoNuevoYSeDeshaceEnUnPaso()
    {
        _documento.SetLayout(LayoutKind.OrgChart);
        var colocado = Posiciones();
        _documento.SelectOnly(_b.Id);

        _documento.AddChildCommand.Execute(null);

        Assert.Equal(5, Mapa.Nodes.Count);
        SinSolapes();
        Colocado();

        _documento.CancelEdit();
        _documento.UndoCommand.Execute(null);

        Assert.Equal(4, Mapa.Nodes.Count);
        Assert.Equal(colocado, Posiciones());
    }

    [Fact]
    public void AddChildCommand_MapaMental_ColocaLaRamaNuevaEnElLadoConMenos()
    {
        _documento.SetLayout(LayoutKind.MindMap);
        var centro = Rect(Mapa.Root).Center.X;
        var izquierda = Mapa.GetChildren(Mapa.Root.Id).Count(n => Rect(n).Center.X < centro);
        Assert.Equal(1, izquierda);
        _documento.SelectOnly(Mapa.Root.Id);

        _documento.AddChildCommand.Execute(null);

        var nuevo = Mapa.GetChildren(Mapa.Root.Id)[^1];
        Assert.True(Rect(nuevo).Center.X < centro);
        SinSolapes();
    }

    [Fact]
    public void AddSiblingCommand_HermanoDeUnaRamaDeLaIzquierda_VaALaIzquierda()
    {
        var izquierda = Hijo(Mapa.Root, "Izquierda");
        _documento.MoveNodes([izquierda.Id], -800, 0);
        _documento.SelectOnly(izquierda.Id);

        _documento.AddSiblingCommand.Execute(null);

        var nuevo = Mapa.GetChildren(Mapa.Root.Id)[^1];
        Assert.True(Rect(nuevo).Center.X < Rect(Mapa.Root).Center.X);
    }

    [Fact]
    public void SetBranchLayoutCommand_CambiaLaRamaSeleccionadaYLaMarca()
    {
        Hijo(_a, "A1");
        Hijo(_a, "A2");
        _documento.SetLayout(LayoutKind.MindMap);
        _documento.SelectOnly(_a.Id);
        var radial = _documento.BranchLayoutChoices.Single(c => c.Kind == LayoutKind.Radial);
        Assert.True(_documento.BranchLayoutChoices.Single(c => c.IsChecked).Kind is null);

        _documento.SetBranchLayoutCommand.Execute(radial);

        Assert.Equal(LayoutKind.Radial, _a.BranchLayout);
        Assert.True(radial.IsChecked);
        SinSolapes();
        Colocado();

        _documento.UndoCommand.Execute(null);

        Assert.Null(_a.BranchLayout);
    }

    [Fact]
    public void SetBranchLayoutCommand_SoloElCentralSeleccionado_NoSePuedeEjecutar()
    {
        _documento.SelectOnly(Mapa.Root.Id);

        Assert.False(_documento.SetBranchLayoutCommand.CanExecute(_documento.BranchLayoutChoices[1]));
        Assert.DoesNotContain(_documento.BranchLayoutChoices, c => c.IsChecked);
    }

    [Fact]
    public void ArrangeNow_YaColocado_NoAnadePaso()
    {
        _documento.SetLayout(LayoutKind.HorizontalTree);
        var paso = _documento.History.UndoDescription;

        Assert.False(_documento.ArrangeNow());

        Assert.Equal(paso, _documento.History.UndoDescription);
    }

    [Fact]
    public void ArrangeNow_MapaMentalDescompensado_ReparteLosLadosEnUnPaso()
    {
        // Con la disposición elegida a mano (sin repartir), las ramas siguen en el lado en que estaban: todas a la derecha.
        _documento.History.Execute(new SetLayoutSettingsCommand(Mapa, Mapa.Layout with { Kind = LayoutKind.MindMap }));
        var centro = Rect(Mapa.Root).Center.X;

        Assert.True(_documento.ArrangeNow());

        Assert.Contains(Mapa.GetChildren(Mapa.Root.Id), n => Rect(n).Center.X < centro);
        Assert.Equal("Reorganizar el mapa", _documento.History.UndoDescription);
    }

    [Fact]
    public void EditLayoutSpacing_Aceptado_CambiaLaSeparacionYRecolocaEnUnPaso()
    {
        _documento.SetLayout(LayoutKind.VerticalTree);
        var colocado = Posiciones();
        _dialogos.EnSeparacion = editor =>
        {
            editor.Horizontal = 200;
            return true;
        };

        _documento.LayoutSpacingCommand.Execute(null);

        Assert.Equal(200, Mapa.Layout.HorizontalSpacing);
        Assert.True(_c.Position.X - _b.Position.X > colocado[_c.Id].X - colocado[_b.Id].X);
        Colocado();

        _documento.UndoCommand.Execute(null);

        Assert.Equal(LayoutSettings.DefaultHorizontalSpacing, Mapa.Layout.HorizontalSpacing);
        Assert.Equal(colocado, Posiciones());
    }

    [Fact]
    public void EditLayoutSpacing_Cancelado_NoCambiaNada()
    {
        var paso = _documento.History.UndoDescription;
        _dialogos.EnSeparacion = editor =>
        {
            editor.Horizontal = 200;
            return false;
        };

        _documento.EditLayoutSpacing();

        Assert.Equal(LayoutSettings.DefaultHorizontalSpacing, Mapa.Layout.HorizontalSpacing);
        Assert.Equal(paso, _documento.History.UndoDescription);
    }

    [Fact]
    public void Execute_Libre_NoMueveNada()
    {
        var antes = Posiciones();

        _documento.BeginEdit(_b.Id);
        _documento.CommitEdit("Un texto bastante más largo que antes");

        Assert.Equal(antes, Posiciones());
    }

    /// <summary>El ancho depende del texto, para que cambiar el texto cambie la disposición.</summary>
    private sealed class MedidorPorTexto : INodeMeasurer
    {
        public Size2D SizeOf(MindMap map, Node node) => Medir(node.Text);

        public Size2D SizeOfNewNode(MindMap map, string text, string nodeTypeId) => Medir(text);

        private static Size2D Medir(string text) => new(20 + (8 * text.Length), 30);
    }
}
