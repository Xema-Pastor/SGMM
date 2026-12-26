using SGMM.App.ViewModels;
using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.App.Tests.ViewModels;

/// <summary>Sección «Formato de la selección» del panel Propiedades.</summary>
public sealed class SelectionFormatViewModelTests : IDisposable
{
    private static readonly ColorRgba Rojo = new(200, 0, 0);

    private readonly DialogosDePrueba _dialogos = new();
    private readonly DocumentViewModel _documento;
    private readonly SelectionFormatViewModel _formato;
    private readonly Node _a;
    private readonly Node _b;
    private readonly Connector _conexion;

    public SelectionFormatViewModelTests()
    {
        _documento = new DocumentViewModel(MindMap.Create("Mapa", "Pruebas"), null, null, new MedidorFijo(), _dialogos);
        _a = Hijo("A");
        _b = Hijo("B");
        var comando = new AddFreeConnectorCommand(Mapa, _a.Id, _b.Id);
        _documento.History.Execute(comando);
        _conexion = comando.CreatedConnector!;
        _formato = new SelectionFormatViewModel(_documento, StyleOptions.Minimal, _dialogos);
    }

    public void Dispose() => _formato.Dispose();

    private MindMap Mapa => _documento.Map;

    private Node Hijo(string texto)
    {
        var comando = new AddChildNodeCommand(Mapa, Mapa.Root.Id, texto, new Point2D(0, 0));
        _documento.History.Execute(comando);
        return comando.CreatedNode!;
    }

    [Fact]
    public void SinSeleccion_NoMuestraControlesYLoExplica()
    {
        Assert.False(_formato.IsNodeFormat);
        Assert.False(_formato.IsConnectorFormat);
        Assert.Contains("Seleccione", _formato.Hint, StringComparison.Ordinal);
        Assert.False(_documento.ClearStyleOverridesCommand.CanExecute(null));
    }

    [Fact]
    public void AlSeleccionarNodo_MuestraSuEstiloEfectivo()
    {
        var pasos = _documento.UndoHeader;

        _documento.SetSelection([_a.Id], additive: false);

        var estilo = Mapa.GetEffectiveStyle(_a.Id);
        Assert.True(_formato.IsNodeFormat);
        Assert.False(_formato.IsConnectorFormat);
        Assert.Equal(estilo.Fill, _formato.Fill.Color);
        Assert.Equal(estilo.Shape, _formato.Shape);
        Assert.Equal(estilo.FontSize, _formato.FontSize);
        Assert.Equal(estilo.IsBold, _formato.IsBold);
        Assert.Equal(pasos, _documento.UndoHeader);
    }

    [Fact]
    public void CambiarRelleno_VariosNodos_UnPasoDeDeshacerSinCambiarElTipo()
    {
        _documento.SetSelection([_a.Id, _b.Id], additive: false);

        _formato.Fill.Color = Rojo;

        Assert.Equal(Rojo, Mapa.GetEffectiveStyle(_a.Id).Fill);
        Assert.Equal(Rojo, Mapa.GetEffectiveStyle(_b.Id).Fill);
        Assert.Equal(BuiltInStyleIds.MainNode, _a.NodeTypeId);
        Assert.Equal("_Deshacer: Cambiar el relleno", _documento.UndoHeader);
        Assert.True(_documento.ClearStyleOverridesCommand.CanExecute(null));
        Assert.Contains("cambios de formato", _formato.Hint, StringComparison.Ordinal);

        _documento.UndoCommand.Execute(null);

        Assert.Null(_a.StyleOverride);
        Assert.Null(_b.StyleOverride);
        Assert.Equal(Mapa.GetEffectiveStyle(_a.Id).Fill, _formato.Fill.Color);
    }

