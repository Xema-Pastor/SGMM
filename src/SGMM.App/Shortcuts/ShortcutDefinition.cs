namespace SGMM.App.Shortcuts;

/// <summary>Dónde actúa el atajo de un comando.</summary>
public enum ShortcutScope
{
    /// <summary>
    /// En toda la ventana principal (archivos, zoom, ayuda). Mientras se escribe en un cuadro de texto
    /// solo actúa si lleva Ctrl o Alt, o es una tecla de función.
    /// </summary>
    Global,

    /// <summary>Solo con el foco en el lienzo y sin estar escribiendo (edición del mapa y navegación).</summary>
    Map,
}

/// <summary>Comando del registro: identificador, nombre, categoría y atajos por defecto.</summary>
/// <param name="Id">Identificador estable, el que se guarda en <c>keymap.xml</c>.</param>
/// <param name="Category">Categoría (coincide con el menú donde está).</param>
/// <param name="Name">Nombre para el usuario.</param>
/// <param name="Scope">Dónde actúa el atajo.</param>
/// <param name="Defaults">Atajos por defecto; el primero es el que se muestra en los menús.</param>
/// <param name="IsAvailable">
/// <see langword="false"/> si la función llegará en una versión posterior: el atajo ya está reservado
/// y se puede cambiar, pero no hace nada.
/// </param>
public sealed record ShortcutDefinition(
    string Id,
    string Category,
    string Name,
    ShortcutScope Scope,
    IReadOnlyList<KeyChord> Defaults,
    bool IsAvailable = true);
