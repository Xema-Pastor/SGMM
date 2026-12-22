namespace SGMM.Core.Model;

/// <summary>
/// Clase de nodo. Determina cómo se edita y se presenta su contenido.
/// </summary>
/// <remarks>
/// Punto de extensión: las futuras formas de biblioteca y las instancias de plantilla
/// pueden añadir valores nuevos. Los lectores de archivos deben tolerar valores desconocidos
/// (véase el ADR 0002).
/// </remarks>
public enum NodeKind
{
    /// <summary>Nodo con forma, borde y relleno según su tipo visual.</summary>
    Standard = 0,

    /// <summary>Nodo de solo texto, sin contorno.</summary>
    PlainText = 1,
}
