using System.IO;
using System.Windows.Input;
using SGMM.App.Services;
using SGMM.App.Shortcuts;
using SGMM.App.ViewModels;

namespace SGMM.App.Tests.ViewModels;

public sealed class ShortcutsViewModelTests : IDisposable
{
    private static readonly KeyChord CtrlG = new(Key.G, ModifierKeys.Control);
    private static readonly KeyChord CtrlShiftD = new(Key.D, ModifierKeys.Control | ModifierKeys.Shift);

    private readonly string _carpeta = Path.Combine(Path.GetTempPath(), "sgmm-pruebas-atajos", Guid.NewGuid().ToString("N"));
    private readonly KeyMap _mapa = new(CommandRegistry.CreateDefault());
    private readonly DialogosDePrueba _dialogos = new();
    private readonly KeyMapStore _almacen;
    private readonly ShortcutsViewModel _vm;
    private bool? _cerrada;

    public ShortcutsViewModelTests()
    {
        _almacen = new KeyMapStore(Path.Combine(_carpeta, "keymap.xml"));
        _vm = new ShortcutsViewModel(_mapa, _almacen, _dialogos);
        _vm.CloseRequested += (_, aceptada) => _cerrada = aceptada;
    }

    public void Dispose()
    {
        if (Directory.Exists(_carpeta))
        {
            Directory.Delete(_carpeta, recursive: true);
        }
    }

    private void Seleccionar(string comando)
    {
        _vm.SearchText = string.Empty;
        _vm.SelectedRow = _vm.Rows.Single(r => r.Id == comando);
    }

    [Theory]
    [InlineData("borrar", CommandIds.Delete)]
    [InlineData("CTRL+D", CommandIds.Duplicate)]
    [InlineData("vinculo", CommandIds.InsertLink)]
    [InlineData("espacio", CommandIds.ToggleFold)]
    public void SearchText_FiltraPorNombreYAtajoSinTildesNiMayusculas(string busqueda, string esperado)
    {
        _vm.SearchText = busqueda;

        Assert.Contains(_vm.Rows, r => r.Id == esperado);
        Assert.True(_vm.Rows.Count < CommandRegistry.CreateDefault().All.Count);
    }

    [Fact]
    public void SearchText_PorCategoria_MuestraTodosSusComandos()
    {
        _vm.SearchText = "navegacion";

        Assert.Equal(4, _vm.Rows.Count);
    }

    [Fact]
    public void SearchText_QuitaLaSeleccionSiDejaDeVerse()
    {
        Seleccionar(CommandIds.Delete);

        _vm.SearchText = "zoom que no existe";

        Assert.Empty(_vm.Rows);
        Assert.Null(_vm.SelectedRow);
    }

    [Fact]
    public void CapturedChord_EnUso_AvisaDelConflicto()
    {
        Seleccionar(CommandIds.Duplicate);

        _vm.CapturedChord = CtrlG;

        Assert.True(_vm.CaptureIsWarning);
        Assert.Contains("Agrupar", _vm.CaptureMessage, StringComparison.Ordinal);
        Assert.True(_vm.CanAssign);
    }

    [Fact]
    public void CapturedChord_Reservado_NoSePuedeAsignar()
    {
        Seleccionar(CommandIds.Duplicate);

        _vm.CapturedChord = new KeyChord(Key.F4, ModifierKeys.Alt);

        Assert.True(_vm.CaptureIsWarning);
        Assert.False(_vm.CanAssign);
        Assert.False(_vm.AssignCommand.CanExecute(null));
    }

    [Fact]
    public void CapturedChord_Libre_LoIndica()
    {
        Seleccionar(CommandIds.Duplicate);

        _vm.CapturedChord = CtrlShiftD;

        Assert.False(_vm.CaptureIsWarning);
        Assert.Equal("Ctrl+Mayús+D", _vm.CapturedText);
        Assert.Equal("Este atajo está libre.", _vm.CaptureMessage);
    }

