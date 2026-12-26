using SGMM.Core.Geometry;

namespace SGMM.Layout;

/// <summary>
/// Árbol ordenado («tidy tree») de Reingold-Tilford con la mejora de Walker, para nodos de tamaños
/// distintos. Trabaja en ejes abstractos: la <em>profundidad</em> (de padre a hijo) y la <em>anchura</em>
/// (entre hermanos); las disposiciones concretas los convierten en X e Y.
/// </summary>
/// <remarks>
/// <para>
/// Cada subárbol se coloca por separado y se resume en dos contornos (<see cref="Contour"/>): el borde
/// izquierdo y el derecho para cada profundidad. Después, los subárboles hermanos se acercan todo lo posible
/// sin que sus contornos se solapen, y el padre se centra sobre el primero y el último.
/// </para>
/// <para>
/// Reingold-Tilford coloca los hermanos de izquierda a derecha, de modo que los subárboles pequeños
/// quedan pegados a la izquierda. Walker reparte ese hueco entre los subárboles intermedios. Aquí se hace
/// con una variante sencilla y segura: se calculan la colocación más compacta de izquierda a derecha y la
/// de derecha a izquierda, y se toma su media. Las restricciones entre hermanos son todas de la forma
/// <c>x[j] − x[i] ≥ d</c>, así que la media de dos colocaciones válidas también es válida (nunca solapa) y
/// es simétrica.
/// </para>
/// <para>
/// Para que dos nodos no queden pegados en diagonal, cada rectángulo se amplía la mitad de la separación
/// por cada lado al construir los contornos: dos nodos solo pueden compartir anchura si los separa al
/// menos la separación de profundidad, y viceversa.
/// </para>
/// <para>
/// Con <c>layered</c>, todos los nodos de un mismo nivel comparten la profundidad (como en un organigrama);
/// sin él, cada hijo empieza justo después de su padre (árbol «no estratificado»).
/// </para>
/// </remarks>
internal static class TidyTree
{
    /// <summary>Coloca el árbol.</summary>
    /// <param name="root">Raíz.</param>
    /// <param name="breadthOf">Tamaño de un elemento en el eje de anchura.</param>
    /// <param name="depthOf">Tamaño de un elemento en el eje de profundidad.</param>
    /// <param name="breadthGap">Separación mínima en anchura.</param>
    /// <param name="depthGap">Separación mínima en profundidad.</param>
    /// <param name="layered">Si los nodos de un mismo nivel se alinean.</param>
    /// <returns>Para cada elemento, el centro en anchura y el inicio en profundidad, relativos a la raíz.</returns>
    public static Dictionary<Guid, (double Center, double Start)> Arrange(
        LayoutItem root,
        Func<Size2D, double> breadthOf,
        Func<Size2D, double> depthOf,
        double breadthGap,
        double depthGap,
        bool layered)
    {
        // Preorden con el padre de cada nodo; recorrerlo al revés da los hijos antes que los padres.
        var order = new List<Entry>();
        var pending = new Stack<(LayoutItem Item, int Parent, int Level)>();
        pending.Push((root, -1, 0));
        while (pending.TryPop(out var next))
        {
            var index = order.Count;
            order.Add(new Entry(next.Item, next.Parent, next.Level, breadthOf(next.Item.Size), depthOf(next.Item.Size)));
            for (var i = next.Item.Children.Count - 1; i >= 0; i--)
            {
                pending.Push((next.Item.Children[i], index, next.Level + 1));
            }
        }

        AssignDepth(order, depthGap, layered);

        var children = new List<int>[order.Count];
        for (var i = 0; i < order.Count; i++)
        {
            children[i] = [];
        }

        // Al apilar los hijos al revés, se visitan en su orden: sus índices quedan ordenados.
        for (var i = 1; i < order.Count; i++)
        {
            children[order[i].Parent].Add(i);
        }

        var halfBreadthGap = breadthGap / 2;
        var halfDepthGap = depthGap / 2;
        for (var i = order.Count - 1; i >= 0; i--)
        {
            var e = order[i];
            var start = e.Start - halfDepthGap;
            var end = e.Start + e.Depth + halfDepthGap;
            var half = (e.Breadth / 2) + halfBreadthGap;
            var left = Contour.Box(start, end, -half);
            var right = Contour.Box(start, end, half);

            var kids = children[i];
            if (kids.Count > 0)
            {
                var offsets = PlaceSiblings(kids.Select(k => order[k]).ToList());
                for (var k = 0; k < kids.Count; k++)
                {
                    var kid = order[kids[k]];
                    kid.Offset = offsets[k];
                    left = Contour.Merge(left, 0, kid.Left!, offsets[k], takeMax: false);
                    right = Contour.Merge(right, 0, kid.Right!, offsets[k], takeMax: true);
                    kid.Left = null;
                    kid.Right = null;
                }
            }

            e.Left = left;
            e.Right = right;
        }

        var result = new Dictionary<Guid, (double, double)>(order.Count);
        for (var i = 0; i < order.Count; i++)
        {
            var e = order[i];
            e.Center = e.Parent < 0 ? 0 : order[e.Parent].Center + e.Offset;
            result[e.Item.Id] = (e.Center, e.Start);
        }

        return result;
    }

