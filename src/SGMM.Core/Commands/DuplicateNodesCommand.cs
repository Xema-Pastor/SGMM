using SGMM.Core.Model;

namespace SGMM.Core.Commands;

/// <summary>
/// Duplica uno o varios nodos con todo su subárbol, como un único paso de deshacer.
/// </summary>
/// <remarks>
/// <para>
/// Cada copia se cuelga del mismo padre que el original, justo detrás de él entre sus hermanos, y se
/// desplaza la distancia indicada (con todo su subárbol). Se copian el texto, la clase, el estilo y sus
/// cambios locales, el tamaño, el icono, las notas, el estado plegado y los enlaces; también las ramas
/// (estilo, etiqueta y puntos de control) y las conexiones libres que unen dos nodos del subárbol. Los
/// enlaces y las conexiones que apuntan a nodos del subárbol se redirigen a sus copias; los que apuntan
/// fuera se mantienen (enlaces) o no se copian (conexiones). Los grupos no se copian.
/// </para>
/// <para>
/// El nodo central no se puede duplicar y se ignora. Si se indican un nodo y alguno de sus
/// descendientes, solo se duplica el antepasado (la copia ya incluye a los demás). Al deshacer se
/// quitan las copias; al rehacer vuelven las mismas, con los mismos Id.
/// </para>
/// </remarks>
public sealed class DuplicateNodesCommand : IUndoableCommand
{
    private readonly MindMap _map;
    private readonly IReadOnlyList<(Guid OriginalId, double Dx, double Dy)> _sources;
    private readonly List<Node> _copies = [];
    private readonly List<NodeRemoval> _removals = [];
    private bool _applied;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeIds">Nodos que se duplican.</param>
    /// <param name="offsetOf">
    /// Desplazamiento de la copia de cada nodo respecto del original. Se calcula al preparar el
    /// comando; <see langword="null"/> para dejar las copias en el mismo sitio.
    /// </param>
    /// <exception cref="KeyNotFoundException">Si algún nodo no existe.</exception>
    /// <exception cref="ArgumentException">Si no hay ningún nodo que se pueda duplicar (por ejemplo, solo el central).</exception>
    public DuplicateNodesCommand(MindMap map, IEnumerable<Guid> nodeIds, Func<Guid, (double Dx, double Dy)>? offsetOf = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(nodeIds);
        _map = map;
        var topLevel = DeleteNodesCommand.TopLevel(map, nodeIds);
        if (topLevel.Count == 0)
        {
            throw new ArgumentException("No hay ningún nodo que se pueda duplicar: el nodo central no se duplica.", nameof(nodeIds));
        }

        _sources = [.. topLevel.Select(id =>
        {
            var (dx, dy) = offsetOf?.Invoke(id) ?? (0, 0);
            return (id, dx, dy);
        })];
        NodeCount = topLevel.Sum(id => 1 + map.GetDescendants(id).Count);
    }

    /// <inheritdoc />
    public string Description => NodeCount == 1 ? "Duplicar nodo" : "Duplicar nodos";

    /// <summary>Nodos que se duplican de forma directa (sin contar sus descendientes).</summary>
    public IEnumerable<Guid> NodeIds => _sources.Select(s => s.OriginalId);

    /// <summary>Número total de nodos que se crean, contados los descendientes.</summary>
    public int NodeCount { get; }

    /// <summary>
    /// Copias de los nodos indicados (la raíz de cada subárbol copiado), en el mismo orden;
    /// vacío hasta la primera ejecución.
    /// </summary>
    public IReadOnlyList<Node> Copies => _copies;

