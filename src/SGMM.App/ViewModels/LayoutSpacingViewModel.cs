using SGMM.App.Mvvm;
using SGMM.Core.Model;

namespace SGMM.App.ViewModels;

/// <summary>
/// ViewModel del diálogo Disposición &gt; Separación: separación horizontal y vertical entre nodos.
/// No cambia el mapa: quien lo abre lee <see cref="ToSettings"/> si el usuario acepta.
/// </summary>
public sealed class LayoutSpacingViewModel : ObservableObject
{
    private readonly LayoutSettings _original;
    private double _horizontal;
    private double _vertical;

    /// <summary>Crea el ViewModel con la disposición actual del mapa.</summary>
    /// <param name="settings">Disposición actual.</param>
    public LayoutSpacingViewModel(LayoutSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _original = settings;
        _horizontal = settings.HorizontalSpacing;
        _vertical = settings.VerticalSpacing;
        AcceptCommand = new RelayCommand(() => CloseRequested?.Invoke(this, true), () => IsValid(Horizontal) && IsValid(Vertical));
        CancelCommand = new RelayCommand(() => CloseRequested?.Invoke(this, false));
        ResetCommand = new RelayCommand(() =>
        {
            Horizontal = LayoutSettings.DefaultHorizontalSpacing;
            Vertical = LayoutSettings.DefaultVerticalSpacing;
        });
    }

    /// <summary>Pide a la vista que se cierre; el argumento indica si el usuario acepta.</summary>
    public event EventHandler<bool>? CloseRequested;

    /// <summary>Valor máximo de cada separación.</summary>
    public static double Maximum => LayoutSettings.MaxSpacing;

    /// <summary>Separación horizontal entre nodos, en unidades del lienzo.</summary>
    public double Horizontal
    {
        get => _horizontal;
        set
        {
            if (SetProperty(ref _horizontal, value))
            {
                RelayCommand.RaiseCanExecuteChanged();
            }
        }
    }

    /// <summary>Separación vertical entre nodos, en unidades del lienzo.</summary>
    public double Vertical
    {
        get => _vertical;
        set
        {
            if (SetProperty(ref _vertical, value))
            {
                RelayCommand.RaiseCanExecuteChanged();
            }
        }
    }

    /// <summary>Acepta (solo con valores entre 0 y <see cref="Maximum"/>).</summary>
    public RelayCommand AcceptCommand { get; }

    /// <summary>Cierra sin cambios.</summary>
    public RelayCommand CancelCommand { get; }

    /// <summary>Vuelve a las separaciones por defecto.</summary>
    public RelayCommand ResetCommand { get; }

    /// <summary>La disposición del mapa con las separaciones elegidas (el tipo no cambia).</summary>
    public LayoutSettings ToSettings() =>
        (_original with { HorizontalSpacing = Horizontal, VerticalSpacing = Vertical }).Normalized();

    private static bool IsValid(double value) => double.IsFinite(value) && value >= 0 && value <= LayoutSettings.MaxSpacing;
}
