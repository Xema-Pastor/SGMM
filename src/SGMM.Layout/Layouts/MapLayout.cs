using SGMM.Core.Geometry;
using SGMM.Core.Model;

namespace SGMM.Layout;

/// <summary>
/// Disposición de un mapa: aplica a cada parte del mapa su <see cref="ILayoutAlgorithm"/> y combina los
/// resultados.
/// </summary>
/// <remarks>
/// <para>
/// El nodo central se queda donde está y el resto se coloca a su alrededor con la disposición del mapa
/// (<see cref="LayoutSettings.Kind"/>). Una rama con disposición propia (<see cref="Node.BranchLayout"/>)
/// se coloca primero con la suya y después su padre la trata como un único bloque rectangular, de modo que
/// tampoco se solapa con el resto. Los nodos libres se quedan donde están y sus descendientes se colocan
/// igual que los del central.
/// </para>
/// <para>
/// En las partes con disposición libre nada se mueve, salvo las ramas que tienen una disposición
/// automática propia, que se colocan alrededor de su nodo.
/// </para>
/// <para>
/// Respeta las ramas plegadas: sus descendientes ocultos no ocupan sitio y se desplazan lo mismo que el nodo
/// plegado, para que al desplegarlo aparezcan junto a él.
/// </para>
/// <para>El resultado depende solo del mapa y de los tamaños: el mismo mapa da siempre las mismas posiciones.</para>
/// </remarks>
public static class MapLayout
{
    private static readonly ILayoutAlgorithm[] AllAlgorithms =
    [
        new MindMapLayout(),
        new VerticalTreeLayout(),
        new HorizontalTreeLayout(),
        new OrgChartLayout(),
        new FishboneLayout(),
        new RadialLayout(),
        new FreeLayout(),
    ];

    /// <summary>Todos los algoritmos disponibles, uno por cada <see cref="LayoutKind"/>.</summary>
    public static IReadOnlyList<ILayoutAlgorithm> Algorithms => AllAlgorithms;

    /// <summary>Algoritmo de una disposición.</summary>
    /// <param name="kind">Disposición.</param>
    /// <exception cref="ArgumentOutOfRangeException">Si la disposición no es un valor conocido.</exception>
    public static ILayoutAlgorithm GetAlgorithm(LayoutKind kind) =>
        Array.Find(AllAlgorithms, a => a.Kind == kind)
        ?? throw new ArgumentOutOfRangeException(nameof(kind), kind, "Disposición desconocida.");

    /// <summary>
    /// Indica si colocar el mapa puede mover algún nodo: la disposición del mapa es automática o alguna
    /// rama tiene una disposición automática propia.
    /// </summary>
    /// <param name="map">Mapa.</param>
    public static bool HasAutomaticLayout(MindMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return map.Layout.IsAutomatic || map.Nodes.Any(n => n.BranchLayout is LayoutKind kind && kind != LayoutKind.Free);
    }

    /// <summary>Coloca todo el mapa.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="sizeOf">Tamaño con el que se dibuja cada nodo.</param>
    /// <param name="balance">
    /// Si el mapa mental reparte de nuevo las ramas del central (y de los nodos libres) entre izquierda y
    /// derecha; si no, cada rama se queda en su lado.
    /// </param>
    /// <returns>Posición (esquina superior izquierda) de cada nodo del mapa, incluidos los ocultos.</returns>
    public static IReadOnlyDictionary<Guid, Point2D> Arrange(MindMap map, Func<Node, Size2D> sizeOf, bool balance = false)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(sizeOf);
        var context = new Context(map, sizeOf, balance);
        var result = context.ArrangeRegion(map.Root, map.Layout.Kind, LayoutDirection.Both);
        foreach (var floating in map.FloatingNodes)
        {
            foreach (var (id, position) in context.ArrangeRegion(floating, map.GetChildrenLayout(floating.Id), LayoutDirection.Both))
            {
                result[id] = position;
            }
        }

