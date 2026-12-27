using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace SGMM.App.Export;

/// <summary>
/// Piezas comunes para traducir un <see cref="Drawing"/> de WPF a otros formatos vectoriales (SVG y
/// PDF): geometrías con su transformación ya aplicada y texto de los <see cref="GlyphRun"/>.
/// </summary>
internal static class DrawingParts
{
    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");

    /// <summary>
    /// La geometría como trazado, con su transformación aplicada a los puntos (el grosor del lápiz no
    /// cambia, como en WPF) y la misma regla de relleno.
    /// </summary>
    /// <param name="geometry">Geometría.</param>
    public static PathGeometry ToPath(Geometry geometry)
    {
        ArgumentNullException.ThrowIfNull(geometry);
        var path = new PathGeometry();
        path.AddGeometry(geometry);
        path.FillRule = geometry switch
        {
            PathGeometry p => p.FillRule,
            StreamGeometry s => s.FillRule,
            GeometryGroup g => g.FillRule,
            _ => FillRule.Nonzero,
        };
        return path;
    }

    /// <summary>Indica si una transformación no cambia nada.</summary>
    /// <param name="transform">Transformación; <see langword="null"/> equivale a ninguna.</param>
    public static bool IsIdentity(Transform? transform) => transform is null || transform.Value.IsIdentity;

    /// <summary>Color de un pincel sólido con la opacidad del pincel aplicada; para los degradados, el color medio.</summary>
    /// <param name="brush">Pincel.</param>
    /// <returns>El color; <see langword="null"/> si el pincel no pinta nada.</returns>
    public static Color? FlatColor(Brush? brush)
    {
        Color? color = brush switch
        {
            SolidColorBrush solid => solid.Color,
            GradientBrush { GradientStops.Count: > 0 } gradient => Middle(gradient.GradientStops),
            _ => null,
        };
        if (color is not { } c || brush is null)
        {
            return null;
        }

        var alpha = (byte)Math.Round(c.A * Math.Clamp(brush.Opacity, 0, 1));
        return alpha == 0 ? null : Color.FromArgb(alpha, c.R, c.G, c.B);
    }

    /// <summary>Texto de un <see cref="GlyphRun"/> con la posición de cada carácter.</summary>
    /// <param name="run">Grupo de glifos.</param>
    public static GlyphText TextOf(GlyphRun run)
    {
        ArgumentNullException.ThrowIfNull(run);
        var characters = run.Characters ?? [];
        var origin = run.BaselineOrigin;
        var advances = run.AdvanceWidths ?? [];
        var glyphX = new double[advances.Count + 1];
        for (var i = 0; i < advances.Count; i++)
        {
            glyphX[i + 1] = glyphX[i] + advances[i];
        }

        var text = new System.Text.StringBuilder(characters.Count);
        var positions = new List<double>(characters.Count);
        var simple = run.BidiLevel % 2 == 0;
        for (var i = 0; i < characters.Count; i++)
        {
            var ch = characters[i];
            if (char.IsSurrogate(ch))
            {
                simple = false;
            }

            if (char.IsControl(ch))
            {
                continue;
            }

            var glyph = run.ClusterMap is { Count: > 0 } map && i < map.Count ? map[i] : i;
            text.Append(ch);
            positions.Add(origin.X + glyphX[Math.Clamp(glyph, 0, glyphX.Length - 1)]);
        }

        var typeface = run.GlyphTypeface;
        var simulations = typeface.StyleSimulations;
        var family = typeface.FamilyNames.TryGetValue(English, out var name) ? name : typeface.FamilyNames.Values.FirstOrDefault() ?? "Segoe UI";
        var weight = simulations.HasFlag(StyleSimulations.BoldSimulation) ? FontWeights.Bold : typeface.Weight;
        var italic = simulations.HasFlag(StyleSimulations.ItalicSimulation) || typeface.Style != FontStyles.Normal;
        return new GlyphText(text.ToString(), positions, origin.Y, run.FontRenderingEmSize, family, weight, italic, simple);
    }

    private static Color Middle(GradientStopCollection stops)
    {
        var first = stops.OrderBy(s => s.Offset).First().Color;
        var last = stops.OrderBy(s => s.Offset).Last().Color;
        return Color.FromArgb((byte)((first.A + last.A) / 2), (byte)((first.R + last.R) / 2), (byte)((first.G + last.G) / 2), (byte)((first.B + last.B) / 2));
    }
}

/// <summary>Texto de un grupo de glifos.</summary>
/// <param name="Text">Caracteres (sin los de control).</param>
/// <param name="X">Posición horizontal de cada carácter de <paramref name="Text"/>.</param>
/// <param name="BaselineY">Altura de la línea base.</param>
/// <param name="EmSize">Tamaño de letra, en unidades del dibujo.</param>
/// <param name="Family">Familia de la fuente.</param>
/// <param name="Weight">Grosor.</param>
/// <param name="IsItalic">Si es cursiva.</param>
/// <param name="IsSimple">
/// Si cada carácter tiene su propia posición (texto de izquierda a derecha, sin pares sustitutos); si
/// no, solo vale la del primero.
/// </param>
internal sealed record GlyphText(string Text, IReadOnlyList<double> X, double BaselineY, double EmSize, string Family, FontWeight Weight, bool IsItalic, bool IsSimple)
{
    /// <summary>
    /// Trozos separados por espacios, cada uno con la posición de su primer carácter: así cada palabra
    /// queda donde la puso WPF aunque el otro formato mida el texto de otra manera.
    /// </summary>
    public IEnumerable<(string Text, double X)> Words()
    {
        if (Text.Length == 0)
        {
            yield break;
        }

        if (!IsSimple)
        {
            yield return (Text, X[0]);
            yield break;
        }

        var start = -1;
        for (var i = 0; i <= Text.Length; i++)
        {
            var isSpace = i == Text.Length || char.IsWhiteSpace(Text[i]);
            if (!isSpace && start < 0)
            {
                start = i;
            }
            else if (isSpace && start >= 0)
            {
                yield return (Text[start..i], X[start]);
                start = -1;
            }
        }
    }
}
