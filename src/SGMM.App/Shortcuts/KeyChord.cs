using System.Globalization;
using System.Windows.Input;

namespace SGMM.App.Shortcuts;

/// <summary>
/// Combinación de teclas de un atajo: una tecla con sus modificadores (Ctrl, Mayús, Alt, Windows).
/// </summary>
/// <remarks>
/// Las teclas del teclado numérico se tratan como sus equivalentes del teclado principal (+, -, 0-9),
/// para que Ctrl+más funcione con las dos teclas. El valor por defecto (<see cref="Key.None"/>) no
/// representa ningún atajo.
/// </remarks>
public readonly record struct KeyChord
{
    private const ModifierKeys AllModifiers = ModifierKeys.Control | ModifierKeys.Shift | ModifierKeys.Alt | ModifierKeys.Windows;

    /// <summary>Crea la combinación, normalizando la tecla.</summary>
    /// <param name="key">Tecla.</param>
    /// <param name="modifiers">Modificadores.</param>
    public KeyChord(Key key, ModifierKeys modifiers = ModifierKeys.None)
    {
        Key = Normalize(key);
        Modifiers = modifiers & AllModifiers;
    }

    /// <summary>Tecla principal.</summary>
    public Key Key { get; }

    /// <summary>Modificadores.</summary>
    public ModifierKeys Modifiers { get; }

    /// <summary>Indica si la tecla es solo un modificador (o ninguna), y por tanto no forma un atajo completo.</summary>
    public bool IsIncomplete => IsModifierKey(Key) || Key is Key.None or Key.System or Key.ImeProcessed or Key.DeadCharProcessed;

    /// <summary>
    /// Indica si el atajo no se confunde con escribir texto: lleva Ctrl, Alt o Windows, o es una tecla de función.
    /// Solo estos atajos actúan mientras se escribe en un cuadro de texto.
    /// </summary>
    public bool WorksWhileTyping =>
        (Modifiers & (ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Windows)) != 0 || Key is >= Key.F1 and <= Key.F24;

    /// <summary>
    /// Combinación de una pulsación de teclado, con los modificadores pulsados en ese momento.
    /// Con Alt, WPF entrega la tecla en <paramref name="systemKey"/>.
    /// </summary>
    /// <param name="key">Tecla del evento.</param>
    /// <param name="systemKey">Tecla del sistema del evento (con Alt).</param>
    /// <param name="imeProcessedKey">Tecla procesada por el editor de métodos de entrada.</param>
    /// <param name="modifiers">Modificadores pulsados.</param>
    public static KeyChord FromEvent(Key key, Key systemKey, Key imeProcessedKey, ModifierKeys modifiers)
    {
        var actual = key switch
        {
            Key.System => systemKey,
            Key.ImeProcessed => imeProcessedKey,
            _ => key,
        };
        return new KeyChord(actual, modifiers);
    }

    /// <summary>Combinación de un evento de teclado de WPF.</summary>
    /// <param name="e">Evento.</param>
    public static KeyChord FromEvent(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        return FromEvent(e.Key, e.SystemKey, e.ImeProcessedKey, Keyboard.Modifiers);
    }

    /// <summary>
    /// Motivo por el que la combinación no se puede asignar (teclas del sistema o de cancelar);
    /// <see langword="null"/> si se puede.
    /// </summary>
    public string? ReservedReason
    {
        get
        {
            if (IsIncomplete)
            {
                return "Pulse una tecla además de los modificadores.";
            }

            if (Key == Key.Escape)
            {
                return "Esc está reservada para cancelar.";
            }

            if (Modifiers.HasFlag(ModifierKeys.Windows))
            {
                return "Las combinaciones con la tecla Windows son del sistema.";
            }

            if (Modifiers == ModifierKeys.Alt && Key is Key.F4 or Key.Tab or Key.Space)
            {
                return $"{ToDisplayString()} es una combinación del sistema.";
            }

            if (Key is Key.F10 or Key.Apps || (Modifiers == ModifierKeys.Shift && Key == Key.F10))
            {
                return "Esa tecla abre los menús.";
            }

            return Key is Key.LWin or Key.RWin or Key.Snapshot or Key.Sleep ? "Esa tecla es del sistema." : null;
        }
    }

    /// <summary>Texto para mostrar al usuario, en español: «Ctrl+Mayús+G», «Supr», «Flecha arriba».</summary>
    public string ToDisplayString()
    {
        if (Key == Key.None)
        {
            return string.Empty;
        }

        var parts = new List<string>(4);
        if (Modifiers.HasFlag(ModifierKeys.Control))
        {
            parts.Add("Ctrl");
        }

        if (Modifiers.HasFlag(ModifierKeys.Shift))
        {
            parts.Add("Mayús");
        }

        if (Modifiers.HasFlag(ModifierKeys.Alt))
        {
            parts.Add("Alt");
        }

        if (Modifiers.HasFlag(ModifierKeys.Windows))
        {
            parts.Add("Win");
        }

        if (!IsModifierKey(Key))
        {
            parts.Add(KeyDisplayName(Key));
        }

        return string.Join("+", parts);
    }

    /// <summary>Texto para guardar en el mapa de atajos, independiente del idioma: «Ctrl+Shift+G», «Delete».</summary>
    public string ToStorageString()
    {
        var parts = new List<string>(4);
        if (Modifiers.HasFlag(ModifierKeys.Control))
        {
            parts.Add("Ctrl");
        }

        if (Modifiers.HasFlag(ModifierKeys.Shift))
        {
            parts.Add("Shift");
        }

        if (Modifiers.HasFlag(ModifierKeys.Alt))
        {
            parts.Add("Alt");
        }

        if (Modifiers.HasFlag(ModifierKeys.Windows))
        {
            parts.Add("Win");
        }

        parts.Add(Key.ToString());
        return string.Join("+", parts);
    }

    /// <inheritdoc />
    public override string ToString() => ToDisplayString();

    /// <summary>Lee una combinación escrita con <see cref="ToStorageString"/>.</summary>
    /// <param name="text">Texto, por ejemplo «Ctrl+Shift+G».</param>
    /// <param name="chord">La combinación, si el texto es válido y completo.</param>
    public static bool TryParse(string? text, out KeyChord chord)
    {
        chord = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var parts = text.Split('+', StringSplitOptions.TrimEntries);
        var modifiers = ModifierKeys.None;
        for (var i = 0; i < parts.Length - 1; i++)
        {
            var modifier = parts[i].ToUpperInvariant() switch
            {
                "CTRL" or "CONTROL" => ModifierKeys.Control,
                "SHIFT" => ModifierKeys.Shift,
                "ALT" => ModifierKeys.Alt,
                "WIN" or "WINDOWS" => ModifierKeys.Windows,
                _ => (ModifierKeys?)null,
            };
            if (modifier is not ModifierKeys m || modifiers.HasFlag(m))
            {
                return false;
            }

            modifiers |= m;
        }

        var keyName = parts[^1];
        if (keyName.Length == 0
            || char.IsAsciiDigit(keyName[0])
            || !Enum.TryParse<Key>(keyName, ignoreCase: true, out var key)
            || !Enum.IsDefined(key))
        {
            return false;
        }

        var parsed = new KeyChord(key, modifiers);
        if (parsed.IsIncomplete)
        {
            return false;
        }

        chord = parsed;
        return true;
    }

    private static bool IsModifierKey(Key key) =>
        key is Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift or Key.LeftAlt or Key.RightAlt;

    private static Key Normalize(Key key) => key switch
    {
        Key.Add => Key.OemPlus,
        Key.Subtract => Key.OemMinus,
        >= Key.NumPad0 and <= Key.NumPad9 => Key.D0 + (key - Key.NumPad0),
        _ => key,
    };

    private static string KeyDisplayName(Key key) => key switch
    {
        >= Key.D0 and <= Key.D9 => ((int)(key - Key.D0)).ToString(CultureInfo.InvariantCulture),
        >= Key.A and <= Key.Z => key.ToString(),
        >= Key.F1 and <= Key.F24 => key.ToString(),
        Key.Delete => "Supr",
        Key.Insert => "Insert",
        Key.Back => "Retroceso",
        Key.Enter => "Enter",
        Key.Escape => "Esc",
        Key.Space => "Espacio",
        Key.Tab => "Tab",
        Key.Up => "Flecha arriba",
        Key.Down => "Flecha abajo",
        Key.Left => "Flecha izquierda",
        Key.Right => "Flecha derecha",
        Key.PageUp => "RePág",
        Key.PageDown => "AvPág",
        Key.Home => "Inicio",
        Key.End => "Fin",
        Key.Pause => "Pausa",
        Key.OemPlus => "+",
        Key.OemMinus => "-",
        Key.OemComma => ",",
        Key.OemPeriod => ".",
        Key.Multiply => "*",
        Key.Divide => "/",
        Key.Decimal => "Decimal",
        _ => key.ToString(),
    };
}
