namespace SGMM.App.Icons;

/// <summary>
/// Biblioteca de iconos. Para añadir otra biblioteca (por ejemplo, una corporativa) basta con implementar
/// esta interfaz y registrarla en el <see cref="IconCatalog"/>: el modelo guarda los iconos por su clave
/// <c>biblioteca:nombre</c>, así que ni Core ni el formato de archivo cambian.
/// </summary>
public interface IIconProvider
{
    /// <summary>
    /// Identificador de la biblioteca: la parte de la clave del icono anterior a <c>:</c>. No debe cambiar,
    /// porque se guarda en los mapas.
    /// </summary>
    string Id { get; }

    /// <summary>Nombre que se muestra al usuario.</summary>
    string DisplayName { get; }

    /// <summary>Iconos disponibles ahora, en el orden en que se muestran.</summary>
    IReadOnlyList<IconDefinition> Icons { get; }

    /// <summary>Busca un icono por su nombre en la biblioteca.</summary>
    /// <param name="name">Nombre (la parte de la clave posterior a <c>:</c>).</param>
    /// <returns>El icono, o <see langword="null"/> si la biblioteca no lo tiene.</returns>
    IconDefinition? Find(string name);

    /// <summary>Se lanza cuando cambian los iconos disponibles (por ejemplo, al descargar más).</summary>
    event EventHandler? IconsChanged;
}
