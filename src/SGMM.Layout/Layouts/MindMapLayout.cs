using SGMM.Core.Geometry;
using SGMM.Core.Model;

namespace SGMM.Layout;

/// <summary>
/// Mapa mental: las ramas del nodo central a izquierda y derecha, y cada lado como un árbol horizontal
/// que crece hacia fuera (Reingold-Tilford / Walker). En cada lado, las ramas van de arriba abajo en su
/// orden.
/// </summary>
/// <remarks>
/// <para>
/// Con <see cref="LayoutRequest.Balance"/>, las ramas se reparten respetando su orden: las primeras a la
/// derecha y las demás a la izquierda, con el punto de corte que deja la altura de los dos lados más
/// parecida (si hay empate, más a la derecha). Sin él, cada rama se queda en el lado en el que está su
/// nodo ahora, para que el mapa no cambie de lado al editarlo.
/// </para>
/// <para>
/// Fuera de la raíz de un árbol (<see cref="LayoutDirection.Left"/> o <see cref="LayoutDirection.Right"/>),
/// la rama crece solo hacia su lado, como un árbol horizontal.
/// </para>
/// </remarks>
public sealed class MindMapLayout : ILayoutAlgorithm
{
    /// <inheritdoc />
    public LayoutKind Kind => LayoutKind.MindMap;

    /// <inheritdoc />
    public IReadOnlyDictionary<Guid, Point2D> Arrange(LayoutRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var root = request.Root;
        if (request.Direction != LayoutDirection.Both)
        {
            return TreeLayouts.Sideways(root, request.Spacing, toLeft: request.Direction == LayoutDirection.Left);
        }

        var onLeft = request.Balance ? BalancedSides(root, request.Spacing) : CurrentSides(root);
        var right = new List<LayoutItem>();
        var left = new List<LayoutItem>();
        for (var i = 0; i < root.Children.Count; i++)
        {
            (onLeft[i] ? left : right).Add(root.Children[i]);
        }

        var result = new Dictionary<Guid, Point2D> { [root.Id] = root.CurrentPosition };
        foreach (var (side, toLeft) in new[] { (right, false), (left, true) })
        {
            if (side.Count == 0)
            {
                continue;
            }

            var half = new LayoutItem(root.Id, root.Size, root.CurrentPosition, side);
            foreach (var (id, position) in TreeLayouts.Sideways(half, request.Spacing, toLeft))
            {
                result[id] = position;
            }
        }

        return result;
    }

    /// <summary>
    /// Lado en el que conviene poner una rama nueva de la raíz: el que tiene menos altura ocupada ahora
    /// (si empatan, la derecha). Cada rama cuenta en el lado en el que está su nodo.
    /// </summary>
    /// <param name="root">Raíz con sus ramas actuales.</param>
    /// <param name="spacing">Separación entre elementos.</param>
    /// <returns><see cref="LayoutDirection.Left"/> o <see cref="LayoutDirection.Right"/>.</returns>
    public static LayoutDirection PreferredSideForNewBranch(LayoutItem root, LayoutSpacing spacing)
    {
        ArgumentNullException.ThrowIfNull(root);
        var onLeft = CurrentSides(root);
        double leftHeight = 0, rightHeight = 0;
        for (var i = 0; i < root.Children.Count; i++)
        {
            var height = SubtreeHeight(root.Children[i], spacing) + spacing.Vertical;
            if (onLeft[i])
            {
                leftHeight += height;
            }
            else
            {
                rightHeight += height;
            }
        }

        return leftHeight < rightHeight ? LayoutDirection.Left : LayoutDirection.Right;
    }

    /// <summary>Lado actual de cada rama: a la izquierda si el centro de su nodo está a la izquierda del de la raíz.</summary>
    internal static bool[] CurrentSides(LayoutItem root)
    {
        var rootCenter = root.CurrentBounds.Center.X;
        return [.. root.Children.Select(c => c.CurrentBounds.Center.X < rootCenter)];
    }

    private static bool[] BalancedSides(LayoutItem root, LayoutSpacing spacing)
    {
        var count = root.Children.Count;
        var heights = root.Children.Select(c => SubtreeHeight(c, spacing) + spacing.Vertical).ToArray();
        var total = heights.Sum();
        var bestCut = count;
        var bestDifference = double.PositiveInfinity;
        double rightHeight = 0;
        for (var cut = 0; cut <= count; cut++)
        {
            if (cut > 0)
            {
                rightHeight += heights[cut - 1];
            }

            var difference = Math.Abs(rightHeight - (total - rightHeight));
            if (difference <= bestDifference + 1e-9)
            {
                bestDifference = Math.Min(bestDifference, difference);
                bestCut = cut;
            }
        }

        return [.. Enumerable.Range(0, count).Select(i => i >= bestCut)];
    }

    /// <summary>Altura que ocupa un subárbol colocado como árbol horizontal.</summary>
    private static double SubtreeHeight(LayoutItem item, LayoutSpacing spacing)
    {
        if (item.Children.Count == 0)
        {
            return item.Size.Height;
        }

        var placed = TreeLayouts.Sideways(item, spacing, toLeft: false);
        double top = double.PositiveInfinity, bottom = double.NegativeInfinity;
        foreach (var node in item.Preorder())
        {
            var y = placed[node.Id].Y;
            top = Math.Min(top, y);
            bottom = Math.Max(bottom, y + node.Size.Height);
        }

        return bottom - top;
    }
}
