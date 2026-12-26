using SGMM.App.Mvvm;
using SGMM.App.Services;
using SGMM.Core.Styles;

namespace SGMM.App.ViewModels;

/// <summary>
/// Ventana Formato &gt; Configuración general: fondo del lienzo (color y cuadrícula), tema de la
/// interfaz y color de selección. Trabaja sobre una copia: al aceptar, <see cref="ToSettings"/> da la
/// configuración nueva.
/// </summary>
public sealed class GeneralSettingsViewModel : ObservableObject
{
    private readonly GeneralSettings _original;
    private bool _gridVisible;
    private double _gridSpacing;
    private MenuTheme _theme;

    /// <summary>Crea la ventana con la configuración actual.</summary>
    /// <param name="settings">Configuración del mapa.</param>
    /// <param name="dialogs">Diálogos (para elegir colores).</param>
    public GeneralSettingsViewModel(GeneralSettings settings, IDialogService dialogs)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(dialogs);
        _original = settings;
        _gridVisible = settings.Grid.IsVisible;
        _gridSpacing = settings.Grid.Spacing;
        _theme = settings.MenuTheme;
        Background = new ColorPropertyViewModel("Fondo del lienzo", settings.Background, dialogs);
        GridColor = new ColorPropertyViewModel("Color de la cuadrícula", settings.Grid.Color, dialogs);
        SelectionColor = new ColorPropertyViewModel("Color de selección", settings.SelectionColor, dialogs);
        AcceptCommand = new RelayCommand(() => CloseRequested?.Invoke(this, true));
        CancelCommand = new RelayCommand(() => CloseRequested?.Invoke(this, false));
        ResetCommand = new RelayCommand(Reset);
    }

    /// <summary>Pide a la vista que se cierre: <see langword="true"/> si se acepta.</summary>
    public event EventHandler<bool>? CloseRequested;

    /// <summary>Temas de la interfaz.</summary>
    public static IReadOnlyList<Option<MenuTheme>> Themes => StyleOptions.Themes;

    /// <summary>Color de fondo del lienzo.</summary>
    public ColorPropertyViewModel Background { get; }

    /// <summary>Si se dibuja la cuadrícula.</summary>
    public bool GridVisible { get => _gridVisible; set => SetProperty(ref _gridVisible, value); }

    /// <summary>Separación de las líneas de la cuadrícula.</summary>
    public double GridSpacing { get => _gridSpacing; set => SetProperty(ref _gridSpacing, value); }

    /// <summary>Color de las líneas de la cuadrícula.</summary>
    public ColorPropertyViewModel GridColor { get; }

    /// <summary>Tema claro u oscuro de la interfaz.</summary>
    public MenuTheme Theme { get => _theme; set => SetProperty(ref _theme, value); }

    /// <summary>Color del resalte de los nodos seleccionados.</summary>
    public ColorPropertyViewModel SelectionColor { get; }

    /// <summary>Acepta los cambios.</summary>
    public RelayCommand AcceptCommand { get; }

    /// <summary>Descarta los cambios.</summary>
    public RelayCommand CancelCommand { get; }

    /// <summary>Vuelve a los valores predeterminados (sin aplicarlos hasta aceptar).</summary>
    public RelayCommand ResetCommand { get; }

    /// <summary>Configuración con los valores actuales (la separación de la cuadrícula se acota entre 4 y 500).</summary>
    public GeneralSettings ToSettings() => _original with
    {
        Background = Background.Color,
        Grid = _original.Grid with
        {
            IsVisible = GridVisible,
            Spacing = double.IsFinite(GridSpacing) ? Math.Clamp(GridSpacing, 4, 500) : _original.Grid.Spacing,
            Color = GridColor.Color,
        },
        MenuTheme = Theme,
        SelectionColor = SelectionColor.Color,
    };

    private void Reset()
    {
        var defaults = new GeneralSettings();
        Background.Color = defaults.Background;
        GridVisible = defaults.Grid.IsVisible;
        GridSpacing = defaults.Grid.Spacing;
        GridColor.Color = defaults.Grid.Color;
        Theme = defaults.MenuTheme;
        SelectionColor.Color = defaults.SelectionColor;
    }
}
