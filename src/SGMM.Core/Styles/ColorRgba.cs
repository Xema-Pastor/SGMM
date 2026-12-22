using System.Globalization;

namespace SGMM.Core.Styles;

/// <summary>
/// Color RGBA de 8 bits por canal. Independiente de WPF.
/// </summary>
/// <param name="R">Rojo.</param>
/// <param name="G">Verde.</param>
/// <param name="B">Azul.</param>
/// <param name="A">Opacidad (255 = opaco).</param>
public readonly record struct ColorRgba(byte R, byte G, byte B, byte A = 255)
{
    /// <summary>Negro opaco.</summary>
    public static ColorRgba Black => new(0, 0, 0);

    /// <summary>Blanco opaco.</summary>
    public static ColorRgba White => new(255, 255, 255);

    /// <summary>Totalmente transparente.</summary>
    public static ColorRgba Transparent => new(0, 0, 0, 0);

    /// <summary>Representación hexadecimal <c>#RRGGBBAA</c>.</summary>
    public string ToHex() => string.Create(CultureInfo.InvariantCulture, $"#{R:X2}{G:X2}{B:X2}{A:X2}");
}
