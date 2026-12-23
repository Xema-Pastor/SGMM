using SGMM.Core.Geometry;
using SGMM.Core.Model;

namespace SGMM.Layout;

/// <summary>Dirección de una flecha del teclado.</summary>
public enum NavigationDirection
{
    /// <summary>Flecha arriba.</summary>
    Up,

    /// <summary>Flecha abajo.</summary>
    Down,

    /// <summary>Flecha izquierda.</summary>
    Left,

    /// <summary>Flecha derecha.</summary>
    Right,
}

/// <summary>
/// Nodo al que se pasa con las flechas del teclado, como en XMind y MindManager.
/// </summary>
/// <remarks>
/// <para>
/// Izquierda y derecha siguen la jerarquía. Hacia fuera del nodo central (a la derecha en la mitad
/// derecha del mapa, a la izquierda en la izquierda) se baja al hijo visible más cercano en altura;
/// hacia dentro se sube al padre. Desde el central se baja al hijo más cercano del lado pedido.
/// </para>
/// <para>
/// Arriba y abajo pasan al hermano visible más cercano en esa dirección (del mismo lado del central,
/// si el padre es el central). Si no hay ninguno, se busca por posición el nodo visible más cercano en
/// esa dirección, dando más peso a la distancia horizontal para preferir los del mismo nivel.
/// </para>
/// <para>Los nodos ocultos por una rama plegada no cuentan.</para>
/// </remarks>
public static class NodeNavigation
{
    // Peso de la distancia lateral frente a la distancia en la dirección pedida en la búsqueda por posición.
    private const double LateralWeight = 2;

    /// <summary>Busca el nodo al que se pasa desde <paramref name="fromId"/>.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="fromId">Nodo de partida.</param>
    /// <param name="direction">Dirección.</param>
    /// <param name="sizeOf">Tamaño con el que se dibuja cada nodo.</param>
    /// <returns>El nodo de destino, o <see langword="null"/> si no hay ninguno en esa dirección.</returns>
    /// <exception cref="KeyNotFoundException">Si el nodo de partida no existe.</exception>
    public static Guid? Find(MindMap map, Guid fromId, NavigationDirection direction, Func<Node, Size2D> sizeOf)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(sizeOf);
        var from = map.GetNode(fromId);
        var rootCenterX = Center(map.Root, sizeOf).X;

        return direction switch
        {
            NavigationDirection.Left => Horizontal(map, from, toRight: false, rootCenterX, sizeOf),
            NavigationDirection.Right => Horizontal(map, from, toRight: true, rootCenterX, sizeOf),
            NavigationDirection.Up => Vertical(map, from, down: false, rootCenterX, sizeOf),
            NavigationDirection.Down => Vertical(map, from, down: true, rootCenterX, sizeOf),
            _ => throw new ArgumentOutOfRangeException(nameof(direction), direction, "Dirección desconocida."),
        };
    }

    private static Guid? Horizontal(MindMap map, Node from, bool toRight, double rootCenterX, Func<Node, Size2D> sizeOf)
    {
        var center = Center(from, sizeOf);
        var outward = from.IsRoot || (center.X >= rootCenterX) == toRight;
        if (!outward)
        {
            return from.ParentId;
        }

        if (from.IsCollapsed)
        {
            return null;
        }

        // Hijos del lado pedido: desde el central, los de ese lado; desde otro nodo, todos (están hacia fuera).
        var children = map.GetChildren(from.Id)
            .Where(c => !from.IsRoot || (Center(c, sizeOf).X >= rootCenterX) == toRight)
            .ToList();
        return children.Count == 0
            ? null
            : children.MinBy(c => Math.Abs(Center(c, sizeOf).Y - center.Y))!.Id;
    }

    private static Guid? Vertical(MindMap map, Node from, bool down, double rootCenterX, Func<Node, Size2D> sizeOf)
    {
        var center = Center(from, sizeOf);
        if (from.ParentId is Guid parentId)
        {
            var parent = map.GetNode(parentId);
            var rightSide = center.X >= rootCenterX;
            var sibling = map.GetChildren(parentId)
                .Where(s => s.Id != from.Id && (!parent.IsRoot || (Center(s, sizeOf).X >= rootCenterX) == rightSide))
                .Select(s => (Node: s, Dy: Center(s, sizeOf).Y - center.Y))
                .Where(s => down ? s.Dy > 0 : s.Dy < 0)
                .OrderBy(s => Math.Abs(s.Dy))
                .FirstOrDefault();
            if (sibling.Node is not null)
            {
                return sibling.Node.Id;
            }
        }

        // Sin hermanos en esa dirección: el nodo visible más cercano por posición, cuyo centro quede
        // más allá del borde del nodo de partida (así no se elige uno que está casi a la misma altura).
        var fromRect = new Rect2D(from.Position, sizeOf(from));
        var edge = down ? fromRect.Bottom : fromRect.Top;
        Guid? best = null;
        var bestScore = double.PositiveInfinity;
        foreach (var node in map.Nodes)
        {
            if (node.Id == from.Id || map.IsHidden(node.Id))
            {
                continue;
            }

            var other = Center(node, sizeOf);
            if (down ? other.Y <= edge : other.Y >= edge)
            {
                continue;
            }

            var dy = Math.Abs(other.Y - center.Y);

            var score = dy + (LateralWeight * Math.Abs(other.X - center.X));
            if (score < bestScore || (score == bestScore && best is Guid b && node.Id.CompareTo(b) < 0))
            {
                bestScore = score;
                best = node.Id;
            }
        }

        return best;
    }

    private static Point2D Center(Node node, Func<Node, Size2D> sizeOf) => new Rect2D(node.Position, sizeOf(node)).Center;
}
