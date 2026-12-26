using SGMM.Core.Geometry;
using SGMM.Core.Model;

namespace SGMM.Layout;

/// <summary>
/// Posición inicial de un nodo nuevo, para que no se monte sobre los que ya hay.
/// </summary>
/// <remarks>
/// <para>
/// Es una colocación sencilla, no una disposición automática: no mueve ningún nodo existente.
/// El nuevo hijo se coloca al lado de su padre, hacia fuera del nodo central (a la derecha si el
/// padre está a la derecha del central o es el central, a la izquierda si no), y debajo de los
/// subárboles de los hijos que ya tiene en ese lado. Si es el primero, queda centrado en altura
/// con el padre.
/// </para>
/// <para>
/// El tamaño de los nodos depende de cómo se dibujan, así que lo da quien llama.
/// </para>
/// </remarks>
public static class NewNodePlacement
{
    /// <summary>Separación horizontal entre un padre y sus hijos.</summary>
    public const double HorizontalGap = 56;

    /// <summary>Separación vertical entre el nodo nuevo y el subárbol que queda encima.</summary>
    public const double VerticalGap = 14;

    /// <summary>Calcula la posición (esquina superior izquierda) de un nuevo hijo.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="parentId">Padre del nodo nuevo.</param>
    /// <param name="newNodeSize">Tamaño del nodo nuevo.</param>
    /// <param name="sizeOf">Tamaño con el que se dibuja cada nodo existente.</param>
    /// <param name="toRight">
    /// Lado en el que se coloca: a la derecha (<see langword="true"/>) o a la izquierda del padre;
    /// <see langword="null"/> para el de siempre (hacia fuera del nodo central). Sirve para los hijos del
    /// central, que pueden ir a cualquiera de los dos lados.
    /// </param>
    /// <exception cref="KeyNotFoundException">Si el padre no existe.</exception>
    public static Point2D ForChild(MindMap map, Guid parentId, Size2D newNodeSize, Func<Node, Size2D> sizeOf, bool? toRight = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(sizeOf);

        var parent = map.GetNode(parentId);
        var parentRect = new Rect2D(parent.Position, sizeOf(parent));
        var rootCenterX = new Rect2D(map.Root.Position, sizeOf(map.Root)).Center.X;
        var right = toRight ?? (parent.IsRoot || parentRect.Center.X >= rootCenterX);

        var x = right
            ? parentRect.Right + HorizontalGap
            : parentRect.Left - HorizontalGap - newNodeSize.Width;

        double? lowestBottom = null;
        foreach (var child in map.GetChildren(parentId))
        {
            if (parent.IsRoot && (RectOf(child, sizeOf).Center.X >= rootCenterX) != right)
            {
                // Hijo del central en el otro lado: no cuenta para este.
                continue;
            }

            var bottom = SubtreeBottom(map, child, sizeOf);
            lowestBottom = lowestBottom is double b ? Math.Max(b, bottom) : bottom;
        }

        var y = lowestBottom is double lowest
            ? lowest + VerticalGap
            : parentRect.Center.Y - (newNodeSize.Height / 2);

        return new Point2D(x, y);
    }

    private static Rect2D RectOf(Node node, Func<Node, Size2D> sizeOf) => new(node.Position, sizeOf(node));

    private static double SubtreeBottom(MindMap map, Node node, Func<Node, Size2D> sizeOf)
    {
        var bottom = RectOf(node, sizeOf).Bottom;
        foreach (var descendant in map.GetDescendants(node.Id))
        {
            bottom = Math.Max(bottom, RectOf(descendant, sizeOf).Bottom);
        }

        return bottom;
    }
}
