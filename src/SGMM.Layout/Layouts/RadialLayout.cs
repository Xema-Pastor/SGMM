using SGMM.Core.Geometry;
using SGMM.Core.Model;

namespace SGMM.Layout;

/// <summary>
/// Burbujas o radial: la raíz en el centro y sus descendientes en círculos concéntricos, un círculo por
/// nivel. Cada nodo recibe un sector proporcional al número de hojas de su subárbol y sus hijos se reparten
/// dentro de ese sector, empezando arriba y en el sentido de las agujas del reloj.
/// </summary>
/// <remarks>
/// <para>
/// Es la disposición radial de Eades con radios calculados para que nada se solape. Cada nodo se trata
/// como un círculo que lo contiene (media diagonal más media separación) y se exige:
/// </para>
/// <list type="bullet">
///   <item>que el círculo quepa en su sector: así no toca a ningún nodo de su mismo nivel, porque los
///   sectores no se solapan;</item>
///   <item>que el anillo de un nivel quede fuera del anillo del nivel anterior más la separación: así no toca
///   a nodos de otros niveles.</item>
/// </list>
/// </remarks>
public sealed class RadialLayout : ILayoutAlgorithm
{
    /// <inheritdoc />
    public LayoutKind Kind => LayoutKind.Radial;

    /// <inheritdoc />
    public IReadOnlyDictionary<Guid, Point2D> Arrange(LayoutRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var root = request.Root;
        var gap = Math.Max(request.Spacing.Horizontal, request.Spacing.Vertical);

        // Preorden con nivel, sector (inicio y amplitud) y padre.
        var order = new List<(LayoutItem Item, int Level, double Start, double Sweep)>();
        var leaves = CountLeaves(root);
        var pending = new Stack<(LayoutItem Item, int Level, double Start, double Sweep)>();
        var firstSweep = root.Children.Count == 0 ? 0 : 2 * Math.PI * leaves[root.Children[0].Id] / leaves[root.Id];
        pending.Push((root, 0, (-Math.PI / 2) - (firstSweep / 2), 2 * Math.PI));
        while (pending.TryPop(out var entry))
        {
            order.Add(entry);
            var children = entry.Item.Children;
            var total = leaves[entry.Item.Id];
            var starts = new double[children.Count];
            var sweeps = new double[children.Count];
            var start = entry.Start;
            for (var i = 0; i < children.Count; i++)
            {
                sweeps[i] = entry.Sweep * leaves[children[i].Id] / total;
                starts[i] = start;
                start += sweeps[i];
            }

            for (var i = children.Count - 1; i >= 0; i--)
            {
                pending.Push((children[i], entry.Level + 1, starts[i], sweeps[i]));
            }
        }

        var levels = order.Max(e => e.Level) + 1;
        var maxRadius = new double[levels];
        var neededRadius = new double[levels];
        foreach (var (item, level, _, sweep) in order)
        {
            var radius = Reach(item, gap);
            maxRadius[level] = Math.Max(maxRadius[level], radius);
            if (level > 0)
            {
                // El círculo del nodo cabe en su sector si su radio no pasa de R·sen(amplitud/2).
                neededRadius[level] = Math.Max(neededRadius[level], radius / Math.Sin(Math.Min(sweep, Math.PI) / 2));
            }
        }

        var ring = new double[levels];
        for (var level = 1; level < levels; level++)
        {
            ring[level] = Math.Max(ring[level - 1] + maxRadius[level - 1] + maxRadius[level], neededRadius[level]);
        }

        var result = new Dictionary<Guid, Point2D>(order.Count);
        foreach (var (item, level, start, sweep) in order)
        {
            var angle = start + (sweep / 2);
            var center = level == 0 ? default : new Point2D(ring[level] * Math.Cos(angle), ring[level] * Math.Sin(angle));
            result[item.Id] = new Point2D(center.X - (item.Size.Width / 2), center.Y - (item.Size.Height / 2));
        }

        return TreeLayouts.Anchor(result, root);
    }

    /// <summary>Radio del círculo que contiene el nodo con media separación alrededor.</summary>
    private static double Reach(LayoutItem item, double gap) =>
        (Math.Sqrt((item.Size.Width * item.Size.Width) + (item.Size.Height * item.Size.Height)) / 2) + (gap / 2);

    private static Dictionary<Guid, int> CountLeaves(LayoutItem root)
    {
        var all = root.Preorder().ToList();
        var leaves = new Dictionary<Guid, int>(all.Count);
        for (var i = all.Count - 1; i >= 0; i--)
        {
            var item = all[i];
            leaves[item.Id] = item.Children.Count == 0 ? 1 : item.Children.Sum(c => leaves[c.Id]);
        }

        return leaves;
    }
}
