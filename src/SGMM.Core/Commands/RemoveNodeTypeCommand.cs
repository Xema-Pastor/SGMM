using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.Core.Commands;

/// <summary>
/// Borra un tipo de nodo de la paleta. Los nodos que lo usaban pasan a usar el tipo de sustitución.
/// Los tipos integrados (<see cref="BuiltInStyleIds.IsBuiltInNodeType(string?)"/>) no se pueden borrar.
/// </summary>
public sealed class RemoveNodeTypeCommand : IUndoableCommand
{
    private readonly MindMap _map;
    private NodeType? _removed;
    private int _index;
    private Node[] _reassigned = [];

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeTypeId">Tipo que se borra.</param>
    /// <param name="replacementTypeId">Tipo que pasan a usar los nodos del tipo borrado.</param>
    /// <exception cref="KeyNotFoundException">Si alguno de los dos tipos no está en la paleta.</exception>
    /// <exception cref="InvalidOperationException">Si el tipo es integrado.</exception>
    /// <exception cref="ArgumentException">Si los dos tipos son el mismo.</exception>
    public RemoveNodeTypeCommand(MindMap map, string nodeTypeId, string replacementTypeId)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(nodeTypeId);
        ArgumentNullException.ThrowIfNull(replacementTypeId);
        if (BuiltInStyleIds.IsBuiltInNodeType(nodeTypeId))
        {
            throw new InvalidOperationException($"El tipo de nodo integrado «{nodeTypeId}» no se puede borrar.");
        }

        var nodeType = map.Palette.FindNodeType(nodeTypeId)
            ?? throw new KeyNotFoundException($"La paleta no tiene el tipo de nodo «{nodeTypeId}».");
        if (map.Palette.FindNodeType(replacementTypeId) is null)
        {
            throw new KeyNotFoundException($"La paleta no tiene el tipo de nodo «{replacementTypeId}».");
        }

        if (nodeTypeId == replacementTypeId)
        {
            throw new ArgumentException("El tipo de sustitución no puede ser el que se borra.", nameof(replacementTypeId));
        }

        _map = map;
        NodeTypeId = nodeTypeId;
        ReplacementTypeId = replacementTypeId;
        Description = $"Borrar el tipo de nodo «{nodeType.Name}»";
    }

    /// <inheritdoc />
    public string Description { get; }

    /// <summary>Tipo que se borra.</summary>
    public string NodeTypeId { get; }

    /// <summary>Tipo que pasan a usar sus nodos.</summary>
    public string ReplacementTypeId { get; }

    /// <inheritdoc />
    public void Execute()
    {
        if (_removed is not null)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        if (_map.Palette.FindNodeType(ReplacementTypeId) is null)
        {
            throw new InvalidOperationException($"El tipo de nodo «{ReplacementTypeId}» ya no está en la paleta.");
        }

        var (removed, index) = _map.Palette.RemoveNodeType(NodeTypeId);
        _reassigned = [.. _map.Nodes.Where(n => n.NodeTypeId == NodeTypeId)];
        foreach (var node in _reassigned)
        {
            node.NodeTypeId = ReplacementTypeId;
        }

        _removed = removed;
        _index = index;
    }

    /// <inheritdoc />
    public void Undo()
    {
        var removed = _removed ?? throw new InvalidOperationException("El comando no está aplicado.");
        _map.Palette.InsertNodeType(_index, removed);
        foreach (var node in _reassigned)
        {
            node.NodeTypeId = NodeTypeId;
        }

        _reassigned = [];
        _removed = null;
    }
}
