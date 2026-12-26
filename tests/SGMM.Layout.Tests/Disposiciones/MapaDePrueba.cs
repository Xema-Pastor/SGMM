using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.Layout.Tests.Disposiciones;

/// <summary>
/// Mapas de prueba para las disposiciones: aleatorios (con semilla, siempre iguales) o escritos a mano,
/// con el tamaño de cada nodo guardado aparte.
/// </summary>
internal sealed class MapaDePrueba
{
    private readonly Dictionary<Guid, Size2D> _tamanos;

    private MapaDePrueba(MindMap mapa, Dictionary<Guid, Size2D> tamanos)
    {
        Mapa = mapa;
        _tamanos = tamanos;
    }

    public MindMap Mapa { get; }

    public Size2D TamanoDe(Node nodo) => _tamanos[nodo.Id];

    public Node Nodo(string texto) => Mapa.Nodes.Single(n => n.Text == texto);

    /// <summary>
    /// Mapa aleatorio con nodos de tamaños distintos, algunos plegados y, si se pide, algunas ramas con
    /// disposición propia.
    /// </summary>
    public static MapaDePrueba Aleatorio(int semilla, LayoutKind disposicion, int nodos = 60, bool conRamasPropias = false, bool conPlegados = true)
    {
        var azar = new Random(semilla);
        var tamanos = new Dictionary<Guid, Size2D>();
        var contador = 0;

        NodeSnapshot Crear(int nivel, bool esCentral)
        {
            var id = Guid.NewGuid();
            tamanos[id] = new Size2D(30 + azar.Next(190), 16 + azar.Next(75));
            contador++;
            var hijos = new List<NodeSnapshot>();
            var maximo = nivel == 0 ? 7 : Math.Max(0, 5 - nivel);
            var cuantos = azar.Next(maximo + 1);
            for (var i = 0; i < cuantos && contador < nodos; i++)
            {
                hijos.Add(Crear(nivel + 1, esCentral: false));
            }

            LayoutKind? propia = null;
            if (conRamasPropias && !esCentral && hijos.Count > 0 && azar.Next(5) == 0)
            {
                propia = (LayoutKind)azar.Next(7);
            }

            return new NodeSnapshot
            {
                Id = id,
                Text = $"n{contador}",
                NodeTypeId = esCentral ? BuiltInStyleIds.CentralNode : BuiltInStyleIds.SecondaryNode,
                Position = new Point2D(azar.Next(-400, 400), azar.Next(-300, 300)),
                Branch = esCentral ? null : new BranchSnapshot { Id = Guid.NewGuid(), ConnectorTypeId = BuiltInStyleIds.HierarchicalConnector },
                IsCollapsed = conPlegados && !esCentral && hijos.Count > 0 && azar.Next(6) == 0,
                BranchLayout = propia,
                Children = hijos,
            };
        }

        var central = Crear(0, esCentral: true) with { Position = new Point2D(0, 0) };
        while (contador < nodos)
        {
            // Si el árbol se ha quedado corto, se añaden más ramas al central.
            central = central with { Children = [.. central.Children, Crear(1, esCentral: false)] };
        }

        return Construir(central, disposicion, tamanos);
    }

