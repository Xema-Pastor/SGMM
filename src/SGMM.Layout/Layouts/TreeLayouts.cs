using SGMM.Core.Geometry;
using SGMM.Core.Model;

namespace SGMM.Layout;

/// <summary>
/// Árbol vertical: la raíz arriba y cada hijo debajo de su padre, a la distancia de la separación
/// vertical. Con nodos de alturas distintas, cada subárbol empieza justo debajo de su padre (árbol no
/// estratificado), así que los niveles no quedan alineados. Usa Reingold-Tilford / Walker.
/// </summary>
public sealed class VerticalTreeLayout : ILayoutAlgorithm
{
    /// <inheritdoc />
    public LayoutKind Kind => LayoutKind.VerticalTree;

    /// <inheritdoc />
    public IReadOnlyDictionary<Guid, Point2D> Arrange(LayoutRequest request) => TreeLayouts.Downward(request, layered: false);
}

/// <summary>
/// Organigrama: jerarquía de arriba abajo con todos los nodos de un mismo nivel alineados en la misma
/// fila, aunque tengan alturas distintas. Usa Reingold-Tilford / Walker.
/// </summary>
public sealed class OrgChartLayout : ILayoutAlgorithm
{
    /// <inheritdoc />
    public LayoutKind Kind => LayoutKind.OrgChart;

    /// <inheritdoc />
    public IReadOnlyDictionary<Guid, Point2D> Arrange(LayoutRequest request) => TreeLayouts.Downward(request, layered: true);
}

/// <summary>
/// Árbol horizontal: los hijos a un lado de su padre, a la distancia de la separación horizontal, y los
/// hermanos uno debajo de otro. Crece hacia la derecha, o hacia la izquierda si la rama está a la izquierda
/// del nodo central (<see cref="LayoutDirection.Left"/>). Usa Reingold-Tilford / Walker.
/// </summary>
public sealed class HorizontalTreeLayout : ILayoutAlgorithm
{
    /// <inheritdoc />
    public LayoutKind Kind => LayoutKind.HorizontalTree;

    /// <inheritdoc />
    public IReadOnlyDictionary<Guid, Point2D> Arrange(LayoutRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return TreeLayouts.Sideways(request.Root, request.Spacing, toLeft: request.Direction == LayoutDirection.Left);
    }
}

/// <summary>
/// Disposición libre: no mueve nada. Cada elemento se queda en su posición actual.
/// </summary>
public sealed class FreeLayout : ILayoutAlgorithm
{
    /// <inheritdoc />
    public LayoutKind Kind => LayoutKind.Free;

    /// <inheritdoc />
    public IReadOnlyDictionary<Guid, Point2D> Arrange(LayoutRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return request.Root.Preorder().ToDictionary(i => i.Id, i => i.CurrentPosition);
    }
}

/// <summary>Operaciones comunes de las disposiciones en árbol.</summary>
internal static class TreeLayouts
{
    /// <summary>Árbol de arriba abajo, con la raíz en su posición actual.</summary>
    public static Dictionary<Guid, Point2D> Downward(LayoutRequest request, bool layered)
    {
        ArgumentNullException.ThrowIfNull(request);
        var root = request.Root;
        var spacing = request.Spacing;
        var placed = TidyTree.Arrange(root, s => s.Width, s => s.Height, spacing.Horizontal, spacing.Vertical, layered);
        var result = new Dictionary<Guid, Point2D>(placed.Count);
        foreach (var item in root.Preorder())
        {
            var (center, start) = placed[item.Id];
            result[item.Id] = new Point2D(center - (item.Size.Width / 2), start);
        }

        return Anchor(result, root);
    }

    /// <summary>Árbol hacia un lado (derecha o izquierda), con la raíz en su posición actual.</summary>
    public static Dictionary<Guid, Point2D> Sideways(LayoutItem root, LayoutSpacing spacing, bool toLeft)
    {
        var placed = TidyTree.Arrange(root, s => s.Height, s => s.Width, spacing.Vertical, spacing.Horizontal, layered: false);
        var result = new Dictionary<Guid, Point2D>(placed.Count);
        foreach (var item in root.Preorder())
        {
            var (center, start) = placed[item.Id];
            var x = toLeft ? -(start + item.Size.Width) : start;
            result[item.Id] = new Point2D(x, center - (item.Size.Height / 2));
        }

        return Anchor(result, root);
    }

    /// <summary>Desplaza todas las posiciones para que la raíz quede en su posición actual.</summary>
    public static Dictionary<Guid, Point2D> Anchor(Dictionary<Guid, Point2D> positions, LayoutItem root)
    {
        var placedRoot = positions[root.Id];
        var dx = root.CurrentPosition.X - placedRoot.X;
        var dy = root.CurrentPosition.Y - placedRoot.Y;
        if (dx == 0 && dy == 0)
        {
            return positions;
        }

        foreach (var id in positions.Keys.ToList())
        {
            positions[id] = positions[id].Offset(dx, dy);
        }

        return positions;
    }
}
