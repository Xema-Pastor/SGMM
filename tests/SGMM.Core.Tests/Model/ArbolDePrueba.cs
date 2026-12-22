using SGMM.Core.Model;

namespace SGMM.Core.Tests.Model;

/// <summary>
/// Mapa de prueba con esta estructura:
/// <code>
/// Central
/// ├─ A
/// │  ├─ A1
/// │  │  └─ A1a
/// │  └─ A2
/// └─ B
/// </code>
/// </summary>
internal sealed class ArbolDePrueba
{
    public ArbolDePrueba()
    {
        Mapa = MindMap.Create("Central", "Pruebas");
        Central = Mapa.Root;
        A = Mapa.AddChild(Central.Id, "A");
        A1 = Mapa.AddChild(A.Id, "A1");
        A1a = Mapa.AddChild(A1.Id, "A1a");
        A2 = Mapa.AddChild(A.Id, "A2");
        B = Mapa.AddChild(Central.Id, "B");
    }

    public MindMap Mapa { get; }

    public Node Central { get; }

    public Node A { get; }

    public Node A1 { get; }

    public Node A1a { get; }

    public Node A2 { get; }

    public Node B { get; }

    public static IEnumerable<string> Textos(IEnumerable<Node> nodos) => nodos.Select(n => n.Text);
}

internal sealed class RelojFijo(DateTimeOffset ahora) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => ahora;
}
