namespace SGMM.Core.Commands;

/// <summary>
/// Varios comandos que se aplican y se deshacen como un único paso.
/// </summary>
/// <remarks>
/// Se ejecutan en orden y se deshacen en orden inverso. Si uno falla al ejecutarse, se deshacen
/// los que ya se habían aplicado y se relanza la excepción, de modo que el mapa queda como estaba.
/// </remarks>
public sealed class CompositeCommand : IUndoableCommand
{
    private readonly IReadOnlyList<IUndoableCommand> _commands;

    /// <summary>Crea el comando compuesto.</summary>
    /// <param name="description">Descripción del paso.</param>
    /// <param name="commands">Comandos, en el orden en que se aplican.</param>
    public CompositeCommand(string description, IEnumerable<IUndoableCommand> commands)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentNullException.ThrowIfNull(commands);
        Description = description;
        _commands = [.. commands];
        if (_commands.Any(c => c is null))
        {
            throw new ArgumentException("La lista de comandos no puede contener nulos.", nameof(commands));
        }
    }

    /// <inheritdoc />
    public string Description { get; }

    /// <summary>Comandos que forman el paso.</summary>
    public IReadOnlyList<IUndoableCommand> Commands => _commands;

    /// <inheritdoc />
    public void Execute()
    {
        var applied = 0;
        try
        {
            for (; applied < _commands.Count; applied++)
            {
                _commands[applied].Execute();
            }
        }
        catch
        {
            for (var i = applied - 1; i >= 0; i--)
            {
                _commands[i].Undo();
            }

            throw;
        }
    }

    /// <inheritdoc />
    public void Undo()
    {
        for (var i = _commands.Count - 1; i >= 0; i--)
        {
            _commands[i].Undo();
        }
    }
}