    [Fact]
    public void CambiarVariasPropiedades_SeAcumulanEnLosCambiosLocales()
    {
        _documento.SetSelection([_a.Id], additive: false);

        _formato.IsBold = !_formato.IsBold;
        _formato.FontSize = 20;
        _formato.Shape = ShapeIds.Ellipse;
        _formato.BorderThickness = 3;

        Assert.Equal(20, _a.StyleOverride!.FontSize);
        Assert.Equal(ShapeIds.Ellipse, _a.StyleOverride.Shape);
        Assert.Equal(3, _a.StyleOverride.BorderThickness);
        Assert.NotNull(_a.StyleOverride.IsBold);
    }

    [Fact]
    public void ValoresFueraDeRango_SeAcotan()
    {
        _documento.SetSelection([_a.Id], additive: false);

        _formato.FontSize = 1000;
        _formato.BorderThickness = -5;

        Assert.Equal(NodeTypeEditorItem.MaxFontSize, _a.StyleOverride!.FontSize);
        Assert.Equal(0, _a.StyleOverride.BorderThickness);
    }

    [Fact]
    public void QuitarCambiosDeFormato_VuelveAlTipoYSeDeshace()
    {
        _documento.SetSelection([_a.Id], additive: false);
        _formato.Fill.Color = Rojo;
        _formato.IsItalic = true;

        _documento.ClearStyleOverridesCommand.Execute(null);

        Assert.Null(_a.StyleOverride);
        Assert.Equal("_Deshacer: Quitar los cambios de formato", _documento.UndoHeader);
        Assert.False(_documento.ClearStyleOverridesCommand.CanExecute(null));
        Assert.False(_formato.IsItalic);

        _documento.UndoCommand.Execute(null);

        Assert.Equal(Rojo, _a.StyleOverride!.Fill);
        Assert.True(_formato.IsItalic);
    }

    [Fact]
    public void ConectorSeleccionado_CambiaSuColorYSusTerminaciones()
    {
        _documento.SelectConnectorOnly(_conexion.Id);

        Assert.True(_formato.IsConnectorFormat);
        Assert.False(_formato.IsNodeFormat);
        Assert.Equal(Mapa.GetEffectiveStyle(_conexion).EndCap, _formato.EndCap);

        _formato.LineColor.Color = Rojo;
        _formato.StartCap = LineCap.Diamond;
        _formato.LineThickness = 4;
        _formato.LineStyle = LineStyle.Dotted;

        Assert.Equal(new ConnectorStyleOverride { Color = Rojo, StartCap = LineCap.Diamond, Thickness = 4, LineStyle = LineStyle.Dotted }, _conexion.StyleOverride);
        Assert.Equal(BuiltInStyleIds.FreeConnector, _conexion.ConnectorTypeId);

        _documento.ClearStyleOverridesCommand.Execute(null);

        Assert.Null(_conexion.StyleOverride);
    }

    [Fact]
    public void ElMismoValor_NoDejaPasoDeDeshacer()
    {
        _documento.SetSelection([_a.Id], additive: false);
        var pasos = _documento.UndoHeader;

        Assert.False(_documento.ApplyNodeStyleOverride(o => o, "Nada"));

        Assert.Equal(pasos, _documento.UndoHeader);
    }

    [Fact]
    public void CambiarSeleccion_ActualizaLosValoresSinCrearPasos()
    {
        _documento.SetSelection([_a.Id], additive: false);
        _formato.Fill.Color = Rojo;
        var pasos = _documento.UndoHeader;

        _documento.SetSelection([_b.Id], additive: false);

        Assert.Equal(Mapa.GetEffectiveStyle(_b.Id).Fill, _formato.Fill.Color);
        Assert.Null(_b.StyleOverride);
        Assert.Equal(pasos, _documento.UndoHeader);

        _documento.SetSelection([_a.Id], additive: false);

        Assert.Equal(Rojo, _formato.Fill.Color);
    }

    [Fact]
    public void Dispose_DejaDeSeguirAlDocumento()
    {
        _documento.SetSelection([_a.Id], additive: false);
        _formato.Fill.Color = Rojo;

        _formato.Dispose();
        _documento.SetSelection([_b.Id], additive: false);

        Assert.Equal(Rojo, _formato.Fill.Color);
    }
}
