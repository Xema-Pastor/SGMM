using System.Windows.Input;
using SGMM.App.Shortcuts;

namespace SGMM.App.Tests.Shortcuts;

public class KeyMapTests
{
    private static readonly KeyChord CtrlD = new(Key.D, ModifierKeys.Control);
    private static readonly KeyChord CtrlG = new(Key.G, ModifierKeys.Control);
    private static readonly KeyChord CtrlShiftD = new(Key.D, ModifierKeys.Control | ModifierKeys.Shift);
    private static readonly KeyChord Insert = new(Key.Insert);
    private static readonly KeyChord Tab = new(Key.Tab);

    private readonly KeyMap _mapa = new(CommandRegistry.CreateDefault());

    [Fact]
    public void Constructor_EmpiezaConLosAtajosPorDefecto()
    {
        Assert.Equal(CommandIds.Duplicate, _mapa.FindCommand(CtrlD));
        Assert.Equal("Ctrl+D", _mapa.GetDisplayText(CommandIds.Duplicate));
        Assert.Equal(string.Empty, _mapa.GetDisplayText(CommandIds.About));
        Assert.Null(_mapa.FindCommand(CtrlShiftD));
        Assert.Empty(_mapa.GetCustomizations());
    }

    [Fact]
    public void Assign_AtajoDeOtroComando_SeLoQuitaYLoDevuelve()
    {
        var perdedor = _mapa.Assign(CommandIds.Duplicate, CtrlG, replace: true);

        Assert.Equal(CommandIds.Group, perdedor);
        Assert.Equal([CtrlG], _mapa.GetChords(CommandIds.Duplicate));
        Assert.Empty(_mapa.GetChords(CommandIds.Group));
        Assert.Null(_mapa.FindCommand(CtrlD));
        Assert.Equal(CommandIds.Duplicate, _mapa.FindCommand(CtrlG));
    }

    [Fact]
    public void Assign_ComoAlternativo_ConservaLosQueTenia()
    {
        var perdedor = _mapa.Assign(CommandIds.AddChild, Insert, replace: false);

        Assert.Null(perdedor);
        Assert.Equal([Tab, Insert], _mapa.GetChords(CommandIds.AddChild));
        Assert.Equal("Tab", _mapa.GetDisplayText(CommandIds.AddChild));
        Assert.True(_mapa.IsCustomized(CommandIds.AddChild));
    }

    [Fact]
    public void Assign_ElMismoAtajoQueYaTiene_NoQuitaNadaAOtro()
    {
        Assert.Null(_mapa.Assign(CommandIds.Duplicate, CtrlD, replace: false));
        Assert.Equal([CtrlD], _mapa.GetChords(CommandIds.Duplicate));
        Assert.False(_mapa.IsCustomized(CommandIds.Duplicate));
    }

    [Fact]
    public void Assign_AtajoReservado_LanzaExcepcionYNoCambiaNada()
    {
        Assert.Throws<ArgumentException>(() => _mapa.Assign(CommandIds.Duplicate, new KeyChord(Key.Escape), replace: true));
        Assert.Equal([CtrlD], _mapa.GetChords(CommandIds.Duplicate));
    }

    [Fact]
    public void Assign_ComandoDesconocido_LanzaExcepcion()
    {
        Assert.Throws<KeyNotFoundException>(() => _mapa.Assign("NoExiste", CtrlShiftD, replace: true));
    }

    [Fact]
    public void Clear_DejaElComandoSinAtajos()
    {
        _mapa.Clear(CommandIds.Redo);

        Assert.Empty(_mapa.GetChords(CommandIds.Redo));
        Assert.Equal([KeyValuePair.Create(CommandIds.Redo, (IReadOnlyList<KeyChord>)[])], _mapa.GetCustomizations(), new PersonalizacionIgual());
    }

    [Fact]
    public void Reset_RecuperaElAtajoYSeLoQuitaAQuienLoTenga()
    {
        _mapa.Assign(CommandIds.Duplicate, CtrlShiftD, replace: true);
        _mapa.Assign(CommandIds.Save, CtrlD, replace: false);

        var perdedores = _mapa.Reset(CommandIds.Duplicate);

        Assert.Equal([CommandIds.Save], perdedores);
        Assert.Equal([CtrlD], _mapa.GetChords(CommandIds.Duplicate));
        Assert.Equal([new KeyChord(Key.S, ModifierKeys.Control)], _mapa.GetChords(CommandIds.Save));
        Assert.Null(_mapa.FindCommand(CtrlShiftD));
    }

