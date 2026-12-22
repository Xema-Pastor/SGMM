using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace SGMM.App.Mvvm;

/// <summary>
/// Clase base para ViewModels que notifican cambios de propiedades.
/// Implementación propia (sin librerías MVVM externas).
/// </summary>
public abstract class ObservableObject : INotifyPropertyChanged
{
    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Lanza <see cref="PropertyChanged"/> para la propiedad indicada.</summary>
    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    /// <summary>
    /// Asigna el valor al campo y notifica el cambio si es distinto del actual.
    /// </summary>
    /// <returns><c>true</c> si el valor ha cambiado.</returns>
    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }
}
