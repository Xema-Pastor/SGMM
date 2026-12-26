using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.Persistence.Xml;

/// <summary>Nombres XML y conversión de valores entre el modelo y el texto del archivo.</summary>
internal static class XmlValues
{
    public static readonly XNamespace Ns = TmmFormat.XmlNamespace;

    public static readonly EnumMap<NodeKind> NodeKinds = new(
        (NodeKind.Standard, "standard"),
        (NodeKind.PlainText, "plainText"));

    public static readonly EnumMap<IconPlacement> IconPlacements = new(
        (IconPlacement.Left, "left"),
        (IconPlacement.Right, "right"),
        (IconPlacement.Top, "top"),
        (IconPlacement.Bottom, "bottom"));

    public static readonly EnumMap<LayoutKind> LayoutKinds = new(
        (LayoutKind.Free, "free"),
        (LayoutKind.MindMap, "mindMap"),
        (LayoutKind.VerticalTree, "verticalTree"),
        (LayoutKind.HorizontalTree, "horizontalTree"),
        (LayoutKind.OrgChart, "orgChart"),
        (LayoutKind.Fishbone, "fishbone"),
        (LayoutKind.Radial, "radial"));

    public static readonly EnumMap<FillStyle> FillStyles = new(
        (FillStyle.Solid, "solid"),
        (FillStyle.VerticalGradient, "verticalGradient"),
        (FillStyle.HorizontalGradient, "horizontalGradient"));

    public static readonly EnumMap<TextAlign> TextAligns = new(
        (TextAlign.Left, "left"),
        (TextAlign.Center, "center"),
        (TextAlign.Right, "right"));

    public static readonly EnumMap<LineStyle> LineStyles = new(
        (LineStyle.Solid, "solid"),
        (LineStyle.Dashed, "dashed"),
        (LineStyle.Dotted, "dotted"));

    public static readonly EnumMap<ConnectorRouting> Routings = new(
        (ConnectorRouting.Straight, "straight"),
        (ConnectorRouting.Curved, "curved"),
        (ConnectorRouting.Orthogonal, "orthogonal"),
        (ConnectorRouting.OrgChart, "orgChart"));

    public static readonly EnumMap<LineCap> LineCaps = new(
        (LineCap.None, "none"),
        (LineCap.OpenArrow, "openArrow"),
        (LineCap.ClosedArrow, "closedArrow"),
        (LineCap.Circle, "circle"),
        (LineCap.Diamond, "diamond"),
        (LineCap.Square, "square"));

    public static readonly EnumMap<MenuTheme> MenuThemes = new(
        (MenuTheme.System, "system"),
        (MenuTheme.Light, "light"),
        (MenuTheme.Dark, "dark"));

    public static readonly EnumMap<LinkKind> LinkKinds = new(
        (LinkKind.Url, "url"),
        (LinkKind.File, "file"),
        (LinkKind.Node, "node"),
        (LinkKind.Map, "map"));

    /// <summary>
    /// Antepone «de» a una descripción para los avisos, con la contracción del español:
    /// «el nodo X» → «del nodo X»; «la rama…» → «de la rama…».
    /// </summary>
    public static string De(string where) =>
        where.StartsWith("el ", StringComparison.Ordinal) ? string.Concat("del ", where.AsSpan(3)) : "de " + where;

    /// <summary>Nombre cualificado con el espacio de nombres del formato.</summary>
    public static XName N(string localName) => Ns + localName;

    public static string Format(double value) => XmlConvert.ToString(value);

    public static string Format(bool value) => value ? "true" : "false";

    public static string Format(Guid value) => value.ToString("D", CultureInfo.InvariantCulture);

    public static string Format(DateTimeOffset value) => XmlConvert.ToString(value);

    public static string Format(ColorRgba value) => value.ToHex();

    public static bool TryParseDouble(string text, out double value)
    {
        try
        {
            value = XmlConvert.ToDouble(text);
            return true;
        }
        catch (Exception e) when (e is FormatException or OverflowException)
        {
            value = 0;
            return false;
        }
    }

    public static bool TryParseBool(string text, out bool value)
    {
        try
        {
            value = XmlConvert.ToBoolean(text);
            return true;
        }
        catch (FormatException)
        {
            value = false;
            return false;
        }
    }

    public static bool TryParseDateTime(string text, out DateTimeOffset value)
    {
        try
        {
            value = XmlConvert.ToDateTimeOffset(text);
            return true;
        }
        catch (FormatException)
        {
            value = default;
            return false;
        }
    }

    /// <summary>Interpreta <c>#RRGGBBAA</c> o <c>#RRGGBB</c> (opaco), en mayúsculas o minúsculas.</summary>
    public static bool TryParseColor(string text, out ColorRgba value)
    {
        value = default;
        if (text.Length is not (7 or 9) || text[0] != '#'
            || !uint.TryParse(text.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var n))
        {
            return false;
        }

        value = text.Length == 9
            ? new ColorRgba((byte)(n >> 24), (byte)(n >> 16), (byte)(n >> 8), (byte)n)
            : new ColorRgba((byte)(n >> 16), (byte)(n >> 8), (byte)n);
        return true;
    }

    /// <summary>
    /// Quita los caracteres que XML 1.0 no admite (controles distintos de tabulador y saltos de línea,
    /// y suplentes sueltos). Sin ello, un texto pegado con caracteres de control impediría guardar.
    /// </summary>
    public static string Clean(string text)
    {
        if (IsClean(text))
        {
            return text;
        }

        var sb = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (XmlConvert.IsXmlChar(c))
            {
                sb.Append(c);
            }
            else if (i + 1 < text.Length && XmlConvert.IsXmlSurrogatePair(text[i + 1], c))
            {
                sb.Append(c).Append(text[i + 1]);
                i++;
            }
        }

        return sb.ToString();
    }

    private static bool IsClean(string text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (XmlConvert.IsXmlChar(c))
            {
                continue;
            }

            if (i + 1 < text.Length && XmlConvert.IsXmlSurrogatePair(text[i + 1], c))
            {
                i++;
                continue;
            }

            return false;
        }

        return true;
    }
}

/// <summary>Correspondencia fija entre los valores de una enumeración y su nombre en el archivo.</summary>
/// <remarks>Los nombres no dependen de <c>Enum.ToString</c>: renombrar un valor en C# no cambia el formato.</remarks>
internal sealed class EnumMap<T>
    where T : struct, Enum
{
    private readonly Dictionary<T, string> _toXml = [];
    private readonly Dictionary<string, T> _fromXml = new(StringComparer.Ordinal);

    public EnumMap(params (T Value, string Name)[] pairs)
    {
        foreach (var (value, name) in pairs)
        {
            _toXml.Add(value, name);
            _fromXml.Add(name, value);
        }
    }

    public IReadOnlyCollection<string> Names => _fromXml.Keys;

    public string ToXml(T value) =>
        _toXml.TryGetValue(value, out var name)
            ? name
            : throw new ArgumentOutOfRangeException(nameof(value), value, $"El valor no tiene nombre en el formato .tmm ({typeof(T).Name}).");

    public bool TryParse(string text, out T value) => _fromXml.TryGetValue(text, out value);
}
