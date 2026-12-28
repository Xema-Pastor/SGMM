using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using SGMM.Core.Styles;

namespace SGMM.App.Shapes;

/// <summary>Error que impide leer una biblioteca de formas entera.</summary>
public sealed class ShapeLibraryException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>
/// Biblioteca de formas leída de un archivo <c>.sgmmshapes</c>: un JSON con formas definidas por datos
/// (<see cref="PathShape"/>), que se añaden al registro con <see cref="ShapeRegistry.RegisterLibrary"/>.
/// </summary>
/// <remarks>
/// <para>Formato (versión 1):</para>
/// <code>
/// {
///   "format": "sgmm.shapes",
///   "version": 1,
///   "name": "Diagrama de flujo",
///   "shapes": [
///     { "id": "flujo.decision", "name": "Decisión",
///       "outline": "M 0.5,0 L 1,0.5 L 0.5,1 L 0,0.5 Z",
///       "content": [0.1875, 0.3125, 0.8125, 0.6875] }
///   ]
/// }
/// </code>
/// <para>
/// <c>outline</c> es el contorno en la sintaxis de trazados de WPF y SVG, dentro del cuadrado unidad
/// (de 0,0 a 1,1), que se estira hasta el tamaño del nodo. <c>content</c> es la zona del cuadrado donde va
/// el texto: izquierda, arriba, derecha y abajo. Es solo un archivo de datos, sin código.
/// </para>
/// <para>
/// La lectura es tolerante con cada forma: la que no es válida se omite con un aviso. La biblioteca entera
/// solo se rechaza si el archivo no es JSON, no es de este formato o es de una versión posterior.
/// </para>
/// </remarks>
public sealed class ShapeLibrary
{
    /// <summary>Extensión de los archivos de biblioteca de formas.</summary>
    public const string FileExtension = ".sgmmshapes";

    /// <summary>Valor de <c>format</c> en el archivo.</summary>
    public const string FormatName = "sgmm.shapes";

    /// <summary>Versión del formato que se escribe y se lee.</summary>
    public const int CurrentVersion = 1;

    /// <summary>Tamaño máximo del archivo, en bytes.</summary>
    public const int MaxFileBytes = 1024 * 1024;

    /// <summary>Número máximo de formas de una biblioteca.</summary>
    public const int MaxShapes = 200;

    /// <summary>Longitud máxima del contorno de una forma, en caracteres.</summary>
    public const int MaxOutlineLength = 8000;

    /// <summary>Lado mínimo de la zona del contenido, en fracción del cuadrado unidad.</summary>
    public const double MinContentSide = 0.1;

    private const double Tolerance = 1e-6;

    private ShapeLibrary(string name, IReadOnlyList<IShapeRenderer> shapes, IReadOnlyList<string> warnings)
    {
        Name = name;
        Shapes = shapes;
        Warnings = warnings;
    }

    /// <summary>Nombre de la biblioteca.</summary>
    public string Name { get; }

    /// <summary>Formas válidas, en el orden del archivo.</summary>
    public IReadOnlyList<IShapeRenderer> Shapes { get; }

    /// <summary>Formas omitidas y por qué.</summary>
    public IReadOnlyList<string> Warnings { get; }

