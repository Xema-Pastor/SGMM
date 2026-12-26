using System.Xml.Linq;
using SGMM.Core.Styles;
using static SGMM.Persistence.Xml.XmlValues;

namespace SGMM.Persistence.Xml;

/// <summary>
/// Lectura tolerante de una parte XML: cada valor que falta o no se entiende se sustituye por uno
/// razonable y se anota un aviso, en lugar de abortar la lectura.
/// </summary>
/// <param name="part">Nombre de la parte (para los avisos).</param>
/// <param name="warnings">Lista donde se anotan los avisos.</param>
internal sealed class PartReader(string part, ICollection<TmmWarning> warnings)
{
    public string Part => part;

    public void Warn(string message) => warnings.Add(new TmmWarning(part, message));

    /// <summary>Avisa de los atributos y elementos hijos que no se reconocen; se ignoran.</summary>
    public void CheckKnown(XElement element, string where, IReadOnlyCollection<string> attributes, IReadOnlyCollection<string> children)
    {
        foreach (var attribute in element.Attributes())
        {
            if (attribute.IsNamespaceDeclaration || attribute.Name.Namespace == XNamespace.Xml)
            {
                continue;
            }

            if (attribute.Name.Namespace != XNamespace.None || !attributes.Contains(attribute.Name.LocalName))
            {
                Warn($"Se ignora el atributo desconocido «{attribute.Name.LocalName}» {De(where)}.");
            }
        }

        foreach (var child in element.Elements())
        {
            if (child.Name.Namespace != Ns || !children.Contains(child.Name.LocalName))
            {
                Warn($"Se ignora el elemento desconocido <{child.Name.LocalName}> {De(where)}.");
            }
        }
    }

    public static string? Optional(XElement element, string attribute) => (string?)element.Attribute(attribute);

    public string Required(XElement element, string attribute, string where, string fallback)
    {
        if (Optional(element, attribute) is { } value)
        {
            return value;
        }

        Warn($"Falta el atributo «{attribute}» {De(where)}; se usa «{fallback}».");
        return fallback;
    }

    public Guid? Guid(XElement element, string attribute, string where)
    {
        var text = Optional(element, attribute);
        if (text is null)
        {
            Warn($"Falta el atributo «{attribute}» {De(where)}.");
            return null;
        }

        if (System.Guid.TryParseExact(text, "D", out var value))
        {
            return value;
        }

        Warn($"El atributo «{attribute}» {De(where)} no es un identificador válido («{text}»).");
        return null;
    }

    public double Double(XElement element, string attribute, string where, double fallback) =>
        OptionalDouble(element, attribute, where) ?? fallback;

    public double? OptionalDouble(XElement element, string attribute, string where) =>
        Parse<double>(element, attribute, where, (string t, out double v) => TryParseDouble(t, out v));

    public bool Bool(XElement element, string attribute, string where, bool fallback) =>
        OptionalBool(element, attribute, where) ?? fallback;

    public bool? OptionalBool(XElement element, string attribute, string where) =>
        Parse<bool>(element, attribute, where, (string t, out bool v) => TryParseBool(t, out v));

    public ColorRgba Color(XElement element, string attribute, string where, ColorRgba fallback) =>
        OptionalColor(element, attribute, where) ?? fallback;

    public ColorRgba? OptionalColor(XElement element, string attribute, string where) =>
        Parse<ColorRgba>(element, attribute, where, (string t, out ColorRgba v) => TryParseColor(t, out v));

    public T Enum<T>(XElement element, string attribute, EnumMap<T> map, string where, T fallback)
        where T : struct, System.Enum =>
        OptionalEnum(element, attribute, map, where) ?? fallback;

    public T? OptionalEnum<T>(XElement element, string attribute, EnumMap<T> map, string where)
        where T : struct, System.Enum =>
        Parse<T>(element, attribute, where, map.TryParse);

    /// <summary>Identificador de forma (<see cref="ShapeIds.IsValid(string?)"/>); no comprueba que la forma exista.</summary>
    public string Shape(XElement element, string where, string fallback) => OptionalShape(element, where) ?? fallback;

    public string? OptionalShape(XElement element, string where)
    {
        var text = Optional(element, "shape");
        if (text is null || ShapeIds.IsValid(text))
        {
            return text;
        }

        Warn($"Se ignora el valor «{text}» del atributo «shape» {De(where)}: no es válido.");
        return null;
    }

    private delegate bool TryParser<T>(string text, out T value);

    private T? Parse<T>(XElement element, string attribute, string where, TryParser<T> tryParse)
        where T : struct
    {
        var text = Optional(element, attribute);
        if (text is null)
        {
            return null;
        }

        if (tryParse(text, out var value))
        {
            return value;
        }

        Warn($"Se ignora el valor «{text}» del atributo «{attribute}» {De(where)}: no es válido.");
        return null;
    }
}
