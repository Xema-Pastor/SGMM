namespace SGMM.App.Shortcuts;

/// <summary>Dónde está el foco del teclado cuando se pulsa una combinación.</summary>
public enum KeyboardContext
{
    /// <summary>En el lienzo, sin escribir y sin ningún gesto del ratón en curso.</summary>
    Map,

    /// <summary>En un cuadro de texto (por ejemplo, editando el texto de un nodo).</summary>
    Typing,

    /// <summary>En otro sitio de la ventana, o en el lienzo durante un gesto del ratón.</summary>
    Other,
}

/// <summary>Decide qué comando ejecuta una combinación de teclas según dónde esté el foco.</summary>
public static class ShortcutRouter
{
    /// <summary>
    /// Comando que debe ejecutar la combinación; <see langword="null"/> si no tiene ninguno o no
    /// actúa en ese contexto (y la tecla debe seguir su curso normal).
    /// </summary>
    /// <param name="keyMap">Mapa de atajos.</param>
    /// <param name="chord">Combinación pulsada.</param>
    /// <param name="context">Dónde está el foco.</param>
    public static ShortcutDefinition? Resolve(KeyMap keyMap, KeyChord chord, KeyboardContext context)
    {
        ArgumentNullException.ThrowIfNull(keyMap);
        if (chord.IsIncomplete || keyMap.FindCommand(chord) is not { } id)
        {
            return null;
        }

        var definition = keyMap.Registry.Get(id);
        return (definition.Scope, context) switch
        {
            (ShortcutScope.Map, KeyboardContext.Map) => definition,
            (ShortcutScope.Map, _) => null,
            (ShortcutScope.Global, KeyboardContext.Typing) => chord.WorksWhileTyping ? definition : null,
            _ => definition,
        };
    }
}
