using SGMM.App.Mvvm;
using SGMM.App.Services;

namespace SGMM.App.ViewModels;

/// <summary>
/// ViewModel de la ventana Herramientas &gt; Opciones: preferencias del usuario que no dependen del mapa
/// (las de las imágenes, la recuperación automática y las opciones experimentales). Quien la abre guarda <see cref="ToPreferences"/> si el usuario acepta.
/// </summary>
public sealed class OptionsViewModel : ObservableObject
{
    private readonly AppPreferences _original;
    private double _maxImageSizeMb;
    private double _imageInsertSide;
    private bool _experimentalFlowchartShapes;
    private bool _autoSaveEnabled;
    private int _autoSaveMinutes;

    /// <summary>Crea el ViewModel con las preferencias actuales.</summary>
    /// <param name="preferences">Preferencias actuales.</param>
    public OptionsViewModel(AppPreferences preferences)
    {
        ArgumentNullException.ThrowIfNull(preferences);
        _original = preferences;
        _maxImageSizeMb = preferences.MaxImageSizeMb;
        _imageInsertSide = preferences.ImageInsertSide;
        _experimentalFlowchartShapes = preferences.ExperimentalFlowchartShapes;
        _autoSaveEnabled = preferences.AutoSaveMinutes > 0;
        _autoSaveMinutes = preferences.AutoSaveMinutes > 0 ? preferences.AutoSaveMinutes : AppPreferences.DefaultAutoSaveMinutes;
        AcceptCommand = new RelayCommand(() => CloseRequested?.Invoke(this, true), () => IsValid);
        CancelCommand = new RelayCommand(() => CloseRequested?.Invoke(this, false));
        ResetCommand = new RelayCommand(() =>
        {
            MaxImageSizeMb = AppPreferences.DefaultMaxImageSizeMb;
            ImageInsertSide = AppPreferences.DefaultImageInsertSide;
            ExperimentalFlowchartShapes = false;
            AutoSaveEnabled = true;
            AutoSaveMinutes = AppPreferences.DefaultAutoSaveMinutes;
        });
    }

    /// <summary>Pide a la vista que se cierre; el argumento indica si el usuario acepta.</summary>
    public event EventHandler<bool>? CloseRequested;

    /// <summary>Límite del tamaño de las imágenes, en megabytes.</summary>
    public double MaxImageSizeMb
    {
        get => _maxImageSizeMb;
        set
        {
            if (SetProperty(ref _maxImageSizeMb, value))
            {
                RelayCommand.RaiseCanExecuteChanged();
            }
        }
    }

    /// <summary>Lado mayor con el que se insertan las imágenes, en puntos.</summary>
    public double ImageInsertSide
    {
        get => _imageInsertSide;
        set
        {
            if (SetProperty(ref _imageInsertSide, value))
            {
                RelayCommand.RaiseCanExecuteChanged();
            }
        }
    }

    /// <summary>Si se guarda una copia de recuperación de los mapas con cambios sin guardar.</summary>
    public bool AutoSaveEnabled
    {
        get => _autoSaveEnabled;
        set
        {
            if (SetProperty(ref _autoSaveEnabled, value))
            {
                RelayCommand.RaiseCanExecuteChanged();
            }
        }
    }

    /// <summary>Minutos entre copias de recuperación (de 1 a <see cref="AppPreferences.MaxAutoSaveMinutes"/>).</summary>
    public int AutoSaveMinutes
    {
        get => _autoSaveMinutes;
        set
        {
            if (SetProperty(ref _autoSaveMinutes, value))
            {
                RelayCommand.RaiseCanExecuteChanged();
            }
        }
    }

    /// <summary>Opción experimental: biblioteca de formas de diagrama de flujo (vale al reiniciar).</summary>
    public bool ExperimentalFlowchartShapes
    {
        get => _experimentalFlowchartShapes;
        set
        {
            if (SetProperty(ref _experimentalFlowchartShapes, value))
            {
                OnPropertyChanged(nameof(RestartRequired));
            }
        }
    }

    /// <summary>Si alguna opción cambiada solo vale después de reiniciar la aplicación.</summary>
    public bool RestartRequired => ExperimentalFlowchartShapes != _original.ExperimentalFlowchartShapes;

    /// <summary>Si los valores están dentro de sus límites.</summary>
    public bool IsValid =>
        double.IsFinite(MaxImageSizeMb) && MaxImageSizeMb >= AppPreferences.MinMaxImageSizeMb && MaxImageSizeMb <= AppPreferences.MaxMaxImageSizeMb
        && double.IsFinite(ImageInsertSide) && ImageInsertSide >= 16 && ImageInsertSide <= 2000
        && (!AutoSaveEnabled || (AutoSaveMinutes >= 1 && AutoSaveMinutes <= AppPreferences.MaxAutoSaveMinutes));

    /// <summary>Acepta (solo con valores válidos).</summary>
    public RelayCommand AcceptCommand { get; }

    /// <summary>Cierra sin cambios.</summary>
    public RelayCommand CancelCommand { get; }

    /// <summary>Vuelve a los valores por defecto.</summary>
    public RelayCommand ResetCommand { get; }

    /// <summary>Preferencias con los valores elegidos.</summary>
    public AppPreferences ToPreferences() =>
        (_original with
        {
            MaxImageSizeMb = MaxImageSizeMb,
            ImageInsertSide = ImageInsertSide,
            ExperimentalFlowchartShapes = ExperimentalFlowchartShapes,
            AutoSaveMinutes = AutoSaveEnabled ? AutoSaveMinutes : 0,
        }).Normalized();
}