        context.AddHidden(result, map.Nodes);
        return result;
    }

    /// <summary>
    /// Coloca solo una rama: el nodo indicado se queda donde está y sus descendientes se colocan con la
    /// disposición que les corresponde (<see cref="MindMap.GetChildrenLayout(Guid)"/>).
    /// </summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeId">Nodo de la rama.</param>
    /// <param name="sizeOf">Tamaño con el que se dibuja cada nodo.</param>
    /// <param name="balance">Como en <see cref="Arrange"/>; solo afecta si el nodo es la raíz de un árbol.</param>
    /// <returns>Posición del nodo y de todos sus descendientes, incluidos los ocultos.</returns>
    /// <exception cref="KeyNotFoundException">Si el nodo no existe.</exception>
    public static IReadOnlyDictionary<Guid, Point2D> ArrangeBranch(MindMap map, Guid nodeId, Func<Node, Size2D> sizeOf, bool balance = false)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(sizeOf);
        var node = map.GetNode(nodeId);
        var context = new Context(map, sizeOf, balance);
        var result = context.ArrangeRegion(node, map.GetChildrenLayout(nodeId), context.DirectionOf(node, node.Position));
        context.AddHidden(result, map.GetDescendants(nodeId));
        return result;
    }

    /// <summary>
    /// Posición entre sus hermanos que corresponde a un nodo arrastrado y soltado con su centro en
    /// <paramref name="dropCenter"/>, según la disposición de su padre: de arriba abajo en los árboles
    /// horizontales y el mapa mental (en el lado en que se suelta), de izquierda a derecha en el árbol vertical
    /// y el organigrama, por la distancia a la cabeza en la espina de pez y en el sentido de las agujas del
    /// reloj en la radial.
    /// </summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeId">Nodo arrastrado.</param>
    /// <param name="dropCenter">Centro del nodo al soltarlo.</param>
    /// <param name="sizeOf">Tamaño con el que se dibuja cada nodo.</param>
    /// <returns>
    /// Posición entre los hermanos, contada sin el propio nodo; <see langword="null"/> si el nodo no tiene
    /// padre o la disposición de su padre es libre.
    /// </returns>
    /// <exception cref="KeyNotFoundException">Si el nodo no existe.</exception>
    public static int? SiblingIndexForDrop(MindMap map, Guid nodeId, Point2D dropCenter, Func<Node, Size2D> sizeOf)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(sizeOf);
        var node = map.GetNode(nodeId);
        if (node.ParentId is not Guid parentId)
        {
            return null;
        }

        var kind = map.GetChildrenLayout(parentId);
        if (kind == LayoutKind.Free)
        {
            return null;
        }

        var parent = map.GetNode(parentId);
        var siblings = map.GetChildren(parentId).Where(n => n.Id != nodeId).ToList();
        Point2D CenterOf(Node n) => new Rect2D(n.Position, sizeOf(n)).Center;
        var parentCenter = CenterOf(parent);
        var centers = siblings.Select(CenterOf).ToList();
        switch (kind)
        {
            case LayoutKind.MindMap when parent.ParentId is null:
                return IndexOnSide(centers, parentCenter, dropCenter);
            case LayoutKind.MindMap or LayoutKind.HorizontalTree:
                return centers.Count(c => c.Y < dropCenter.Y);
            case LayoutKind.VerticalTree or LayoutKind.OrgChart:
                return centers.Count(c => c.X < dropCenter.X);
            case LayoutKind.Fishbone when IsRegionRoot(map, parent):
                return centers.Count(c => Math.Abs(c.X - parentCenter.X) < Math.Abs(dropCenter.X - parentCenter.X));
            case LayoutKind.Fishbone:
                return centers.Count(c => Math.Abs(c.Y - parentCenter.Y) < Math.Abs(dropCenter.Y - parentCenter.Y));
            default:
                var hub = parent;
                while (!IsRegionRoot(map, hub))
                {
                    hub = map.GetNode(hub.ParentId!.Value);
                }

                return IndexByAngle(centers, CenterOf(hub), dropCenter);
        }
    }

    /// <summary>
    /// Lado en el que conviene crear un hijo nuevo de <paramref name="parentId"/>: con el mapa mental en la
    /// raíz de un árbol, el lado que tiene menos altura ocupada; en los demás casos, <see langword="null"/>
    /// (la colocación habitual ya sirve).
    /// </summary>
    /// <param name="map">Mapa.</param>
    /// <param name="parentId">Padre del nodo nuevo.</param>
    /// <param name="sizeOf">Tamaño con el que se dibuja cada nodo.</param>
    /// <exception cref="KeyNotFoundException">Si el nodo no existe.</exception>
    public static LayoutDirection? PreferredSideForNewChild(MindMap map, Guid parentId, Func<Node, Size2D> sizeOf)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(sizeOf);
        var parent = map.GetNode(parentId);
        if (parent.ParentId is not null || map.GetChildrenLayout(parentId) != LayoutKind.MindMap)
        {
            return null;
        }

        var context = new Context(map, sizeOf, balance: false);
        var item = context.BuildItem(parent, LayoutKind.MindMap, new Dictionary<Guid, Block>(), LayoutDirection.Right);
        return MindMapLayout.PreferredSideForNewBranch(item, LayoutSpacing.From(map.Layout));
    }

    /// <summary>
    /// Indica si el nodo empieza una zona con su propia disposición: es la raíz de un árbol o tiene una
    /// disposición propia distinta de la de su padre.
    /// </summary>
    private static bool IsRegionRoot(MindMap map, Node node) =>
        node.ParentId is not Guid parentId
        || (node.BranchLayout is LayoutKind own && own != map.GetChildrenLayout(parentId));

    private static int IndexOnSide(List<Point2D> centers, Point2D parentCenter, Point2D drop)
    {
        var dropLeft = drop.X < parentCenter.X;
        var sameSide = Enumerable.Range(0, centers.Count).Where(i => centers[i].X < parentCenter.X == dropLeft).ToList();
        if (sameSide.Count == 0)
        {
            return centers.Count;
        }

        var above = sameSide.Count(i => centers[i].Y < drop.Y);
        return above == 0 ? sameSide[0] : sameSide[above - 1] + 1;
    }

    private static int IndexByAngle(List<Point2D> centers, Point2D hub, Point2D drop)
    {
        if (centers.Count == 0)
        {
            return 0;
        }

        double AngleOf(Point2D p) => Math.Atan2(p.Y - hub.Y, p.X - hub.X);
        var first = AngleOf(centers[0]);
        var last = AngleOf(centers[^1]);

        // El corte va en mitad del hueco que hay entre el último hermano y el primero.
        var gapBefore = Normalize(first - last);
        var origin = first - (gapBefore == 0 ? Math.PI : gapBefore / 2);
        double Around(Point2D p) => Normalize(AngleOf(p) - origin);
        var dropAngle = Around(drop);
        return centers.Count(c => Around(c) < dropAngle);
    }

    /// <summary>Ángulo equivalente en [0, 2π).</summary>
    private static double Normalize(double angle)
    {
        var turn = 2 * Math.PI;
        var result = angle % turn;
        return result < 0 ? result + turn : result;
    }

    /// <summary>Estado de una colocación: mapa, tamaños (calculados una sola vez) y opciones.</summary>
    private sealed class Context(MindMap map, Func<Node, Size2D> sizeOf, bool balance)
    {
        private readonly Dictionary<Guid, Size2D> _sizes = [];
        private readonly LayoutSpacing _spacing = LayoutSpacing.From(map.Layout);

        public Size2D SizeOf(Node node)
        {
            if (!_sizes.TryGetValue(node.Id, out var size))
            {
                size = sizeOf(node);
                _sizes[node.Id] = size;
            }

            return size;
        }

        /// <summary>
        /// Sentido de una rama: a ambos lados si es la raíz de un árbol; si no, hacia el lado del nodo
        /// central (o del nodo libre del que cuelga) en el que queda el nodo en <paramref name="position"/>.
        /// </summary>
        public LayoutDirection DirectionOf(Node node, Point2D position)
        {
            if (node.ParentId is null)
            {
                return LayoutDirection.Both;
            }

            var top = node;
            while (top.ParentId is Guid parentId)
            {
                top = map.GetNode(parentId);
            }

            var topCenter = new Rect2D(top.Position, SizeOf(top)).Center.X;
            var center = position.X + (SizeOf(node).Width / 2);
            return center < topCenter ? LayoutDirection.Left : LayoutDirection.Right;
        }

        /// <summary>
        /// Coloca la zona que empieza en <paramref name="start"/> con la disposición <paramref name="kind"/>:
        /// el nodo se queda donde está. Devuelve las posiciones de los nodos visibles de la zona y de las
        /// ramas con disposición propia que contiene.
        /// </summary>
        /// <remarks>
        /// Las ramas con disposición propia heredan el sentido de la zona en la que están, nunca lo deducen de
        /// dónde están sus nodos: así, colocar dos veces el mismo mapa da el mismo resultado. En el mapa
        /// mental, el lado de cada rama del central se conoce después de colocarlo; los bloques se calculan
        /// hacia la derecha y, si su rama ha quedado a la izquierda, se calculan de nuevo hacia la izquierda
        /// (el reflejo ocupa lo mismo, así que cabe en el mismo sitio).
        /// </remarks>
        public Dictionary<Guid, Point2D> ArrangeRegion(Node start, LayoutKind kind, LayoutDirection direction)
        {
            if (kind == LayoutKind.Free)
            {
                return ArrangeFree(start, direction);
            }

            var inner = direction != LayoutDirection.Both ? direction
                : kind == LayoutKind.Fishbone ? LayoutDirection.Left
                : LayoutDirection.Right;
            var blocks = new Dictionary<Guid, Block>();
            var item = BuildItem(start, kind, blocks, inner);
            var request = new LayoutRequest(item, _spacing)
            {
                Direction = direction,
                Balance = balance && direction == LayoutDirection.Both,
            };
            var placed = GetAlgorithm(kind).Arrange(request);

            if (blocks.Count > 0 && kind == LayoutKind.MindMap && direction == LayoutDirection.Both)
            {
                FlipBlocksOnTheLeft(start, item, placed, blocks);
            }

            var result = new Dictionary<Guid, Point2D>(placed.Count);
            foreach (var (id, position) in placed)
            {
                if (blocks.TryGetValue(id, out var block))
                {
                    var dx = position.X - block.Bounds.Left;
                    var dy = position.Y - block.Bounds.Top;
                    foreach (var (inBlock, p) in block.Positions)
                    {
                        result[inBlock] = p.Offset(dx, dy);
                    }
                }
                else
                {
                    result[id] = position;
                }
            }

            return result;
        }

        /// <summary>
        /// Árbol de elementos de la zona: los nodos visibles, con las ramas de disposición propia convertidas
        /// en bloques ya colocados (sin hijos), con el sentido <paramref name="direction"/>. Se construye sin
        /// recursión.
        /// </summary>
        public LayoutItem BuildItem(Node start, LayoutKind kind, Dictionary<Guid, Block> blocks, LayoutDirection direction)
        {
            var order = new List<(Node Node, int Parent, bool IsBlock)>();
            var pending = new Stack<(Node Node, int Parent)>();
            pending.Push((start, -1));
            while (pending.TryPop(out var next))
            {
                var node = next.Node;
                var isBlock = node != start && node.BranchLayout is LayoutKind own && own != kind;
                order.Add((node, next.Parent, isBlock));
                if (isBlock || node.IsCollapsed)
                {
                    continue;
                }

                var children = map.GetChildren(node.Id);
                var index = order.Count - 1;
                for (var i = children.Count - 1; i >= 0; i--)
                {
                    pending.Push((children[i], index));
                }
            }

            var childItems = new List<LayoutItem>[order.Count];
            LayoutItem? built = null;
            for (var i = order.Count - 1; i >= 0; i--)
            {
                var (node, parent, isBlock) = order[i];
                LayoutItem item;
                if (isBlock)
                {
                    var block = MakeBlock(node, direction);
                    blocks[node.Id] = block;
                    item = new LayoutItem(node.Id, block.Bounds.Size, block.Bounds.Location);
                }
                else
                {
                    var kids = childItems[i] ?? [];
                    kids.Reverse();
                    item = new LayoutItem(node.Id, SizeOf(node), node.Position, kids);
                }

                if (parent >= 0)
                {
                    (childItems[parent] ??= []).Add(item);
                }

                built = item;
            }

            return built!;
        }

        /// <summary>Añade las posiciones de los nodos ocultos: cada uno se mueve lo mismo que su antepasado visible.</summary>
        public void AddHidden(Dictionary<Guid, Point2D> result, IEnumerable<Node> nodes)
        {
            foreach (var node in nodes)
            {
                if (result.ContainsKey(node.Id))
                {
                    continue;
                }

                var anchor = node;
                while (!result.ContainsKey(anchor.Id) && anchor.ParentId is Guid parentId)
                {
                    anchor = map.GetNode(parentId);
                }

                if (result.TryGetValue(anchor.Id, out var anchorPosition))
                {
                    var dx = anchorPosition.X - anchor.Position.X;
                    var dy = anchorPosition.Y - anchor.Position.Y;
                    result[node.Id] = node.Position.Offset(dx, dy);
                }
            }
        }

        /// <summary>
        /// Zona libre: sus nodos no se mueven. Las ramas con una disposición automática propia se colocan
        /// alrededor de su nodo, con el sentido de la zona o, en la raíz de un árbol (donde los nodos los
        /// coloca el usuario), con el del lado del nodo central en que están.
        /// </summary>
        private Dictionary<Guid, Point2D> ArrangeFree(Node start, LayoutDirection direction)
        {
            var result = new Dictionary<Guid, Point2D> { [start.Id] = start.Position };
            var pending = new Stack<Node>();
            pending.Push(start);
            while (pending.TryPop(out var node))
            {
                if (node.IsCollapsed)
                {
                    continue;
                }

                foreach (var child in map.GetChildren(node.Id))
                {
                    if (child.BranchLayout is LayoutKind own && own != LayoutKind.Free)
                    {
                        var childDirection = direction == LayoutDirection.Both ? DirectionOf(child, child.Position) : direction;
                        foreach (var (id, position) in ArrangeRegion(child, own, childDirection))
                        {
                            result[id] = position;
                        }
                    }
                    else
                    {
                        result[child.Id] = child.Position;
                        pending.Push(child);
                    }
                }
            }

            return result;
        }

        private Block MakeBlock(Node node, LayoutDirection direction)
        {
            var positions = ArrangeRegion(node, node.BranchLayout!.Value, direction);
            return new Block(positions, BoundsOf(positions));
        }

        /// <summary>
        /// En el mapa mental, vuelve a calcular hacia la izquierda los bloques de las ramas que han quedado a
        /// la izquierda del central. Si el bloque reflejado no ocupa lo mismo (por ejemplo, porque contiene
        /// nodos colocados a mano), se deja como estaba.
        /// </summary>
        private void FlipBlocksOnTheLeft(Node start, LayoutItem item, IReadOnlyDictionary<Guid, Point2D> placed, Dictionary<Guid, Block> blocks)
        {
            var rootCenter = new Rect2D(start.Position, SizeOf(start)).Center.X;
            foreach (var branch in item.Children)
            {
                if (placed[branch.Id].X + (branch.Size.Width / 2) >= rootCenter)
                {
                    continue;
                }

                foreach (var inBranch in branch.Preorder())
                {
                    if (!blocks.TryGetValue(inBranch.Id, out var block))
                    {
                        continue;
                    }

                    var node = map.GetNode(inBranch.Id);
                    var flipped = ArrangeRegion(node, node.BranchLayout!.Value, LayoutDirection.Left);
                    var bounds = BoundsOf(flipped);
                    if (Math.Abs(bounds.Size.Width - block.Bounds.Size.Width) < 1e-6
                        && Math.Abs(bounds.Size.Height - block.Bounds.Size.Height) < 1e-6)
                    {
                        blocks[inBranch.Id] = new Block(flipped, bounds);
                    }
                }
            }
        }

        private Rect2D BoundsOf(Dictionary<Guid, Point2D> positions)
        {
            double left = double.PositiveInfinity, top = double.PositiveInfinity;
            double right = double.NegativeInfinity, bottom = double.NegativeInfinity;
            foreach (var (id, position) in positions)
            {
                var size = SizeOf(map.GetNode(id));
                left = Math.Min(left, position.X);
                top = Math.Min(top, position.Y);
                right = Math.Max(right, position.X + size.Width);
                bottom = Math.Max(bottom, position.Y + size.Height);
            }

            return new Rect2D(new Point2D(left, top), new Size2D(right - left, bottom - top));
        }
    }

    /// <summary>Rama con disposición propia ya colocada, que su padre trata como un único rectángulo.</summary>
    private sealed record Block(Dictionary<Guid, Point2D> Positions, Rect2D Bounds);
}
