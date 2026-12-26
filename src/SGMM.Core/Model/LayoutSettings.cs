namespace SGMM.Core.Model;

/// <summary>Disposición de los nodos: cómo se colocan los hijos respecto a su padre.</summary>
/// <remarks>Los valores numéricos son estables: no se reordenan ni se reutilizan.</remarks>
public enum LayoutKind
{
    /// <summary>Libre: cada nodo queda donde lo deja el usuario; nada se recoloca solo.</summary>
    Free = 0,

    /// <summary>Mapa mental: ramas a izquierda y derecha del nodo central, equilibradas.</summary>
    MindMap = 1,

    /// <summary>Árbol vertical: los hijos debajo del padre; cada nodo justo debajo del suyo.</summary>
    VerticalTree = 2,

    /// <summary>Árbol horizontal: los hijos a un lado del padre, hacia fuera del nodo central.</summary>
    HorizontalTree = 3,

    /// <summary>Organigrama: de arriba abajo, con todos los nodos de un mismo nivel alineados.</summary>
    OrgChart = 4,

    /// <summary>Espina de pez (diagrama de Ishikawa): causas a ambos lados de una espina horizontal.</summary>
    Fishbone = 5,

    /// <summary>Burbujas o radial: los hijos en círculos concéntricos alrededor del padre.</summary>
    Radial = 6,
}

/// <summary>
/// Disposición del mapa: el algoritmo que se aplica a todo el mapa y la separación entre nodos.
/// </summary>
/// <remarks>
/// Con una disposición automática (todas menos <see cref="LayoutKind.Free"/>), la aplicación recoloca
/// los nodos tras cada cambio. Una rama puede tener su propia disposición
/// (<see cref="Node.BranchLayout"/>).
/// </remarks>
public sealed record LayoutSettings
{
    /// <summary>Separación horizontal predeterminada.</summary>
    public const double DefaultHorizontalSpacing = 50;

    /// <summary>Separación vertical predeterminada.</summary>
    public const double DefaultVerticalSpacing = 25;

    /// <summary>Separación máxima admitida en cualquiera de los dos ejes.</summary>
    public const double MaxSpacing = 500;

    /// <summary>Disposición de todo el mapa. Por defecto, libre.</summary>
    public LayoutKind Kind { get; init; } = LayoutKind.Free;

    /// <summary>Separación horizontal mínima entre dos nodos, en unidades lógicas.</summary>
    public double HorizontalSpacing { get; init; } = DefaultHorizontalSpacing;

    /// <summary>Separación vertical mínima entre dos nodos, en unidades lógicas.</summary>
    public double VerticalSpacing { get; init; } = DefaultVerticalSpacing;

    /// <summary>Indica si la disposición del mapa es automática (no libre).</summary>
    public bool IsAutomatic => Kind != LayoutKind.Free;

    /// <summary>
    /// Devuelve una copia con valores válidos: las separaciones entre 0 y <see cref="MaxSpacing"/> (las
    /// que no son un número pasan a la predeterminada) y una disposición conocida (si no, libre).
    /// </summary>
    public LayoutSettings Normalized() => new()
    {
        Kind = Enum.IsDefined(Kind) ? Kind : LayoutKind.Free,
        HorizontalSpacing = Clamp(HorizontalSpacing, DefaultHorizontalSpacing),
        VerticalSpacing = Clamp(VerticalSpacing, DefaultVerticalSpacing),
    };

    private static double Clamp(double value, double fallback) =>
        double.IsNaN(value) ? fallback : Math.Clamp(value, 0, MaxSpacing);
}
