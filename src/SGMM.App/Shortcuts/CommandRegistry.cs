using System.Windows.Input;

namespace SGMM.App.Shortcuts;

/// <summary>Identificadores de los comandos del registro. Se guardan en <c>keymap.xml</c>: no deben cambiar.</summary>
public static class CommandIds
{
    // Cada constante se describe en el registro (nombre y categoría).
    public const string New = "New";
    public const string Open = "Open";
    public const string Save = "Save";
    public const string SaveAs = "SaveAs";
    public const string Print = "Print";
    public const string Export = "Export";

    public const string Undo = "Undo";
    public const string Redo = "Redo";
    public const string EditText = "EditText";
    public const string Delete = "Delete";
    public const string Duplicate = "Duplicate";
    public const string ReparentTo = "ReparentTo";
    public const string Group = "Group";
    public const string Ungroup = "Ungroup";
    public const string RemoveFromGroup = "RemoveFromGroup";
    public const string Detach = "Detach";
    public const string SelectAll = "SelectAll";

    public const string AddChild = "AddChild";
    public const string AddSibling = "AddSibling";
    public const string InsertText = "InsertText";
    public const string InsertLink = "InsertLink";
    public const string InsertImage = "InsertImage";
    public const string ShowIcons = "ShowIcons";

    public const string ZoomIn = "ZoomIn";
    public const string ZoomOut = "ZoomOut";
    public const string ActualSize = "ActualSize";
    public const string FitToWindow = "FitToWindow";
    public const string ToggleFold = "ToggleFold";

    public const string NavigateUp = "NavigateUp";
    public const string NavigateDown = "NavigateDown";
    public const string NavigateLeft = "NavigateLeft";
    public const string NavigateRight = "NavigateRight";
    public const string SelectConnectors = "SelectConnectors";
    public const string SwitchPane = "SwitchPane";

    public const string ToStandard = "ToStandard";
    public const string ToPlainText = "ToPlainText";
    public const string NodeTypes = "NodeTypes";
    public const string ConnectorTypes = "ConnectorTypes";
    public const string GroupTypes = "GroupTypes";
    public const string GeneralSettings = "GeneralSettings";
    public const string StyleLibraries = "StyleLibraries";

    public const string ArrangeNow = "ArrangeNow";
    public const string LayoutSpacing = "LayoutSpacing";

    public const string KeyboardShortcuts = "KeyboardShortcuts";
    public const string About = "About";
}

/// <summary>
/// Registro de los comandos que pueden tener atajo de teclado, con su nombre, su categoría y sus
/// atajos por defecto (parecidos a los de XMind y MindManager).
/// </summary>
public sealed class CommandRegistry
{
    private readonly Dictionary<string, ShortcutDefinition> _byId;

    /// <summary>Crea un registro con los comandos indicados.</summary>
    /// <param name="definitions">Comandos, en el orden en que se muestran.</param>
    /// <exception cref="ArgumentException">Si hay identificadores repetidos o atajos por defecto repetidos o reservados.</exception>
    public CommandRegistry(IEnumerable<ShortcutDefinition> definitions)
    {
        ArgumentNullException.ThrowIfNull(definitions);
        All = [.. definitions];
        _byId = new Dictionary<string, ShortcutDefinition>(StringComparer.Ordinal);
        var usedChords = new Dictionary<KeyChord, string>();
        foreach (var definition in All)
        {
            if (!_byId.TryAdd(definition.Id, definition))
            {
                throw new ArgumentException($"El comando «{definition.Id}» está repetido.", nameof(definitions));
            }

            foreach (var chord in definition.Defaults)
            {
                if (chord.ReservedReason is { } reason)
                {
                    throw new ArgumentException($"El atajo por defecto de «{definition.Id}» no es válido: {reason}", nameof(definitions));
                }

                if (!usedChords.TryAdd(chord, definition.Id))
                {
                    throw new ArgumentException($"{chord} es el atajo por defecto de «{usedChords[chord]}» y de «{definition.Id}».", nameof(definitions));
                }
            }
        }
    }

    /// <summary>Todos los comandos, en el orden en que se muestran.</summary>
    public IReadOnlyList<ShortcutDefinition> All { get; }

    /// <summary>Busca un comando.</summary>
    /// <param name="id">Identificador.</param>
    /// <returns>El comando, o <see langword="null"/> si no existe.</returns>
    public ShortcutDefinition? Find(string id) => _byId.GetValueOrDefault(id);

    /// <summary>Devuelve un comando.</summary>
    /// <param name="id">Identificador.</param>
    /// <exception cref="KeyNotFoundException">Si no existe.</exception>
    public ShortcutDefinition Get(string id) =>
        _byId.TryGetValue(id, out var definition) ? definition : throw new KeyNotFoundException($"No hay ningún comando «{id}».");

