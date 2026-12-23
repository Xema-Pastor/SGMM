using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace SGMM.Persistence;

/// <summary>
/// Versión del formato <c>.tmm</c>, con la forma <c>MAYOR.MENOR</c>.
/// </summary>
/// <remarks>
/// Un cambio de versión menor solo añade datos opcionales: una versión de la aplicación puede abrir
/// archivos de una versión menor posterior ignorando lo que no reconoce. Un cambio de versión mayor
/// no es compatible: los archivos antiguos se convierten con un <see cref="IFormatMigrator"/>.
/// </remarks>
/// <param name="Major">Versión mayor.</param>
/// <param name="Minor">Versión menor.</param>
public readonly record struct FormatVersion(int Major, int Minor) : IComparable<FormatVersion>
{
    /// <summary>Interpreta un texto con la forma <c>MAYOR.MENOR</c>.</summary>
    /// <param name="text">Texto que se interpreta.</param>
    /// <param name="version">La versión, si el texto es válido.</param>
    /// <returns><see langword="true"/> si el texto es una versión válida.</returns>
    public static bool TryParse([NotNullWhen(true)] string? text, out FormatVersion version)
    {
        version = default;
        var parts = text?.Split('.');
        if (parts is not { Length: 2 }
            || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var major)
            || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var minor))
        {
            return false;
        }

        version = new FormatVersion(major, minor);
        return true;
    }

    /// <inheritdoc/>
    public int CompareTo(FormatVersion other) =>
        Major != other.Major ? Major.CompareTo(other.Major) : Minor.CompareTo(other.Minor);

    /// <summary>Indica si <paramref name="left"/> es anterior a <paramref name="right"/>.</summary>
    /// <param name="left">Primera versión.</param>
    /// <param name="right">Segunda versión.</param>
    public static bool operator <(FormatVersion left, FormatVersion right) => left.CompareTo(right) < 0;

    /// <summary>Indica si <paramref name="left"/> es posterior a <paramref name="right"/>.</summary>
    /// <param name="left">Primera versión.</param>
    /// <param name="right">Segunda versión.</param>
    public static bool operator >(FormatVersion left, FormatVersion right) => left.CompareTo(right) > 0;

    /// <summary>Indica si <paramref name="left"/> es anterior o igual a <paramref name="right"/>.</summary>
    /// <param name="left">Primera versión.</param>
    /// <param name="right">Segunda versión.</param>
    public static bool operator <=(FormatVersion left, FormatVersion right) => left.CompareTo(right) <= 0;

    /// <summary>Indica si <paramref name="left"/> es posterior o igual a <paramref name="right"/>.</summary>
    /// <param name="left">Primera versión.</param>
    /// <param name="right">Segunda versión.</param>
    public static bool operator >=(FormatVersion left, FormatVersion right) => left.CompareTo(right) >= 0;

    /// <summary>Texto <c>MAYOR.MENOR</c>.</summary>
    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Major}.{Minor}");
}
