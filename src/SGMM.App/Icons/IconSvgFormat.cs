using System.Globalization;
using System.IO;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using SGMM.Core.Model;

namespace SGMM.App.Icons;

/// <summary>
/// Copia de los iconos usados dentro del <c>.tmm</c>, en <c>assets/icons/&lt;biblioteca&gt;/&lt;nombre&gt;.svg</c>:
/// así el mapa se ve igual en un equipo que no tenga descargada la biblioteca completa.
/// </summary>
/// <remarks>
/// Los SVG siguen el estilo de Tabler: caja de 24 × 24, trazo de 2 con puntas y uniones redondeadas y
/// color <c>currentColor</c>. Al leerlos solo se aceptan elementos <c>path</c>.
/// </remarks>
public static class IconSvgFormat
{
    /// <summary>Prefijo de la carpeta de los iconos dentro de <c>assets/</c>.</summary>
    public const string AssetFolder = "icons/";

    private static readonly XNamespace SvgNs = "http://www.w3.org/2000/svg";

    /// <summary>Nombre del recurso de un icono (relativo a <c>assets/</c>), o <see langword="null"/> si la clave no es válida.</summary>
    /// <param name="key">Clave del icono (<c>biblioteca:nombre</c>).</param>
    public static string? AssetName(string key)
    {
        var reference = new IconRef(key);
        return IsSafe(reference.Library) && IsSafe(reference.Name) ? $"{AssetFolder}{reference.Library}/{reference.Name}.svg" : null;
    }

    /// <summary>Clave del icono guardado en un recurso, o <see langword="null"/> si el nombre no es de un icono.</summary>
    /// <param name="assetName">Nombre del recurso (relativo a <c>assets/</c>).</param>
    public static string? KeyFromAssetName(string assetName)
    {
        ArgumentNullException.ThrowIfNull(assetName);
        if (!assetName.StartsWith(AssetFolder, StringComparison.Ordinal) || !assetName.EndsWith(".svg", StringComparison.Ordinal))
        {
            return null;
        }

        var parts = assetName[AssetFolder.Length..^4].Split('/');
        return parts.Length == 2 && IsSafe(parts[0]) && IsSafe(parts[1]) ? IconRef.MakeKey(parts[0], parts[1]) : null;
    }

    /// <summary>Escribe un icono como SVG.</summary>
    /// <param name="icon">Icono.</param>
    public static byte[] Write(IconDefinition icon)
    {
        ArgumentNullException.ThrowIfNull(icon);
        var size = icon.ViewBoxSize.ToString(CultureInfo.InvariantCulture);
        var svg = new XElement(
            SvgNs + "svg",
            new XAttribute("width", size),
            new XAttribute("height", size),
            new XAttribute("viewBox", $"0 0 {size} {size}"),
            new XAttribute("fill", "none"),
            new XAttribute("stroke", "currentColor"),
            new XAttribute("stroke-width", icon.StrokeWidth.ToString(CultureInfo.InvariantCulture)),
            new XAttribute("stroke-linecap", "round"),
            new XAttribute("stroke-linejoin", "round"),
            new XAttribute("data-category", icon.Category));
        foreach (var shape in icon.Shapes)
        {
            var path = new XElement(SvgNs + "path", new XAttribute("d", shape.PathData));
            if (shape.Filled)
            {
                path.Add(new XAttribute("fill", "currentColor"));
            }

            if (!shape.Stroked)
            {
                path.Add(new XAttribute("stroke", "none"));
            }

            svg.Add(path);
        }

        using var stream = new MemoryStream();
        using (var writer = XmlWriter.Create(stream, new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = true, OmitXmlDeclaration = true }))
        {
            svg.WriteTo(writer);
        }

        return stream.ToArray();
    }

    /// <summary>Lee un icono guardado con <see cref="Write"/>.</summary>
    /// <param name="key">Clave del icono.</param>
    /// <param name="content">Contenido del SVG.</param>
    /// <returns>El icono, o <see langword="null"/> si el contenido no es un icono válido.</returns>
    public static IconDefinition? Read(string key, byte[] content)
    {
        ArgumentNullException.ThrowIfNull(content);
        try
        {
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null };
            using var stream = new MemoryStream(content, writable: false);
            using var reader = XmlReader.Create(stream, settings);
            var root = XDocument.Load(reader).Root;
            if (root is null || root.Name.LocalName != "svg")
            {
                return null;
            }

            var shapes = root.Elements()
                .Where(e => e.Name.LocalName == "path" && !string.IsNullOrWhiteSpace((string?)e.Attribute("d")))
                .Select(e => new IconShape(
                    (string)e.Attribute("d")!,
                    (string?)e.Attribute("fill") is { } fill && fill != "none",
                    (string?)e.Attribute("stroke") != "none"))
                .ToList();
            if (shapes.Count == 0)
            {
                return null;
            }

            var viewBox = Svg.SvgImageReader.ParseNumbers((string?)root.Attribute("viewBox"));
            var strokeWidth = double.TryParse((string?)root.Attribute("stroke-width"), NumberStyles.Float, CultureInfo.InvariantCulture, out var w) && w > 0 && w < 100 ? w : 2;
            var reference = new IconRef(key);
            return new IconDefinition
            {
                Library = reference.Library,
                Name = reference.Name,
                Category = (string?)root.Attribute("data-category") ?? string.Empty,
                Shapes = shapes,
                ViewBoxSize = viewBox.Count == 4 && viewBox[2] > 0 && viewBox[2] < 10_000 ? viewBox[2] : 24,
                StrokeWidth = strokeWidth,
            };
        }
        catch (XmlException)
        {
            return null;
        }
    }

    /// <summary>Solo letras ASCII en minúscula, cifras, guiones, puntos y guiones bajos (sin «..»).</summary>
    private static bool IsSafe(string part) =>
        part.Length is > 0 and <= 100 && !part.Contains("..", StringComparison.Ordinal)
        && part.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.');
}
