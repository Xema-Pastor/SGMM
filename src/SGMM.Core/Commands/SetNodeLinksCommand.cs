using SGMM.Core.Model;

namespace SGMM.Core.Commands;

/// <summary>
/// Cambia la lista de enlaces (<see cref="LinkRef"/>) de un nodo, como un único paso de deshacer: sirve
/// para poner, cambiar o quitar un vínculo.
/// </summary>
public sealed class SetNodeLinksCommand : IUndoableCommand
{
    private readonly Node _node;
    private readonly LinkRef[] _new;
    private LinkRef[]? _old;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeId">Nodo.</param>
    /// <param name="links">Enlaces nuevos, en orden; una lista vacía quita todos.</param>
    /// <param name="description">Descripción para el menú Deshacer.</param>
    /// <exception cref="KeyNotFoundException">Si el nodo no existe.</exception>
    /// <exception cref="ArgumentException">
    /// Si la lista no cambia, o si algún enlace apunta a un nodo que no existe o al propio nodo.
    /// </exception>
    public SetNodeLinksCommand(MindMap map, Guid nodeId, IEnumerable<LinkRef> links, string description)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(links);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        _node = map.GetNode(nodeId);
        _new = [.. links];
        foreach (var link in _new)
        {
            ArgumentNullException.ThrowIfNull(link, nameof(links));
            if (link.TargetNodeId is Guid targetId)
            {
                if (!map.ContainsNode(targetId))
                {
                    throw new ArgumentException($"El nodo de destino {targetId} no existe.", nameof(links));
                }

                if (targetId == nodeId)
                {
                    throw new ArgumentException("Un nodo no puede enlazarse a sí mismo.", nameof(links));
                }
            }
        }

        if (_new.SequenceEqual(_node.Links))
        {
            throw new ArgumentException("Los enlaces no cambian.", nameof(links));
        }

        Description = description;
    }

    /// <inheritdoc />
    public string Description { get; }

    /// <summary>Nodo que cambia.</summary>
    public Guid NodeId => _node.Id;

    /// <summary>Indica si la lista de enlaces del nodo cambiaría.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeId">Nodo; si no existe, devuelve <see langword="false"/>.</param>
    /// <param name="links">Enlaces nuevos.</param>
    public static bool WouldChange(MindMap map, Guid nodeId, IEnumerable<LinkRef> links)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(links);
        return map.TryGetNode(nodeId, out var node) && !links.SequenceEqual(node.Links);
    }

    /// <inheritdoc />
    public void Execute()
    {
        if (_old is not null)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        _old = [.. _node.LinkList];
        _node.LinkList.Clear();
        _node.LinkList.AddRange(_new);
    }

    /// <inheritdoc />
    public void Undo()
    {
        var old = _old ?? throw new InvalidOperationException("El comando no está aplicado.");
        _node.LinkList.Clear();
        _node.LinkList.AddRange(old);
        _old = null;
    }
}
