using SGMM.App.ViewModels;
using SGMM.Core.Model;

namespace SGMM.App.Tests.ViewModels;

public sealed class LayoutSpacingViewModelTests
{
    [Fact]
    public void Constructor_TomaLasSeparacionesDelMapa()
    {
        var editor = new LayoutSpacingViewModel(new LayoutSettings { Kind = LayoutKind.Radial, HorizontalSpacing = 80, VerticalSpacing = 12 });

        Assert.Equal(80, editor.Horizontal);
        Assert.Equal(12, editor.Vertical);
    }

    [Fact]
    public void ToSettings_ConservaLaDisposicionYCambiaLasSeparaciones()
    {
        var editor = new LayoutSpacingViewModel(new LayoutSettings { Kind = LayoutKind.Radial })
        {
            Horizontal = 70,
            Vertical = 0,
        };

        Assert.Equal(new LayoutSettings { Kind = LayoutKind.Radial, HorizontalSpacing = 70, VerticalSpacing = 0 }, editor.ToSettings());
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(501)]
    [InlineData(double.NaN)]
    public void AcceptCommand_ValorFueraDeRango_NoSePuedeEjecutar(double valor)
    {
        var editor = new LayoutSpacingViewModel(new LayoutSettings()) { Vertical = valor };

        Assert.False(editor.AcceptCommand.CanExecute(null));
    }

    [Fact]
    public void ResetCommand_VuelveALasSeparacionesPorDefecto()
    {
        var editor = new LayoutSpacingViewModel(new LayoutSettings { HorizontalSpacing = 300, VerticalSpacing = 300 });

        editor.ResetCommand.Execute(null);

        Assert.Equal(LayoutSettings.DefaultHorizontalSpacing, editor.Horizontal);
        Assert.Equal(LayoutSettings.DefaultVerticalSpacing, editor.Vertical);
        Assert.True(editor.AcceptCommand.CanExecute(null));
    }
}