    /// <summary>Registro con los comandos de SGMM.</summary>
    public static CommandRegistry CreateDefault()
    {
        const ModifierKeys Ctrl = ModifierKeys.Control;
        const ModifierKeys CtrlShift = ModifierKeys.Control | ModifierKeys.Shift;
        const string Archivo = "Archivo";
        const string Edicion = "Edición";
        const string Insertar = "Insertar";
        const string Ver = "Ver";
        const string Navegacion = "Navegación";
        const string Formato = "Formato";
        const string Disposicion = "Disposición";
        const string Ayuda = "Ayuda";
        const ShortcutScope Global = ShortcutScope.Global;
        const ShortcutScope Map = ShortcutScope.Map;

        static KeyChord[] Keys(params KeyChord[] chords) => chords;
        static KeyChord K(Key key, ModifierKeys modifiers = ModifierKeys.None) => new(key, modifiers);

        return new CommandRegistry(
        [
            new(CommandIds.New, Archivo, "Nuevo", Global, Keys(K(Key.N, Ctrl))),
            new(CommandIds.Open, Archivo, "Abrir", Global, Keys(K(Key.O, Ctrl))),
            new(CommandIds.Save, Archivo, "Guardar", Global, Keys(K(Key.S, Ctrl))),
            new(CommandIds.SaveAs, Archivo, "Guardar como", Global, Keys(K(Key.S, CtrlShift))),
            new(CommandIds.Print, Archivo, "Imprimir", Global, Keys(K(Key.P, Ctrl))),
            new(CommandIds.Export, Archivo, "Exportar", Global, Keys(K(Key.E, Ctrl))),

            new(CommandIds.Undo, Edicion, "Deshacer", Map, Keys(K(Key.Z, Ctrl))),
            new(CommandIds.Redo, Edicion, "Rehacer", Map, Keys(K(Key.Y, Ctrl), K(Key.Z, CtrlShift))),
            new(CommandIds.EditText, Edicion, "Editar texto", Map, Keys(K(Key.F2))),
            new(CommandIds.Delete, Edicion, "Borrar", Map, Keys(K(Key.Delete))),
            new(CommandIds.Duplicate, Edicion, "Duplicar", Map, Keys(K(Key.D, Ctrl))),
            new(CommandIds.ReparentTo, Edicion, "Reconectar a…", Map, Keys(K(Key.R, Ctrl))),
            new(CommandIds.Group, Edicion, "Agrupar", Map, Keys(K(Key.G, Ctrl))),
            new(CommandIds.Ungroup, Edicion, "Desagrupar", Map, Keys(K(Key.G, CtrlShift))),
            new(CommandIds.RemoveFromGroup, Edicion, "Quitar del grupo", Map, []),
            new(CommandIds.Detach, Edicion, "Desenlazar", Map, []),
            new(CommandIds.SelectAll, Edicion, "Seleccionar todo", Map, Keys(K(Key.A, Ctrl))),

            new(CommandIds.AddChild, Insertar, "Nodo hijo", Map, Keys(K(Key.Tab))),
            new(CommandIds.AddSibling, Insertar, "Nodo hermano", Map, Keys(K(Key.Enter))),
            new(CommandIds.InsertText, Insertar, "Texto", Map, []),
            new(CommandIds.InsertLink, Insertar, "Vínculo", Map, Keys(K(Key.L, Ctrl))),
            new(CommandIds.InsertImage, Insertar, "Imagen en el nodo", Map, Keys(K(Key.I, CtrlShift))),
            new(CommandIds.ShowIcons, Insertar, "Iconos", Global, []),

            new(CommandIds.ZoomIn, Ver, "Acercar", Global, Keys(K(Key.OemPlus, Ctrl))),
            new(CommandIds.ZoomOut, Ver, "Alejar", Global, Keys(K(Key.OemMinus, Ctrl))),
            new(CommandIds.ActualSize, Ver, "Tamaño real (100 %)", Global, []),
            new(CommandIds.FitToWindow, Ver, "Ajustar a la ventana", Global, Keys(K(Key.D0, Ctrl))),
            new(CommandIds.ToggleFold, Ver, "Plegar o desplegar rama", Map, Keys(K(Key.Space))),

            new(CommandIds.NavigateUp, Navegacion, "Ir al nodo de arriba", Map, Keys(K(Key.Up))),
            new(CommandIds.NavigateDown, Navegacion, "Ir al nodo de abajo", Map, Keys(K(Key.Down))),
            new(CommandIds.NavigateLeft, Navegacion, "Ir al nodo de la izquierda", Map, Keys(K(Key.Left))),
            new(CommandIds.NavigateRight, Navegacion, "Ir al nodo de la derecha", Map, Keys(K(Key.Right))),
            new(CommandIds.SelectConnectors, Navegacion, "Seleccionar los conectores del nodo", Map, Keys(K(Key.C, CtrlShift))),
            new(CommandIds.SwitchPane, Navegacion, "Pasar del lienzo al panel lateral y viceversa", Global, Keys(K(Key.F6))),

            new(CommandIds.ToStandard, Formato, "Convertir en nodo estándar", Map, []),
            new(CommandIds.ToPlainText, Formato, "Convertir en texto simple", Map, []),
            new(CommandIds.NodeTypes, Formato, "Tipos de nodo", Global, []),
            new(CommandIds.ConnectorTypes, Formato, "Tipos de conector", Global, []),
            new(CommandIds.GroupTypes, Formato, "Tipos de grupo", Global, []),
            new(CommandIds.GeneralSettings, Formato, "Configuración general", Global, []),
            new(CommandIds.StyleLibraries, Formato, "Estilos", Global, []),

            new(CommandIds.ArrangeNow, Disposicion, "Reorganizar ahora", Map, Keys(K(Key.R, CtrlShift))),
            new(CommandIds.LayoutSpacing, Disposicion, "Separación entre nodos", Global, []),

            new(CommandIds.KeyboardShortcuts, Ayuda, "Atajos de teclado", Global, Keys(K(Key.L, CtrlShift))),
            new(CommandIds.About, Ayuda, "Acerca de SGMM", Global, []),
        ]);
    }
}
