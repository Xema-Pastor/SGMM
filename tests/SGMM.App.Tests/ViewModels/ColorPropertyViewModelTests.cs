using SGMM.App.ViewModels;
using SGMM.Core.Styles;

namespace SGMM.App.Tests.ViewModels;

public sealed class ColorPropertyViewModelTests
{
    private readonly DialogosDePrueba _dialogos = new();

    [Theory]
    [InlineData("#005493", 0, 84, 147, 255)]
    [InlineData("005493", 0, 84, 147, 255)]
    [InlineData(" #00549380 ", 0, 84, 147, 128)]
    [InlineData("#ffffff00", 255, 255, 255, 0)]
    public void TryParse_CodigoValido_DevuelveElColor(string texto, byte r, byte g, byte b, byte a)
    {
        Assert.True(ColorPropertyViewModel.TryParse(texto, out var color));
        Assert.Equal(new ColorRgba(r, g, b, a), color);
    }

    [Theory]
    [InlineData("")]
    [InlineData("#12345")]
    [InlineData("#GGGGGG")]
    [InlineData("rojo")]
    [InlineData(null)]
    public void TryParse_CodigoNoValido_DevuelveFalso(string? texto)
    {
        Assert.False(ColorPropertyViewModel.TryParse(texto, out _));
    }

    [Fact]
    public void Format_ColorOpaco_SinCanalAlfa()
    {
        Assert.Equal("#005493", ColorPropertyViewModel.Format(new ColorRgba(0, 84, 147)));
        Assert.Equal("#00549380", ColorPropertyViewModel.Format(new ColorRgba(0, 84, 147, 128)));
    }

    [Fact]
    public void Hex_CodigoValido_CambiaElColorYAvisa()
    {
        var vm = new ColorPropertyViewModel("Fondo", ColorRgba.White, _dialogos);
        var avisos = 0;
        vm.Changed += (_, _) => avisos++;

        vm.Hex = "#D13438";

        Assert.Equal(new ColorRgba(209, 52, 56), vm.Color);
        Assert.False(vm.HasError);
        Assert.Equal(1, avisos);
    }

    [Fact]
    public void Hex_CodigoNoValido_ConservaElColorYMarcaElError()
    {
        var vm = new ColorPropertyViewModel("Fondo", ColorRgba.White, _dialogos);

        vm.Hex = "#D134";

        Assert.Equal(ColorRgba.White, vm.Color);
        Assert.True(vm.HasError);
    }

    [Fact]
    public void Color_AlAsignarlo_ActualizaElCodigoYQuitaElError()
    {
        var vm = new ColorPropertyViewModel("Fondo", ColorRgba.White, _dialogos) { Hex = "xx" };

        vm.Color = ColorRgba.Transparent;

        Assert.Equal("#00000000", vm.Hex);
        Assert.False(vm.HasError);
        Assert.True(vm.IsTransparent);
    }

    [Fact]
    public void PickCommand_ElUsuarioEligeUnColor_LoAplica()
    {
        var vm = new ColorPropertyViewModel("Fondo", ColorRgba.White, _dialogos);
        _dialogos.ColorElegido = new ColorRgba(1, 2, 3);

        vm.PickCommand.Execute(null);

        Assert.Equal(new ColorRgba(1, 2, 3), vm.Color);
    }

    [Fact]
    public void PickCommand_ElUsuarioCancela_NoCambiaNada()
    {
        var vm = new ColorPropertyViewModel("Fondo", ColorRgba.White, _dialogos);
        _dialogos.ColorElegido = null;

        vm.PickCommand.Execute(null);

        Assert.Equal(ColorRgba.White, vm.Color);
    }

    [Fact]
    public void SelectSwatchCommand_AplicaElColorDeLaPaleta()
    {
        var vm = new ColorPropertyViewModel("Fondo", ColorRgba.White, _dialogos);
        var muestra = ColorPropertyViewModel.Swatches.First(s => s.Name == "Rojo");

        vm.SelectSwatchCommand.Execute(muestra);

        Assert.Equal(muestra.Color, vm.Color);
    }
}