    [Fact]
    public void Assign_ConConflicto_QuitaElAtajoAlOtroPeroNoTocaElMapaHastaAceptar()
    {
        Seleccionar(CommandIds.Duplicate);
        _vm.CapturedChord = CtrlG;

        _vm.AssignCommand.Execute(null);

        Assert.Equal("Ctrl+G", _vm.Rows.Single(r => r.Id == CommandIds.Duplicate).ShortcutsText);
        Assert.Equal(string.Empty, _vm.Rows.Single(r => r.Id == CommandIds.Group).ShortcutsText);
        Assert.Contains("Agrupar", _vm.LastChange, StringComparison.Ordinal);
        Assert.Equal("Ctrl+D", _mapa.GetDisplayText(CommandIds.Duplicate));

        _vm.AcceptCommand.Execute(null);

        Assert.True(_cerrada);
        Assert.Equal("Ctrl+G", _mapa.GetDisplayText(CommandIds.Duplicate));
        Assert.Empty(_mapa.GetChords(CommandIds.Group));
        Assert.Equal("Ctrl+G", _almacen.Load(_mapa.Registry).GetDisplayText(CommandIds.Duplicate));
    }

    [Fact]
    public void Cancel_NoCambiaElMapaNiGuarda()
    {
        Seleccionar(CommandIds.Duplicate);
        _vm.CapturedChord = CtrlShiftD;
        _vm.AssignCommand.Execute(null);

        _vm.CancelCommand.Execute(null);

        Assert.False(_cerrada);
        Assert.Equal("Ctrl+D", _mapa.GetDisplayText(CommandIds.Duplicate));
        Assert.False(File.Exists(_almacen.Path));
    }

    [Fact]
    public void AddAlternative_RemoveYReset_CambianLosAtajosDelComando()
    {
        Seleccionar(CommandIds.AddChild);
        _vm.CapturedChord = new KeyChord(Key.Insert);

        _vm.AddAlternativeCommand.Execute(null);
        Assert.Equal("Tab, Insert", _vm.SelectionShortcuts);
        Assert.Equal("Personalizado", _vm.SelectedRow!.Status);

        _vm.RemoveCommand.Execute(null);
        Assert.Equal("(sin atajo)", _vm.SelectionShortcuts);

        _vm.ResetCommand.Execute(null);
        Assert.Equal("Tab", _vm.SelectionShortcuts);
        Assert.Equal(string.Empty, _vm.SelectedRow.Status);
    }

    [Fact]
    public void ResetAll_PideConfirmacion()
    {
        Seleccionar(CommandIds.Duplicate);
        _vm.CapturedChord = CtrlShiftD;
        _vm.AssignCommand.Execute(null);

        _dialogos.Respuesta = false;
        _vm.ResetAllCommand.Execute(null);
        Assert.Equal("Ctrl+Mayús+D", _vm.SelectionShortcuts);

        _dialogos.Respuesta = true;
        _vm.ResetAllCommand.Execute(null);
        Assert.Equal("Ctrl+D", _vm.SelectionShortcuts);
    }

    [Fact]
    public void Rows_LasFuncionesFuturasLoIndican()
    {
        Assert.Equal("Disponible en una versión posterior", _vm.Rows.Single(r => r.Id == CommandIds.Print).Status);
    }

    private sealed class DialogosDePrueba : IDialogService
    {
        public bool Respuesta { get; set; } = true;

        public string? AskOpenPath() => null;

        public string? AskSavePath(string suggestedFileName, string? initialDirectory) => null;

        public SaveChangesAnswer AskSaveChanges(string documentName) => SaveChangesAnswer.Cancel;

        public bool Confirm(string message) => Respuesta;

        public void ShowError(string message) => throw new InvalidOperationException(message);

        public void ShowInfo(string title, string message)
        {
        }

        public void ShowKeyboardShortcuts(ShortcutsViewModel viewModel)
        {
        }
    }
}
