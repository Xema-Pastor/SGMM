using System.ComponentModel;

namespace SGMM.App.Shortcuts;

/// <summary>
/// Textos de los atajos para enlazarlos desde XAML con un indizador, por ejemplo
/// <c>InputGestureText="{Binding Gestures[Delete]}"</c>. Avisa a la interfaz cuando cambia el mapa de atajos.
/// </summary>
public sealed class ShortcutTexts : INotifyPropertyChanged
{
    private readonly Func<string, string> _text;

    /// <summary>Crea los textos.</summary>
    /// <param name="keyMap">Mapa de atajos que se sigue.</param>
    /// <param name="text">Texto de cada comando.</param>
    public ShortcutTexts(KeyMap keyMap, Func<string, string> text)
    {
        ArgumentNullException.ThrowIfNull(keyMap);
        ArgumentNullException.ThrowIfNull(text);
        _text = text;
        keyMap.Changed += (_, _) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
    }

    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Texto del comando.</summary>
    /// <param name="commandId">Comando.</param>
    public string this[string commandId] => _text(commandId);

    /// <summary>Texto del menú: el atajo principal del comando («Ctrl+D»), o vacío.</summary>
    /// <param name="keyMap">Mapa de atajos.</param>
    public static ShortcutTexts Gestures(KeyMap keyMap)
    {
        ArgumentNullException.ThrowIfNull(keyMap);
        return new ShortcutTexts(keyMap, keyMap.GetDisplayText);
    }

    /// <summary>Texto de la ayuda emergente: el nombre del comando y su atajo («Duplicar (Ctrl+D)»).</summary>
    /// <param name="keyMap">Mapa de atajos.</param>
    public static ShortcutTexts ToolTips(KeyMap keyMap)
    {
        ArgumentNullException.ThrowIfNull(keyMap);
        return new ShortcutTexts(keyMap, id =>
        {
            var name = keyMap.Registry.Get(id).Name;
            var gesture = keyMap.GetDisplayText(id);
            return gesture.Length == 0 ? name : $"{name} ({gesture})";
        });
    }
}
