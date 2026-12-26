#:property PublishAot=false

// Genera src/SGMM.App/Icons/Tabler/tabler-subset.json (los iconos de Tabler que se incluyen en SGMM)
// y copia la licencia de Tabler Icons junto a él. Uso, desde la raíz del repositorio:
//
//     dotnet run tools/tabler/GenerarSubconjunto.cs [carpeta con icons.json, tabler-nodes-outline.json y LICENSE]
//
// Sin carpeta, descarga los tres archivos de la versión fijada desde la CDN jsDelivr. En los dos casos
// comprueba su SHA-256 antes de usarlos. Véase tools/tabler/README.md.

using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

const string Version = "3.62.0";
const string BaseUrl = $"https://cdn.jsdelivr.net/npm/@tabler/icons@{Version}/";

// Huellas de los archivos de la versión fijada. Son las mismas que comprueba la aplicación al descargar.
var expectedHashes = new Dictionary<string, string>
{
    ["icons.json"] = "043C5F6196BE99171A913CB5FD77C09DAFC2AF638CBA5E313A6B2FF2BE1F34AB",
    ["tabler-nodes-outline.json"] = "E4265BF298DCE3FDAB96D3473021CE648E062E9873D2052F659A617520F0027B",
    ["LICENSE"] = "B740A1D46122672DA62833E97F7E7C8A13FA85CBC7445B584B297CC00DDE93DB",
};

var root = Directory.GetCurrentDirectory();
var listPath = Path.Combine(root, "tools", "tabler", "subconjunto.txt");
var outputFolder = Path.Combine(root, "src", "SGMM.App", "Icons", "Tabler");
if (!File.Exists(listPath) || !Directory.Exists(outputFolder))
{
    Console.Error.WriteLine("Ejecute el script desde la raíz del repositorio.");
    return 1;
}

var files = new Dictionary<string, byte[]>();
using (var http = new HttpClient())
{
    foreach (var name in expectedHashes.Keys)
    {
        var content = args.Length > 0
            ? await File.ReadAllBytesAsync(Path.Combine(args[0], name))
            : await http.GetByteArrayAsync(BaseUrl + name);
        var hash = Convert.ToHexString(SHA256.HashData(content));
        if (hash != expectedHashes[name])
        {
            Console.Error.WriteLine($"{name}: la huella SHA-256 no coincide con la de la versión {Version} ({hash}).");
            return 1;
        }

        files[name] = content;
    }
}

using var metadata = JsonDocument.Parse(files["icons.json"]);
using var nodes = JsonDocument.Parse(files["tabler-nodes-outline.json"]);

var lines = File.ReadAllLines(listPath, Encoding.UTF8)
    .Select(l => l.Trim())
    .Where(l => l.Length > 0 && !l.StartsWith('#'))
    .ToList();

var json = new StringBuilder();
json.Append("{\n");
json.Append($"  \"library\": \"tabler\",\n  \"version\": \"{Version}\",\n  \"license\": \"MIT\",\n  \"icons\": [\n");
var options = new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
var seen = new HashSet<string>(StringComparer.Ordinal);
for (var i = 0; i < lines.Count; i++)
{
    var parts = lines[i].Split('|', 2);
    var name = parts[0].Trim();
    var spanish = parts.Length > 1
        ? parts[1].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
        : [];
    if (!metadata.RootElement.TryGetProperty(name, out var info) || !nodes.RootElement.TryGetProperty(name, out var shapes))
    {
        Console.Error.WriteLine($"El icono «{name}» no existe en Tabler Icons {Version}.");
        return 1;
    }

    if (!seen.Add(name))
    {
        Console.Error.WriteLine($"El icono «{name}» está repetido en la lista.");
        return 1;
    }

    if (info.TryGetProperty("category", out var brand) && brand.GetString() == "Brand")
    {
        // Logotipos de marcas comerciales: no se incluyen en la aplicación.
        Console.Error.WriteLine($"El icono «{name}» es de la categoría Brand (marcas comerciales) y no se incluye.");
        return 1;
    }

    var paths = new List<Dictionary<string, object>>();
    foreach (var shape in shapes.EnumerateArray())
    {
        var element = shape[0].GetString();
        var attributes = shape[1];
        if (element != "path" || !attributes.TryGetProperty("d", out var d))
        {
            Console.Error.WriteLine($"El icono «{name}» tiene un elemento <{element}> que no es un trazado.");
            return 1;
        }

        var path = new Dictionary<string, object> { ["d"] = d.GetString()! };
        if (attributes.TryGetProperty("fill", out var fill) && fill.GetString() == "currentColor")
        {
            path["fill"] = true;
        }

        if (attributes.TryGetProperty("stroke", out var stroke) && stroke.GetString() == "none")
        {
            path["stroke"] = false;
        }

        paths.Add(path);
    }

    var icon = new Dictionary<string, object>
    {
        ["name"] = name,
        ["category"] = info.GetProperty("category").GetString() ?? string.Empty,
        ["tags"] = info.GetProperty("tags").EnumerateArray().Select(t => t.ToString()).ToArray(),
        ["es"] = spanish,
        ["paths"] = paths,
    };
    json.Append("    ").Append(JsonSerializer.Serialize(icon, options)).Append(i < lines.Count - 1 ? ",\n" : "\n");
}

json.Append("  ]\n}\n");
var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
await File.WriteAllTextAsync(Path.Combine(outputFolder, "tabler-subset.json"), json.ToString(), utf8);
await File.WriteAllBytesAsync(Path.Combine(outputFolder, "LICENSE"), files["LICENSE"]);
Console.WriteLine($"Generados {lines.Count} iconos de Tabler Icons {Version} en {outputFolder}.");
return 0;