    private static void AssignDepth(List<Entry> order, double depthGap, bool layered)
    {
        if (!layered)
        {
            for (var i = 1; i < order.Count; i++)
            {
                var parent = order[order[i].Parent];
                order[i].Start = parent.Start + parent.Depth + depthGap;
            }

            return;
        }

        var levelDepth = new List<double>();
        foreach (var e in order)
        {
            while (levelDepth.Count <= e.Level)
            {
                levelDepth.Add(0);
            }

            levelDepth[e.Level] = Math.Max(levelDepth[e.Level], e.Depth);
        }

        var levelStart = new double[levelDepth.Count];
        for (var level = 1; level < levelStart.Length; level++)
        {
            levelStart[level] = levelStart[level - 1] + levelDepth[level - 1] + depthGap;
        }

        foreach (var e in order)
        {
            e.Start = levelStart[e.Level];
        }
    }

    /// <summary>
    /// Distancias de cada hermano al centro del padre: media de la colocación compacta de izquierda a
    /// derecha y de la de derecha a izquierda, centrada entre el primero y el último.
    /// </summary>
    private static double[] PlaceSiblings(List<Entry> kids)
    {
        var count = kids.Count;
        var separation = new double[count, count];
        for (var i = 0; i < count; i++)
        {
            for (var j = i + 1; j < count; j++)
            {
                var needed = Contour.Separation(kids[i].Right!, kids[j].Left!);
                separation[i, j] = double.IsNegativeInfinity(needed) ? 0 : needed;
            }
        }

        var fromLeft = new double[count];
        for (var j = 1; j < count; j++)
        {
            var x = fromLeft[j - 1];
            for (var i = 0; i < j; i++)
            {
                x = Math.Max(x, fromLeft[i] + separation[i, j]);
            }

            fromLeft[j] = x;
        }

        var fromRight = new double[count];
        for (var i = count - 2; i >= 0; i--)
        {
            var x = fromRight[i + 1];
            for (var j = i + 1; j < count; j++)
            {
                x = Math.Min(x, fromRight[j] - separation[i, j]);
            }

            fromRight[i] = x;
        }

        var shift = fromRight[0];
        var result = new double[count];
        for (var i = 0; i < count; i++)
        {
            result[i] = (fromLeft[i] + fromRight[i] - shift) / 2;
        }

        var middle = (result[0] + result[count - 1]) / 2;
        for (var i = 0; i < count; i++)
        {
            result[i] -= middle;
        }

        return result;
    }

    private sealed class Entry(LayoutItem item, int parent, int level, double breadth, double depth)
    {
        public LayoutItem Item { get; } = item;

        public int Parent { get; } = parent;

        public int Level { get; } = level;

        public double Breadth { get; } = breadth;

        public double Depth { get; } = depth;

        public double Start { get; set; }

        public double Offset { get; set; }

        public double Center { get; set; }

        public Contour? Left { get; set; }

        public Contour? Right { get; set; }
    }
}
