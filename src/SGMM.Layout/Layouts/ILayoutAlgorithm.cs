using SGMM.Core.Geometry;
using SGMM.Core.Model;

namespace SGMM.Layout;

/// <summary>
/// Algoritmo de disposición automática: coloca un árbol de elementos sin que se solapen.
/// </summary>
/// <remarks>
/// <para>
/// Un algoritmo es geometría pura: no conoce el mapa ni WPF. Recibe el árbol que debe colocar
/// (<see cref="LayoutRequest.Root"/>), con el tamaño de cada elemento, y devuelve la esquina superior
/// izquierda de cada uno. La raíz se queda donde estaba (<see cref="LayoutItem.CurrentPosition"/>) y el
/// resto se coloca alrededor.
/// </para>
/// <para>
/// El resultado depende solo de la petición: la misma petición da siempre las mismas posiciones.
/// Para colocar un mapa entero, con las disposiciones propias de cada rama, use <see cref="MapLayout"/>.
/// </para>
/// </remarks>
public interface ILayoutAlgorithm
{
    /// <summary>Disposición que implementa.</summary>
    LayoutKind Kind { get; }

    /// <summary>Coloca todos los elementos del árbol.</summary>
    /// <param name="request">Árbol, separaciones y opciones.</param>
    /// <returns>Esquina superior izquierda de cada elemento, por su Id; la raíz, en su posición actual.</returns>
    IReadOnlyDictionary<Guid, Point2D> Arrange(LayoutRequest request);
}

/// <summary>Separación mínima entre dos elementos, en unidades lógicas.</summary>
/// <param name="Horizontal">Separación horizontal (entre bordes izquierdo y derecho).</param>
/// <param name="Vertical">Separación vertical (entre bordes superior e inferior).</param>
public readonly record struct LayoutSpacing(double Horizontal, double Vertical)
{
    /// <summary>Separaciones de una disposición del mapa.</summary>
    /// <param name="settings">Disposición del mapa.</param>
    public static LayoutSpacing From(LayoutSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var valid = settings.Normalized();
        return new LayoutSpacing(valid.HorizontalSpacing, valid.VerticalSpacing);
    }
}

/// <summary>Hacia dónde crecen las disposiciones que tienen un sentido horizontal.</summary>
public enum LayoutDirection
{
    /// <summary>
    /// A ambos lados: es la raíz de un árbol (el nodo central o un nodo libre). El mapa mental reparte
    /// las ramas a izquierda y derecha; el árbol horizontal crece hacia la derecha y la espina de pez
    /// tiene la cabeza a la derecha.
    /// </summary>
    Both,

    /// <summary>Hacia la derecha: la rama está a la derecha del nodo central.</summary>
    Right,

    /// <summary>Hacia la izquierda: la rama está a la izquierda del nodo central.</summary>
    Left,
}

/// <summary>Petición a un <see cref="ILayoutAlgorithm"/>.</summary>
/// <param name="Root">Raíz del árbol que se coloca; no se mueve.</param>
/// <param name="Spacing">Separación mínima entre elementos.</param>
public sealed record LayoutRequest(LayoutItem Root, LayoutSpacing Spacing)
{
    /// <summary>Sentido de crecimiento horizontal.</summary>
    public LayoutDirection Direction { get; init; } = LayoutDirection.Both;

    /// <summary>
    /// Solo en el mapa mental con <see cref="LayoutDirection.Both"/>: si es <see langword="true"/>, las
    /// ramas se reparten de nuevo entre izquierda y derecha para equilibrar la altura de los dos lados;
    /// si es <see langword="false"/>, cada rama se queda en el lado en el que está ahora.
    /// </summary>
    public bool Balance { get; init; }
}

/// <summary>Elemento que coloca un <see cref="ILayoutAlgorithm"/>: un nodo, o un bloque ya colocado.</summary>
public sealed class LayoutItem
{
    /// <summary>Crea un elemento.</summary>
    /// <param name="id">Identificador (normalmente, el Id del nodo).</param>
    /// <param name="size">Tamaño del elemento.</param>
    /// <param name="currentPosition">Esquina superior izquierda actual.</param>
    /// <param name="children">Hijos, en orden.</param>
    public LayoutItem(Guid id, Size2D size, Point2D currentPosition, IReadOnlyList<LayoutItem>? children = null)
    {
        Id = id;
        Size = size;
        CurrentPosition = currentPosition;
        Children = children ?? [];
    }

    /// <summary>Identificador.</summary>
    public Guid Id { get; }

    /// <summary>Tamaño.</summary>
    public Size2D Size { get; }

    /// <summary>Esquina superior izquierda actual. La raíz se queda en ella.</summary>
    public Point2D CurrentPosition { get; }

    /// <summary>Rectángulo actual.</summary>
    public Rect2D CurrentBounds => new(CurrentPosition, Size);

    /// <summary>Hijos, en orden.</summary>
    public IReadOnlyList<LayoutItem> Children { get; }

    /// <summary>Recorre el elemento y todos sus descendientes en preorden.</summary>
    public IEnumerable<LayoutItem> Preorder()
    {
        var pending = new Stack<LayoutItem>();
        pending.Push(this);
        while (pending.TryPop(out var item))
        {
            yield return item;
            for (var i = item.Children.Count - 1; i >= 0; i--)
            {
                pending.Push(item.Children[i]);
            }
        }
    }
}
