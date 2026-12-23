namespace SGMM.Core.Commands;

/// <summary>
/// Historial de comandos con deshacer y rehacer, y un punto de guardado para saber si el
/// documento tiene cambios sin guardar.
/// </summary>
public sealed class UndoRedoStack
{
    private readonly List<IUndoableCommand> _undo = [];
    private readonly Stack<IUndoableCommand> _redo = new();

    // Número de comandos aplicados cuando se guardó; -1 si ese estado ya no se puede alcanzar.
    private int _savePoint;

    /// <summary>Se lanza después de ejecutar, deshacer o rehacer un comando, y al vaciar el historial o marcar el guardado.</summary>
    public event EventHandler? Changed;

    /// <summary>Indica si hay algo que deshacer.</summary>
    public bool CanUndo => _undo.Count > 0;

    /// <summary>Indica si hay algo que rehacer.</summary>
    public bool CanRedo => _redo.Count > 0;

    /// <summary>Descripción del comando que se desharía; <see langword="null"/> si no hay ninguno.</summary>
    public string? UndoDescription => CanUndo ? _undo[^1].Description : null;

    /// <summary>Descripción del comando que se reharía; <see langword="null"/> si no hay ninguno.</summary>
    public string? RedoDescription => CanRedo ? _redo.Peek().Description : null;

    /// <summary>
    /// Indica si el estado actual coincide con el del último guardado (o con el inicial, si no se ha guardado).
    /// </summary>
    public bool IsAtSavePoint => _savePoint == _undo.Count;

    /// <summary>
    /// Ejecuta el comando y lo apila para poder deshacerlo. Vacía lo que hubiera para rehacer.
    /// </summary>
    /// <param name="command">Comando.</param>
    /// <remarks>Si el comando lanza una excepción, no se apila y el historial no cambia.</remarks>
    public void Execute(IUndoableCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        command.Execute();

        if (_savePoint > _undo.Count)
        {
            // El estado guardado estaba en la parte de rehacer, que se pierde.
            _savePoint = -1;
        }

        _redo.Clear();
        _undo.Add(command);
        OnChanged();
    }

    /// <summary>Deshace el último comando.</summary>
    /// <exception cref="InvalidOperationException">Si no hay nada que deshacer.</exception>
    public void Undo()
    {
        if (!CanUndo)
        {
            throw new InvalidOperationException("No hay nada que deshacer.");
        }

        var command = _undo[^1];
        command.Undo();
        _undo.RemoveAt(_undo.Count - 1);
        _redo.Push(command);
        OnChanged();
    }

    /// <summary>Rehace el último comando deshecho.</summary>
    /// <exception cref="InvalidOperationException">Si no hay nada que rehacer.</exception>
    public void Redo()
    {
        if (!CanRedo)
        {
            throw new InvalidOperationException("No hay nada que rehacer.");
        }

        var command = _redo.Peek();
        command.Execute();
        _redo.Pop();
        _undo.Add(command);
        OnChanged();
    }

    /// <summary>Marca el estado actual como guardado.</summary>
    public void MarkSaved()
    {
        _savePoint = _undo.Count;
        OnChanged();
    }

    /// <summary>Vacía el historial y toma el estado actual como guardado.</summary>
    public void Clear()
    {
        _undo.Clear();
        _redo.Clear();
        _savePoint = 0;
        OnChanged();
    }

    private void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
