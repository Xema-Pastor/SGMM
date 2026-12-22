using SGMM.Core.Geometry;

namespace SGMM.Core.Model;

/// <summary>
/// Referencia a un icono de una biblioteca de iconos.
/// </summary>
/// <param name="LibraryId">Identificador de la biblioteca de iconos.</param>
/// <param name="IconId">Identificador del icono dentro de la biblioteca.</param>
public sealed record IconRef(string LibraryId, string IconId);

/// <summary>
/// Referencia a una imagen. El contenido binario lo gestiona Persistence
/// (por ejemplo, dentro del paquete del mapa); el modelo solo guarda su identificador.
/// </summary>
/// <param name="AssetId">Identificador del recurso de imagen.</param>
/// <param name="DisplaySize">Tamaño de presentación; <see langword="null"/> para usar el tamaño natural.</param>
public sealed record ImageRef(string AssetId, Size2D? DisplaySize = null);
