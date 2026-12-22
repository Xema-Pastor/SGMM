using SGMM.App.Mvvm;

namespace SGMM.App.ViewModels;

/// <summary>
/// ViewModel de la ventana principal.
/// </summary>
public sealed class MainViewModel : ObservableObject
{
    private string _title = "SGMM - Sistema de Gestión de Mapas Mentales";

    /// <summary>Título de la ventana.</summary>
    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    /// <summary>Texto provisional mostrado en el lienzo vacío.</summary>
    public string WelcomeText => "SGMM: estructura inicial";
}
