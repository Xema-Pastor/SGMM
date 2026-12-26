using SGMM.App.ViewModels;
using SGMM.Core.Styles;

namespace SGMM.App.Tests.ViewModels;

public sealed class GeneralSettingsViewModelTests
{
    private readonly DialogosDePrueba _dialogos = new();

    [Fact]
    public void ToSettings_SinCambios_DevuelveLaMismaConfiguracion()
    {
        var original = new GeneralSettings { Grid = new GridSettings { IsVisible = true, Spacing = 30, SnapToGrid = true } };

        var vm = new GeneralSettingsViewModel(original, _dialogos);

        Assert.Equal(original, vm.ToSettings());
    }

    [Fact]
    public void ToSettings_ConCambios_LosRecoge()
    {
        var vm = new GeneralSettingsViewModel(new GeneralSettings(), _dialogos);

        vm.Background.Color = new ColorRgba(30, 30, 30);
        vm.GridVisible = true;
        vm.GridSpacing = 25;
        vm.GridColor.Color = new ColorRgba(60, 60, 60);
        vm.Theme = MenuTheme.Dark;
        vm.SelectionColor.Color = new ColorRgba(0, 200, 0);
        var resultado = vm.ToSettings();

        Assert.Equal(new ColorRgba(30, 30, 30), resultado.Background);
        Assert.True(resultado.Grid.IsVisible);
        Assert.Equal(25, resultado.Grid.Spacing);
        Assert.Equal(new ColorRgba(60, 60, 60), resultado.Grid.Color);
        Assert.Equal(MenuTheme.Dark, resultado.MenuTheme);
        Assert.Equal(new ColorRgba(0, 200, 0), resultado.SelectionColor);
    }

    [Theory]
    [InlineData(1, 4)]
    [InlineData(9000, 500)]
    [InlineData(double.NaN, 20)]
    public void ToSettings_SeparacionFueraDeRango_SeAcota(double separacion, double esperada)
    {
        var vm = new GeneralSettingsViewModel(new GeneralSettings(), _dialogos) { GridSpacing = separacion };

        Assert.Equal(esperada, vm.ToSettings().Grid.Spacing);
    }

    [Fact]
    public void ResetCommand_VuelveALosValoresPredeterminados()
    {
        var vm = new GeneralSettingsViewModel(
            new GeneralSettings { Background = ColorRgba.Black, MenuTheme = MenuTheme.Dark, SelectionColor = ColorRgba.White },
            _dialogos);

        vm.ResetCommand.Execute(null);

        Assert.Equal(new GeneralSettings(), vm.ToSettings());
    }
}