    /// <summary>Lee una biblioteca.</summary>
    /// <param name="stream">Contenido del archivo; queda abierto.</param>
    /// <param name="sourceName">Nombre del archivo, para los mensajes y como nombre si el archivo no indica otro.</param>
    /// <exception cref="ShapeLibraryException">Si no se puede leer.</exception>
    public static ShapeLibrary Load(Stream stream, string sourceName)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(sourceName);
        var bytes = ReadLimited(stream, sourceName);
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(bytes, new JsonDocumentOptions { MaxDepth = 16, CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        }
        catch (JsonException e)
        {
            throw new ShapeLibraryException($"«{sourceName}» no es una biblioteca de formas: no es un JSON válido ({e.Message}).", e);
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object || String(root, "format") != FormatName)
            {
                throw new ShapeLibraryException($"«{sourceName}» no es una biblioteca de formas de SGMM.");
            }

            if (!root.TryGetProperty("version", out var versionElement) || !versionElement.TryGetInt32(out var version) || version < 1)
            {
                throw new ShapeLibraryException($"La biblioteca de formas «{sourceName}» no indica una versión válida.");
            }

            if (version > CurrentVersion)
            {
                throw new ShapeLibraryException($"La biblioteca de formas «{sourceName}» es de la versión {version}, posterior a la que admite SGMM ({CurrentVersion}).");
            }

            var name = String(root, "name") is { Length: > 0 } n ? n.Trim() : sourceName;
            var shapes = new List<IShapeRenderer>();
            var warnings = new List<string>();
            if (root.TryGetProperty("shapes", out var list) && list.ValueKind == JsonValueKind.Array)
            {
                var ids = new HashSet<string>(StringComparer.Ordinal);
                var index = 0;
                foreach (var item in list.EnumerateArray())
                {
                    index++;
                    if (shapes.Count == MaxShapes)
                    {
                        warnings.Add($"La biblioteca tiene más de {MaxShapes} formas; se omiten las demás.");
                        break;
                    }

                    var shape = ReadShape(item, index, warnings);
                    if (shape is null)
                    {
                        continue;
                    }

                    if (!ids.Add(shape.Id))
                    {
                        warnings.Add($"Se omite la forma {index}: el identificador «{shape.Id}» está repetido.");
                        continue;
                    }

                    shapes.Add(shape);
                }
            }
            else
            {
                warnings.Add("La biblioteca no tiene la lista de formas («shapes»).");
            }

            return new ShapeLibrary(name, shapes, warnings);
        }
    }

    /// <summary>Lee una biblioteca de un archivo.</summary>
    /// <param name="path">Ruta del archivo.</param>
    /// <exception cref="ShapeLibraryException">Si no se puede abrir o leer.</exception>
    public static ShapeLibrary LoadFile(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        try
        {
            using var stream = File.OpenRead(path);
            return Load(stream, Path.GetFileName(path));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new ShapeLibraryException($"No se puede abrir la biblioteca de formas «{Path.GetFileName(path)}»: {e.Message}", e);
        }
    }

    private static byte[] ReadLimited(Stream stream, string sourceName)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = stream.Read(chunk, 0, chunk.Length)) > 0)
        {
            if (buffer.Length + read > MaxFileBytes)
            {
                throw new ShapeLibraryException($"La biblioteca de formas «{sourceName}» ocupa más de {MaxFileBytes / 1024} KB.");
            }

            buffer.Write(chunk, 0, read);
        }

        return buffer.ToArray();
    }

    private static PathShape? ReadShape(JsonElement item, int index, List<string> warnings)
    {
        if (item.ValueKind != JsonValueKind.Object)
        {
            warnings.Add($"Se omite la forma {index}: no es un objeto.");
            return null;
        }

        var id = String(item, "id");
        if (!ShapeIds.IsValid(id))
        {
            warnings.Add($"Se omite la forma {index}: el identificador «{id}» no es válido (letras ASCII, cifras, punto, guion y guion bajo; hasta {ShapeIds.MaxLength}).");
            return null;
        }

        var name = String(item, "name") is { Length: > 0 } n ? n.Trim() : id!;
        var outlineText = String(item, "outline");
        if (string.IsNullOrWhiteSpace(outlineText) || outlineText.Length > MaxOutlineLength)
        {
            warnings.Add($"Se omite la forma «{id}»: falta el contorno o es demasiado largo.");
            return null;
        }

        Geometry outline;
        try
        {
            outline = Geometry.Parse(outlineText);
        }
        catch (Exception e) when (e is FormatException or InvalidOperationException or ArgumentException)
        {
            warnings.Add($"Se omite la forma «{id}»: el contorno no es un trazado válido ({e.Message}).");
            return null;
        }

        var outlineBounds = outline.Bounds;
        if (outlineBounds.IsEmpty || outlineBounds.Width <= 0 || outlineBounds.Height <= 0
            || outlineBounds.Left < -Tolerance || outlineBounds.Top < -Tolerance
            || outlineBounds.Right > 1 + Tolerance || outlineBounds.Bottom > 1 + Tolerance)
        {
            warnings.Add($"Se omite la forma «{id}»: el contorno debe estar dentro del cuadrado de 0,0 a 1,1 y tener superficie.");
            return null;
        }

        if (ReadContent(item) is not Rect content)
        {
            warnings.Add(string.Create(
                CultureInfo.CurrentCulture,
                $"Se omite la forma «{id}»: la zona del contenido debe ser [izquierda, arriba, derecha, abajo] dentro del cuadrado unidad, con lados de {MinContentSide} como mínimo."));
            return null;
        }

        outline.Freeze();
        return new PathShape(id!, name, outline, content);
    }

    /// <summary>Zona del contenido; si falta, todo el cuadrado.</summary>
    private static Rect? ReadContent(JsonElement item)
    {
        if (!item.TryGetProperty("content", out var content))
        {
            return new Rect(0, 0, 1, 1);
        }

        if (content.ValueKind != JsonValueKind.Array || content.GetArrayLength() != 4)
        {
            return null;
        }

        var values = new double[4];
        var i = 0;
        foreach (var value in content.EnumerateArray())
        {
            if (value.ValueKind != JsonValueKind.Number || !value.TryGetDouble(out values[i]) || !double.IsFinite(values[i]))
            {
                return null;
            }

            i++;
        }

        var (left, top, right, bottom) = (values[0], values[1], values[2], values[3]);
        return left >= 0 && top >= 0 && right <= 1 && bottom <= 1
            && right - left >= MinContentSide && bottom - top >= MinContentSide
            ? new Rect(left, top, right - left, bottom - top)
            : null;
    }

    private static string? String(JsonElement e, string property) =>
        e.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
