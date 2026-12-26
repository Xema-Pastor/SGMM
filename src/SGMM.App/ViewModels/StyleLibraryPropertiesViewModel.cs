using SGMM.App.Mvvm;

namespace SGMM.App.ViewModels;

/// <summary>
/// ViewModel del diálogo Propiedades de una biblioteca de estilos (Formato &gt; Estilos): nombre y
/// descripción. No guarda nada: quien lo abre lee <see cref="Name"/> y <see cref="Description"/> si
/// el usuario acepta.
/// </summary>
public sealed class StyleLibraryPropertiesViewModel : ObservableObject
{
    private string _name;
    private string _description;

    /// <summary>Crea el ViewModel con los datos actuales de la biblioteca.</summary>
    /// <param name="name">Nombre actual.</param>
    /// <param name="description">Descripción actual; <see langword="null"/> si no tiene.</param>
    public StyleLibraryPropertiesViewModel(string name, string? description)
    {
        ArgumentNullException.ThrowIfNull(name);
        _name = name;
        _description = description ?? string.Empty;
        AcceptCommand = new RelayCommand(() => CloseRequested?.Invoke(this, true), () => !string.IsNullOrWhiteSpace(Name));
        CancelCommand = new RelayCommand(() => CloseRequested?.Invoke(this, false));
    }

    /// <summary>Pide a la vista que se cierre; el argumento indica si el usuario acepta.</summary>
    public event EventHandler<bool>? CloseRequested;

    /// <summary>Nombre de la biblioteca.</summary>
    public string Name
    {
        get => _name;
        set
        {
            if (SetProperty(ref _name, value ?? string.Empty))
            {
                RelayCommand.RaiseCanExecuteChanged();
            }
        }
    }

    /// <summary>Descripción; vacía si no tiene.</summary>
    public string Description
    {
        get => _description;
        set => SetProperty(ref _description, value ?? string.Empty);
    }

    /// <summary>Acepta los cambios (solo con un nombre no vacío).</summary>
    public RelayCommand AcceptCommand { get; }

    /// <summary>Cierra sin cambios.</summary>
    public RelayCommand CancelCommand { get; }
}
