namespace SGMM.Core.Model;

/// <summary>
/// Metadatos de un mapa.
/// </summary>
/// <param name="Author">Autor.</param>
/// <param name="CreatedAt">Fecha de creación.</param>
/// <param name="ModifiedAt">Fecha de la última modificación.</param>
public sealed record MapMetadata(string Author, DateTimeOffset CreatedAt, DateTimeOffset ModifiedAt);
