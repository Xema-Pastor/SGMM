using SGMM.Core.Geometry;
using SGMM.Core.Model;

namespace SGMM.Layout;

/// <summary>
/// Espina de pez (diagrama de Ishikawa): la raíz es la cabeza (el efecto) y de ella sale una espina
/// horizontal imaginaria. Cada hijo de la raíz (una categoría de causas) se coloca al final de una espina
/// inclinada, alternando arriba y abajo, y sus descendientes (las causas) se apilan a lo largo de esa espina,
/// con una sangría por nivel.
/// </summary>
/// <remarks>
/// <para>
/// En la raíz de un árbol (<see cref="LayoutDirection.Both"/>) y en las ramas de la izquierda, la cabeza
/// queda a la derecha y las espinas crecen hacia la izquierda, como en el diagrama clásico. En las ramas de
/// la derecha, al revés.
/// </para>
/// <para>
/// Las espinas de un mismo lado se acercan todo lo posible sin que se solapen sus nodos, comparando sus
/// contornos fila a fila. Las de arriba y las de abajo quedan separadas por la espina horizontal.
/// </para>
/// </remarks>
public sealed class FishboneLayout : ILayoutAlgorithm
{
    /// <summary>Desplazamiento horizontal de una espina por cada unidad de altura (su inclinación).</summary>
    public const double Slope = 0.5;

    /// <inheritdoc />
    public LayoutKind Kind => LayoutKind.Fishbone;

    /// <inheritdoc />
    public IReadOnlyDictionary<Guid, Point2D> Arrange(LayoutRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var root = request.Root;
        var gh = request.Spacing.Horizontal;
        var gv = request.Spacing.Vertical;

        // Se calcula con la cabeza a la derecha (espinas hacia x negativas) y la espina horizontal en y = 0.
        var rects = new Dictionary<Guid, Rect2D>
        {
            [root.Id] = new Rect2D(new Point2D(0, -root.Size.Height / 2), root.Size),
        };

        for (var sideIndex = 0; sideIndex < 2; sideIndex++)
        {
            var below = sideIndex == 1;
            var headRect = rects[root.Id];
            var placedLeft = ContourOf([headRect], gh, gv, left: true);
            var lastBase = 0.0;
            for (var k = sideIndex; k < root.Children.Count; k += 2)
            {
                var bone = Bone(root.Children[k], gh, gv, below);
                var boneRects = bone.Values.ToList();
                var needed = Contour.Separation(ContourOf(boneRects, gh, gv, left: false), placedLeft);
                var x = Math.Min(lastBase - gh, double.IsNegativeInfinity(needed) ? double.PositiveInfinity : -needed);
                foreach (var (id, rect) in bone)
                {
                    rects[id] = new Rect2D(rect.Location.Offset(x, 0), rect.Size);
                }

                placedLeft = Contour.Merge(placedLeft, 0, ContourOf(boneRects, gh, gv, left: true), x, takeMax: false);
                lastBase = x;
            }
        }

        var mirror = request.Direction == LayoutDirection.Right;
        var result = new Dictionary<Guid, Point2D>(rects.Count);
        foreach (var (id, rect) in rects)
        {
            result[id] = mirror ? new Point2D(-rect.Right, rect.Top) : rect.Location;
        }

        return TreeLayouts.Anchor(result, root);
    }

    /// <summary>
    /// Una espina con su categoría y sus causas, con la base (donde toca la espina horizontal) en el origen.
    /// La categoría queda en el extremo y las causas, en preorden, entre ella y la espina horizontal, a la
    /// izquierda de la línea inclinada.
    /// </summary>
    private static Dictionary<Guid, Rect2D> Bone(LayoutItem category, double gh, double gv, bool below)
    {
        var rows = new List<(LayoutItem Item, int Level)>();
        var pending = new Stack<(LayoutItem Item, int Level)>();
        for (var i = category.Children.Count - 1; i >= 0; i--)
        {
            pending.Push((category.Children[i], 1));
        }

        while (pending.TryPop(out var row))
        {
            rows.Add(row);
            for (var i = row.Item.Children.Count - 1; i >= 0; i--)
            {
                pending.Push((row.Item.Children[i], row.Level + 1));
            }
        }

        // Se construye hacia arriba (y negativas) y, si va debajo, se refleja.
        var rects = new Dictionary<Guid, Rect2D>(rows.Count + 1);
        var cursor = -gv / 2;
        for (var i = rows.Count - 1; i >= 0; i--)
        {
            var (item, level) = rows[i];
            var top = cursor - item.Size.Height;
            var right = (Slope * (top + (item.Size.Height / 2))) - (gh / 2) - (gh * (level - 1));
            rects[item.Id] = new Rect2D(new Point2D(right - item.Size.Width, top), item.Size);
            cursor = top - gv;
        }

        var categoryTop = cursor - category.Size.Height;
        var categoryX = (Slope * (categoryTop + (category.Size.Height / 2))) - (category.Size.Width / 2);
        rects[category.Id] = new Rect2D(new Point2D(categoryX, categoryTop), category.Size);

        if (below)
        {
            foreach (var id in rects.Keys.ToList())
            {
                var r = rects[id];
                rects[id] = new Rect2D(new Point2D(r.Left, -r.Bottom), r.Size);
            }
        }

        return rects;
    }

    /// <summary>Contorno izquierdo o derecho de unos rectángulos (en x, por cada y), ampliados la mitad de la separación.</summary>
    private static Contour ContourOf(IEnumerable<Rect2D> rects, double gh, double gv, bool left)
    {
        var contour = Contour.Box(0, 0, 0);
        foreach (var r in rects)
        {
            var value = left ? r.Left - (gh / 2) : r.Right + (gh / 2);
            contour = Contour.Merge(contour, 0, Contour.Box(r.Top - (gv / 2), r.Bottom + (gv / 2), value), 0, takeMax: !left);
        }

        return contour;
    }
}
