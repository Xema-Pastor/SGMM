namespace SGMM.Core.Model;

/// <summary>
/// Clase de nodo. Determina cómo se edita y se presenta su contenido.
/// </summary>
public enum NodeKind
{
    /// <summary>Nodo con forma, borde y relleno según su estilo.</summary>
    Standard = 0,

    /// <summary>Nodo de solo texto, sin contorno.</summary>
    PlainText = 1,
}