    [Fact]
    public void ResetAll_VuelveALosAtajosPorDefecto()
    {
        _mapa.Assign(CommandIds.Duplicate, CtrlG, replace: true);
        _mapa.Clear(CommandIds.Delete);

        _mapa.ResetAll();

        Assert.Empty(_mapa.GetCustomizations());
        Assert.Equal(CommandIds.Group, _mapa.FindCommand(CtrlG));
    }

    [Fact]
    public void Load_LosCambiosGananALosAtajosPorDefectoDeOtros()
    {
        _mapa.Load(
        [
            KeyValuePair.Create(CommandIds.Save, (IReadOnlyList<KeyChord>)[CtrlD]),
            KeyValuePair.Create("NoExiste", (IReadOnlyList<KeyChord>)[CtrlShiftD]),
            KeyValuePair.Create(CommandIds.Print, (IReadOnlyList<KeyChord>)[]),
        ]);

        Assert.Equal([CtrlD], _mapa.GetChords(CommandIds.Save));
        Assert.Empty(_mapa.GetChords(CommandIds.Duplicate));
        Assert.Empty(_mapa.GetChords(CommandIds.Print));
        Assert.Null(_mapa.FindCommand(CtrlShiftD));
        Assert.Equal(CommandIds.Group, _mapa.FindCommand(CtrlG));
    }

    [Fact]
    public void Load_DosCambiosConElMismoAtajo_SeQuedaElPrimeroDelRegistro()
    {
        _mapa.Load(
        [
            KeyValuePair.Create(CommandIds.About, (IReadOnlyList<KeyChord>)[CtrlShiftD]),
            KeyValuePair.Create(CommandIds.New, (IReadOnlyList<KeyChord>)[CtrlShiftD]),
        ]);

        Assert.Equal(CommandIds.New, _mapa.FindCommand(CtrlShiftD));
        Assert.Empty(_mapa.GetChords(CommandIds.About));
    }

    [Fact]
    public void Load_IgnoraLasCombinacionesReservadas()
    {
        _mapa.Load([KeyValuePair.Create(CommandIds.Delete, (IReadOnlyList<KeyChord>)[new KeyChord(Key.Escape), Insert])]);

        Assert.Equal([Insert], _mapa.GetChords(CommandIds.Delete));
    }

    [Fact]
    public void Clone_EsIndependiente()
    {
        var copia = _mapa.Clone();
        copia.Assign(CommandIds.Duplicate, CtrlShiftD, replace: true);

        Assert.Equal([CtrlD], _mapa.GetChords(CommandIds.Duplicate));

        _mapa.CopyFrom(copia);
        Assert.Equal([CtrlShiftD], _mapa.GetChords(CommandIds.Duplicate));
    }

    [Fact]
    public void CopyFrom_OtroRegistro_LanzaExcepcion()
    {
        Assert.Throws<ArgumentException>(() => _mapa.CopyFrom(new KeyMap(CommandRegistry.CreateDefault())));
    }

    [Fact]
    public void Changed_SeLanzaAlCambiarUnAtajo()
    {
        var avisos = 0;
        _mapa.Changed += (_, _) => avisos++;

        _mapa.Assign(CommandIds.About, CtrlShiftD, replace: true);
        _mapa.Clear(CommandIds.About);
        _mapa.Clear(CommandIds.About);

        Assert.Equal(2, avisos);
    }

    private sealed class PersonalizacionIgual : IEqualityComparer<KeyValuePair<string, IReadOnlyList<KeyChord>>>
    {
        public bool Equals(KeyValuePair<string, IReadOnlyList<KeyChord>> x, KeyValuePair<string, IReadOnlyList<KeyChord>> y) =>
            x.Key == y.Key && x.Value.SequenceEqual(y.Value);

        public int GetHashCode(KeyValuePair<string, IReadOnlyList<KeyChord>> obj) => obj.Key.GetHashCode(StringComparison.Ordinal);
    }
}