    /// <summary>
    /// Mapa escrito a mano: cada línea es un nodo con dos espacios de sangría por nivel; la primera es el
    /// central. Todos los nodos miden 100 × 40 salvo que se indique otra cosa en <paramref name="tamanos"/>.
    /// </summary>
    public static MapaDePrueba Desde(LayoutKind disposicion, string arbol, IReadOnlyDictionary<string, Size2D>? tamanos = null)
    {
        var entradas = arbol.Split('\n')
            .Select(l => l.TrimEnd('\r'))
            .Where(l => l.Trim().Length > 0)
            .Select(l => (Nivel: (l.Length - l.TrimStart().Length) / 2, Texto: l.Trim()))
            .ToList();
        var minimo = entradas.Min(e => e.Nivel);
        entradas = [.. entradas.Select(e => (e.Nivel - minimo, e.Texto))];
        var porId = new Dictionary<Guid, Size2D>();

        // Todos los nodos empiezan a la derecha del central, en posiciones distintas.
        var x = 0;
        NodeSnapshot Construye(int indice, out int siguiente)
        {
            var (nivel, texto) = entradas[indice];
            var id = Guid.NewGuid();
            porId[id] = tamanos is not null && tamanos.TryGetValue(texto, out var t) ? t : new Size2D(100, 40);
            var hijos = new List<NodeSnapshot>();
            siguiente = indice + 1;
            while (siguiente < entradas.Count && entradas[siguiente].Nivel > nivel)
            {
                hijos.Add(Construye(siguiente, out siguiente));
            }

            x += 10;
            return new NodeSnapshot
            {
                Id = id,
                Text = texto,
                NodeTypeId = nivel == 0 ? BuiltInStyleIds.CentralNode : BuiltInStyleIds.SecondaryNode,
                Position = nivel == 0 ? default : new Point2D(150 + x, x),
                Branch = nivel == 0 ? null : new BranchSnapshot { Id = Guid.NewGuid(), ConnectorTypeId = BuiltInStyleIds.HierarchicalConnector },
                Children = hijos,
            };
        }

        var central = Construye(0, out _);
        return Construir(central, disposicion, porId);
    }

    private static MapaDePrueba Construir(NodeSnapshot central, LayoutKind disposicion, Dictionary<Guid, Size2D> tamanos)
    {
        var paleta = MindMap.Create("x", "y").Palette;
        var mapa = MindMap.Restore(new MapSnapshot
        {
            Id = Guid.NewGuid(),
            Title = "Pruebas",
            Metadata = new MapMetadata("Pruebas", default, default),
            Layout = new LayoutSettings { Kind = disposicion },
            NodeTypes = [.. paleta.NodeTypes],
            ConnectorTypes = [.. paleta.ConnectorTypes],
            GroupTypes = [.. paleta.GroupTypes],
            Root = central,
        });
        return new MapaDePrueba(mapa, tamanos);
    }

    /// <summary>Aplica unas posiciones al mapa con el comando de mover nodos.</summary>
    public void Aplicar(IReadOnlyDictionary<Guid, Point2D> posiciones) => new MoveNodesCommand(Mapa, posiciones).Execute();

    /// <summary>Cambia la disposición del mapa con su comando.</summary>
    public void CambiarDisposicion(LayoutKind disposicion) =>
        new SetLayoutSettingsCommand(Mapa, Mapa.Layout with { Kind = disposicion }).Execute();

    /// <summary>Rectángulo de un nodo en las posiciones indicadas.</summary>
    public Rect2D Rect(IReadOnlyDictionary<Guid, Point2D> posiciones, Node nodo) => new(posiciones[nodo.Id], TamanoDe(nodo));

    /// <summary>Parejas de nodos visibles que se solapan con las posiciones indicadas.</summary>
    public List<string> Solapamientos(IReadOnlyDictionary<Guid, Point2D> posiciones)
    {
        var visibles = Mapa.Nodes.Where(n => !Mapa.IsHidden(n.Id)).ToList();
        var problemas = new List<string>();
        for (var i = 0; i < visibles.Count; i++)
        {
            var a = Rect(posiciones, visibles[i]);
            for (var j = i + 1; j < visibles.Count; j++)
            {
                var b = Rect(posiciones, visibles[j]);
                const double Tolerancia = 1e-6;
                if (a.Left < b.Right - Tolerancia && b.Left < a.Right - Tolerancia && a.Top < b.Bottom - Tolerancia && b.Top < a.Bottom - Tolerancia)
                {
                    problemas.Add($"{visibles[i].Text} {a} se solapa con {visibles[j].Text} {b}");
                }
            }
        }

        return problemas;
    }
}