    /// <inheritdoc />
    public void Execute()
    {
        if (_applied)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        if (_removals.Count > 0)
        {
            // Rehacer: vuelven las mismas copias, en el orden inverso al que se quitaron.
            for (var i = _removals.Count - 1; i >= 0; i--)
            {
                _map.RestoreRemoval(_removals[i]);
            }

            _removals.Clear();
        }
        else
        {
            try
            {
                foreach (var (originalId, dx, dy) in _sources)
                {
                    _copies.Add(CopySubtree(originalId, dx, dy));
                }
            }
            catch
            {
                for (var i = _copies.Count - 1; i >= 0; i--)
                {
                    _map.RemoveNode(_copies[i].Id);
                }

                _copies.Clear();
                throw;
            }
        }

        _applied = true;
    }

    /// <inheritdoc />
    public void Undo()
    {
        if (!_applied)
        {
            throw new InvalidOperationException("El comando no está aplicado.");
        }

        // En orden inverso: cada copia sale del mapa tal como lo dejó la siguiente.
        for (var i = _copies.Count - 1; i >= 0; i--)
        {
            _removals.Add(_map.RemoveNode(_copies[i].Id));
        }

        _applied = false;
    }

    private Node CopySubtree(Guid originalId, double dx, double dy)
    {
        var original = _map.GetNode(originalId);
        var parentId = original.ParentId;
        int index;
        if (parentId is Guid p)
        {
            var siblings = _map.GetChildren(p);
            index = 0;
            while (siblings[index].Id != originalId)
            {
                index++;
            }
        }
        else
        {
            index = _map.IndexOfFloating(originalId);
        }

        var subtree = new List<Node> { original };
        subtree.AddRange(_map.GetDescendants(originalId));

        // En preorden, cada padre se copia antes que sus hijos.
        var copyOf = new Dictionary<Guid, Guid>();
        Node? rootCopy = null;
        foreach (var node in subtree)
        {
            var copy = node != original
                ? _map.AddChild(copyOf[node.ParentId!.Value], node.Text, node.Kind, null, node.NodeTypeId)
                : parentId is Guid parent
                    ? _map.AddChild(parent, node.Text, node.Kind, index + 1, node.NodeTypeId)
                    : _map.AddFloatingNode(node.Text, node.Kind, node.NodeTypeId, index + 1);
            copyOf.Add(node.Id, copy.Id);
            rootCopy ??= copy;

            copy.Position = node.Position.Offset(dx, dy);
            copy.Size = node.Size;
            copy.StyleOverride = node.StyleOverride;
            copy.Icon = node.Icon;
            copy.Image = node.Image;
            copy.IsCollapsed = node.IsCollapsed;
            copy.BranchLayout = node.BranchLayout;
            copy.Notes = node.Notes;
            if (_map.FindHierarchicalConnector(node.Id) is Connector branch)
            {
                CopyConnectorDetails(branch, _map.FindHierarchicalConnector(copy.Id)!, dx, dy);
            }
        }

        // Enlaces, cuando ya existen todas las copias a las que pueden apuntar.
        foreach (var node in subtree)
        {
            var copy = _map.GetNode(copyOf[node.Id]);
            foreach (var link in node.Links)
            {
                copy.LinkList.Add(link.TargetNodeId is Guid target && copyOf.TryGetValue(target, out var targetCopy)
                    ? LinkRef.ToNode(targetCopy, link.Label)
                    : link);
            }
        }

        // Conexiones libres entre dos nodos del subárbol.
        foreach (var connector in _map.Connectors.Where(c => !c.IsHierarchical).ToList())
        {
            if (copyOf.TryGetValue(connector.SourceId, out var source) && copyOf.TryGetValue(connector.TargetId, out var target))
            {
                var copy = _map.AddConnector(source, target, connector.ConnectorTypeId, connector.Label);
                CopyConnectorDetails(connector, copy, dx, dy);
            }
        }

        return rootCopy!;
    }

    private static void CopyConnectorDetails(Connector from, Connector to, double dx, double dy)
    {
        to.ConnectorTypeId = from.ConnectorTypeId;
        to.StyleOverride = from.StyleOverride;
        to.Label = from.Label;
        to.ControlPointList.Clear();
        to.ControlPointList.AddRange(from.ControlPoints.Select(p => p.Offset(dx, dy)));
    }
}
