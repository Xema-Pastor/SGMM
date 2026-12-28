namespace SGMM.Core.Commands;

/// <summary>
/// Historial de comandos con deshacer y rehacer, y un punto de guardado para saber si el
/// documento tiene cambios sin guardar.
/// </summary>
/// <remarks>
/// Los comandos se pueden agrupar en transacciones (<see cref="BeginTransaction(string)"/>): todos
/// los que se ejecutan mientras está abierta forman un único paso de deshacer.
/// </remarks>
public sealed class UndoRedoStack
{
    private readonly List<IUndoableCommand> _undo = [];
    private readonly Stack<IUndoableCommand> _redo = new();
    private readonly Stack<Transaction> _transactions = new();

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

    /// <summary>Indica si hay una transacción abierta.</summary>
    public bool IsInTransaction => _transactions.Count > 0;

    /// <summary>
    /// Ejecuta el comando y lo apila para poder deshacerlo. Vacía lo que hubiera para rehacer.
    /// Si hay una transacción abierta, el comando pasa a formar parte de ella.
    /// </summary>
    /// <param name="command">Comando.</param>
    /// <remarks>Si el comando lanza una excepción, no se apila y el historial no cambia.</remarks>
    public void Execute(IUndoableCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        command.Execute();

        if (_transactions.TryPeek(out var transaction))
        {
            transaction.Commands.Add(command);
            return;
        }

        Push(command);
    }

    /// <summary>
    /// Abre una transacción: los comandos que se ejecuten hasta confirmarla forman un único paso de
    /// deshacer con la descripción indicada. Las transacciones se pueden anidar; una interior se
    /// integra en la exterior al confirmarse.
    /// </summary>
    /// <param name="description">Descripción del paso.</param>
    /// <returns>
    /// La transacción. Hay que confirmarla con <see cref="Transaction.Commit"/>; si se libera sin
    /// confirmar, se deshacen sus comandos y el mapa queda como estaba.
    /// </returns>
    public Transaction BeginTransaction(string description)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        var transaction = new Transaction(this, description);
        _transactions.Push(transaction);
        return transaction;
    }

    /// <summary>Deshace el último comando.</summary>
    /// <exception cref="InvalidOperationException">Si no hay nada que deshacer o hay una transacción abierta.</exception>
    public void Undo()
    {
        EnsureNoTransaction();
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
    /// <exception cref="InvalidOperationException">Si no hay nada que rehacer o hay una transacción abierta.</exception>
    public void Redo()
    {
        EnsureNoTransaction();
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

    /// <summary>
    /// Indica que el estado actual no está guardado en ningún punto del historial (por ejemplo, un mapa
    /// recuperado tras un cierre inesperado): <see cref="IsAtSavePoint"/> será <see langword="false"/>
    /// hasta el próximo <see cref="MarkSaved"/>, también al deshacer y rehacer.
    /// </summary>
    public void MarkUnsaved()
    {
        _savePoint = -1;
        OnChanged();
    }

    /// <summary>Vacía el historial y toma el estado actual como guardado.</summary>
    /// <exception cref="InvalidOperationException">Si hay una transacción abierta.</exception>
    public void Clear()
    {
        EnsureNoTransaction();
        _undo.Clear();
        _redo.Clear();
        _savePoint = 0;
        OnChanged();
    }

    private void Push(IUndoableCommand command)
    {
        if (_savePoint > _undo.Count)
        {
            // El estado guardado estaba en la parte de rehacer, que se pierde.
            _savePoint = -1;
        }

        _redo.Clear();
        _undo.Add(command);
        OnChanged();
    }

    private void Complete(Transaction transaction, bool commit)
    {
        if (!_transactions.TryPeek(out var top) || !ReferenceEquals(top, transaction))
        {
            throw new InvalidOperationException("Solo se puede cerrar la transacción abierta más reciente.");
        }

        _transactions.Pop();
        if (!commit)
        {
            for (var i = transaction.Commands.Count - 1; i >= 0; i--)
            {
                transaction.Commands[i].Undo();
            }

            return;
        }

        if (transaction.Commands.Count == 0)
        {
            return;
        }

        var composite = new CompositeCommand(transaction.Description, transaction.Commands);
        if (_transactions.TryPeek(out var outer))
        {
            outer.Commands.Add(composite);
        }
        else
        {
            Push(composite);
        }
    }

    private void EnsureNoTransaction()
    {
        if (IsInTransaction)
        {
            throw new InvalidOperationException("Hay una transacción abierta: confírmela o descártela antes.");
        }
    }

    private void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);

    /// <summary>
    /// Grupo de comandos que se deshace como un único paso. Se crea con
    /// <see cref="BeginTransaction(string)"/>.
    /// </summary>
    public sealed class Transaction : IDisposable
    {
        private readonly UndoRedoStack _owner;
        private bool _closed;

        internal Transaction(UndoRedoStack owner, string description)
        {
            _owner = owner;
            Description = description;
        }

        /// <summary>Descripción del paso.</summary>
        public string Description { get; }

        internal List<IUndoableCommand> Commands { get; } = [];

        /// <summary>
        /// Confirma la transacción: sus comandos pasan al historial como un único paso. Si no se
        /// ejecutó ninguno, no se añade nada.
        /// </summary>
        /// <exception cref="InvalidOperationException">Si ya está cerrada o no es la más reciente.</exception>
        public void Commit()
        {
            if (_closed)
            {
                throw new InvalidOperationException("La transacción ya está cerrada.");
            }

            _owner.Complete(this, commit: true);
            _closed = true;
        }

        /// <summary>Si no se ha confirmado, deshace sus comandos y la descarta.</summary>
        public void Dispose()
        {
            if (_closed)
            {
                return;
            }

            _closed = true;
            _owner.Complete(this, commit: false);
        }
    }
}
