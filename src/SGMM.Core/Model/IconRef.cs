namespace SGMM.Core.Model;

/// <summary>
/// Icono que acompaña al texto de un nodo para darle significado (prioridad, estado, aviso…).
/// </summary>
/// <param name="Key">Clave del icono en el catálogo de iconos de la aplicación.</param>
public sealed record IconRef(string Key);
