using System.Globalization;
using System.IO.Compression;
using System.Text;
using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Styles;
using SGMM.Core.Templates;

namespace SGMM.Persistence.Tests;

/// <summary>
/// Mapas de prueba de varios tamaños, construidos solo con la API pública de Core, y utilidades
/// para comparar mapas y manipular paquetes.
/// </summary>
internal static class MapasDePrueba
{
    public static readonly DateTimeOffset Fecha = new(2026, 12, 23, 10, 30, 15, 123, TimeSpan.FromHours(1));

    /// <summary>PNG válido de 1 × 1 píxel.</summary>
    public static readonly byte[] Png1x1 = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGP4z8DwHwAFAAH/iZk9HQAAAABJRU5ErkJggg==");

    private static readonly MapSnapshot Base = MindMap.Create("x", "y").ToSnapshot();

    public static IEnumerable<string> Nombres => ["minimo", "completo", "grande", "profundo"];

    public static MindMap Crear(string nombre) => nombre switch
    {
        "minimo" => Minimo(),
        "completo" => Completo(),
        "grande" => Grande(2_000),
        "profundo" => Profundo(1_000),
        _ => throw new ArgumentOutOfRangeException(nameof(nombre), nombre, null),
    };

    /// <summary>Solo el nodo central.</summary>
    public static MindMap Minimo() => MindMap.Create("Mapa vacío", "Pruebas");

    /// <summary>Usa todas las características del formato, con textos difíciles.</summary>
    public static MindMap Completo()
    {
        var hijo = Nodo("Hijo con\r\nsalto de línea y\ttabulador") with
        {
            Position = new Point2D(-0.0, 1e-300),
            Size = NodeSize.Fixed(new Size2D(120.5, 40)),
            NodeTypeId = "nodo.aviso",
            StyleOverride = new NodeStyleOverride
            {
                Shape = ShapeIds.Ellipse,
                CornerRadius = 2.5,
                Fill = new ColorRgba(1, 2, 3, 4),
                FillStyle = FillStyle.HorizontalGradient,
                FillEnd = new ColorRgba(5, 6, 7, 8),
                BorderStyle = LineStyle.Dashed,
                HasShadow = false,
                IsBold = true,
                FontFamily = "Consolas",
                Padding = 3.25,
                TextAlignment = TextAlign.Left,
                MinWidth = 10,
                MinHeight = 0,
                MaxWidth = 500.5,
            },
            Icon = new IconRef("tabler:alert-triangle") { Color = new ColorRgba(200, 16, 46), Size = 24.5, Placement = IconPlacement.Bottom },
            IsCollapsed = true,
            Notes = "  notas con espacios al principio y al final  ",
        };
        var texto = Nodo("   ") with { Kind = NodeKind.PlainText, NodeTypeId = BuiltInStyleIds.PlainTextNode };
        var especial = Nodo("<etiqueta> & \"comillas\" 'simples' — ñandú 😀 中文") with
        {
            Position = new Point2D(double.MaxValue, double.MinValue),
            StyleOverride = new NodeStyleOverride(),
            Branch = Rama() with
            {
                Label = "rama\ncon salto",
                StyleOverride = new ConnectorStyleOverride { Color = ColorRgba.Transparent, Routing = ConnectorRouting.Orthogonal, StartCap = LineCap.Circle, CornerRadius = 3.5, LabelFontFamily = "Consolas", LabelIsBold = false },
                ControlPoints = [new Point2D(1.5, -2.25), new Point2D(0, 0)],
            },
        };
        var vacio = Nodo(string.Empty) with { Notes = string.Empty };
        var nieto = Nodo("Nieto");
        var padre = Nodo("Padre", nieto, vacio) with { BranchLayout = LayoutKind.Fishbone };
        var hijoDeLibre = Nodo("Hijo de un nodo libre");
        var notaLibre = Nodo("Nota libre") with { Kind = NodeKind.PlainText, NodeTypeId = BuiltInStyleIds.PlainTextNode, Branch = null, Position = new Point2D(-250, 40.5), BranchLayout = LayoutKind.Radial, Children = [hijoDeLibre] };
        var ideaLibre = Nodo("Idea libre") with { NodeTypeId = BuiltInStyleIds.MainNode, Branch = null, Position = new Point2D(600, -120) };
        hijo = hijo with
        {
            Links =
            [
                LinkRef.ToNode(especial.Id, "ir al especial"),
                LinkRef.ToExternal(LinkKind.Url, "https://www.typsa.com/?a=1&b=2"),
                LinkRef.ToExternal(LinkKind.File, @"\\servidor\proyectos\informe final.docx", string.Empty),
                LinkRef.ToExternal(LinkKind.Map, @"..\otros\mapa.tmm"),
            ],
        };

        var snapshot = Base with
        {
            Id = Guid.NewGuid(),
            Title = "Título «completo»\r\ncon dos líneas",
            Metadata = new MapMetadata("Autora \"de\" pruebas", Fecha, Fecha.AddDays(3).AddTicks(7)),
            Layout = new LayoutSettings { Kind = LayoutKind.OrgChart, HorizontalSpacing = 12.25, VerticalSpacing = 0 },
            Settings = new GeneralSettings
            {
                Background = new ColorRgba(250, 250, 240, 255),
                MenuTheme = MenuTheme.Dark,
                SelectionColor = new ColorRgba(0, 128, 255, 200),
                Grid = new GridSettings { IsVisible = true, Spacing = 12.5, Color = new ColorRgba(9, 8, 7, 6), SnapToGrid = true },
            },
            NodeTypes =
            [
                .. Base.NodeTypes,
                new NodeType
                {
                    Id = "nodo.aviso",
                    Name = "Aviso ⚠",
                    Shape = ShapeIds.Hexagon,
                    CornerRadius = 0,
                    Fill = new ColorRgba(255, 200, 0),
                    FillStyle = FillStyle.VerticalGradient,
                    FillEnd = new ColorRgba(255, 120, 0, 128),
                    BorderThickness = 0.75,
                    BorderStyle = LineStyle.Dotted,
                    HasShadow = true,
                    FontFamily = "Segoe UI Semibold",
                    FontSize = 13.5,
                    IsItalic = true,
                    TextColor = new ColorRgba(10, 20, 30, 40),
                    TextAlignment = TextAlign.Right,
                    Padding = 6,
                    MinWidth = 90.25,
                    MinHeight = 33,
                    MaxWidth = 180,
                },
                new NodeType { Id = "nodo.biblioteca", Name = "Forma de una biblioteca", Shape = "flujo.decision" },
            ],
            ConnectorTypes =
            [
                .. Base.ConnectorTypes,
                new ConnectorType { Id = "conector.critico", Name = "Crítico", Color = new ColorRgba(200, 0, 0), Thickness = 3, LineStyle = LineStyle.Dotted, Routing = ConnectorRouting.Straight, StartCap = LineCap.Circle, EndCap = LineCap.ClosedArrow },
                new ConnectorType
                {
                    Id = "conector.organigrama",
                    Name = "Organigrama «jefe»",
                    Color = new ColorRgba(0, 84, 147, 200),
                    Thickness = 2.25,
                    Routing = ConnectorRouting.OrgChart,
                    CornerRadius = 0,
                    StartCap = LineCap.Diamond,
                    StartCapSize = 13.5,
                    EndCap = LineCap.OpenArrow,
                    EndCapSize = 6,
                    LabelFontFamily = "Arial Narrow",
                    LabelFontSize = 7.5,
                    LabelIsBold = true,
                    LabelIsItalic = true,
                    LabelColor = new ColorRgba(1, 2, 3, 4),
                    LabelBackground = ColorRgba.Transparent,
                },
                new ConnectorType { Id = "conector.cuadrado", Name = "Cuadrado", StartCap = LineCap.Square, EndCap = LineCap.Square },
            ],
            GroupTypes =
            [
                .. Base.GroupTypes,
                new GroupType { Id = "grupo.fase", Name = "Fase", Shape = ShapeIds.Rectangle, Fill = new ColorRgba(0, 255, 0, 32), BorderColor = ColorRgba.Black, BorderThickness = 2, BorderStyle = LineStyle.Solid, Padding = 20 },
                new GroupType { Id = "grupo.zona", Name = "Zona", Shape = ShapeIds.Hull, CornerRadius = 4.5, TitleFontFamily = "Georgia", TitleFontSize = 16.5, TitleIsBold = false, TitleColor = new ColorRgba(200, 10, 20, 250) },
            ],
            Root = Base.Root with { Id = Guid.NewGuid(), Text = "Central", Position = new Point2D(400, 300), Children = [hijo, padre, texto, especial] },
            FloatingNodes = [notaLibre, ideaLibre],
            FreeConnectors =
            [
                new ConnectorSnapshot { Id = Guid.NewGuid(), SourceId = nieto.Id, TargetId = especial.Id, ConnectorTypeId = "conector.critico", Label = "depende de", ControlPoints = [new Point2D(10, 20)] },
                new ConnectorSnapshot { Id = Guid.NewGuid(), SourceId = especial.Id, TargetId = hijo.Id, ConnectorTypeId = BuiltInStyleIds.FreeConnector, StyleOverride = new ConnectorStyleOverride { Thickness = 0.5, LineStyle = LineStyle.Solid, EndCap = LineCap.None } },
                new ConnectorSnapshot
                {
                    Id = Guid.NewGuid(),
                    SourceId = nieto.Id,
                    TargetId = hijo.Id,
                    ConnectorTypeId = "conector.organigrama",
                    StyleOverride = new ConnectorStyleOverride
                    {
                        Routing = ConnectorRouting.Curved,
                        StartCap = LineCap.OpenArrow,
                        StartCapSize = 20,
                        EndCap = LineCap.Diamond,
                        EndCapSize = 0.5,
                        LabelFontSize = 15,
                        LabelIsItalic = false,
                        LabelColor = ColorRgba.White,
                        LabelBackground = new ColorRgba(0, 0, 0, 128),
                    },
                },
            ],
            Groups =
            [
                new GroupSnapshot { Id = Guid.NewGuid(), MemberIds = [nieto.Id, hijo.Id], GroupTypeId = "grupo.fase", Title = "Fase 1 & <revisión>" },
                new GroupSnapshot { Id = Guid.NewGuid(), MemberIds = [especial.Id], GroupTypeId = BuiltInStyleIds.DefaultGroup },
                new GroupSnapshot { Id = Guid.NewGuid(), MemberIds = [notaLibre.Id, hijoDeLibre.Id], GroupTypeId = "grupo.zona", Title = "Libres" },
            ],
            NodeTemplates = [PlantillaCompleta(), new NodeTemplate { Id = "minima", Name = "Mínima", Root = new TemplateNode() }],
        };

        return MindMap.Restore(snapshot);
    }

    /// <summary>Árbol ancho (5 hijos por nodo) con conexiones, grupos y enlaces repartidos.</summary>
    public static MindMap Grande(int totalNodos)
    {
        var aleatorio = new Random(1234);
        var nodos = new List<(Guid Id, int Padre, string Texto)>();
        var raizId = Guid.NewGuid();
        nodos.Add((raizId, -1, "Central"));
        for (var i = 1; i < totalNodos; i++)
        {
            nodos.Add((Guid.NewGuid(), (i - 1) / 5, string.Create(CultureInfo.InvariantCulture, $"Nodo {i}")));
        }

        var hijos = new List<NodeSnapshot>[totalNodos];
        for (var i = totalNodos - 1; i >= 0; i--)
        {
            var lista = hijos[i] ?? [];
            lista.Reverse();
            var (id, padre, textoNodo) = nodos[i];
            var nodo = new NodeSnapshot
            {
                Id = id,
                Text = textoNodo,
                NodeTypeId = i == 0 ? BuiltInStyleIds.CentralNode : BuiltInStyleIds.SecondaryNode,
                Position = new Point2D(aleatorio.NextDouble() * 10_000, aleatorio.NextDouble() * 10_000),
                Branch = i == 0 ? null : Rama(),
                Links = i % 97 == 0 && i > 0 ? [LinkRef.ToNode(raizId)] : [],
                Children = lista,
            };
            if (padre >= 0)
            {
                (hijos[padre] ??= []).Add(nodo);
            }
            else
            {
                return MindMap.Restore(Base with
                {
                    Id = Guid.NewGuid(),
                    Title = "Mapa grande",
                    Metadata = new MapMetadata("Pruebas", Fecha, Fecha),
                    Root = nodo,
                    FreeConnectors =
                    [
                        .. Enumerable.Range(0, 50).Select(k => new ConnectorSnapshot
                        {
                            Id = Guid.NewGuid(),
                            SourceId = nodos[1 + k].Id,
                            TargetId = nodos[totalNodos - 1 - k].Id,
                            ConnectorTypeId = BuiltInStyleIds.FreeConnector,
                        }),
                    ],
                    Groups =
                    [
                        .. Enumerable.Range(0, 20).Select(k => new GroupSnapshot
                        {
                            Id = Guid.NewGuid(),
                            MemberIds = [nodos[10 + k].Id, nodos[(totalNodos / 2) + k].Id],
                            GroupTypeId = BuiltInStyleIds.DefaultGroup,
                        }),
                    ],
                });
            }
        }

        throw new InvalidOperationException("No se encontró el nodo central.");
    }

    /// <summary>Cadena de nodos de la profundidad indicada.</summary>
    public static MindMap Profundo(int profundidad)
    {
        var hoja = Nodo(string.Create(CultureInfo.InvariantCulture, $"n{profundidad}"));
        for (var i = profundidad - 1; i >= 1; i--)
        {
            hoja = Nodo(string.Create(CultureInfo.InvariantCulture, $"n{i}"), hoja);
        }

        return MindMap.Restore(Base with
        {
            Id = Guid.NewGuid(),
            Title = "Mapa profundo",
            Metadata = new MapMetadata("Pruebas", Fecha, Fecha),
            Root = Base.Root with { Id = Guid.NewGuid(), Children = [hoja] },
        });
    }

    public static NodeSnapshot Nodo(string texto, params NodeSnapshot[] hijos) => new()
    {
        Id = Guid.NewGuid(),
        Text = texto,
        NodeTypeId = BuiltInStyleIds.SecondaryNode,
        Branch = Rama(),
        Children = hijos,
    };

    public static BranchSnapshot Rama() => new() { Id = Guid.NewGuid(), ConnectorTypeId = BuiltInStyleIds.HierarchicalConnector };

    // ───────────────────────────── Comparación ─────────────────────────────

    /// <summary>Texto canónico con todo el contenido del mapa, para comparar con un único Assert.Equal.</summary>
    public static string Describir(MindMap mapa)
    {
        var s = mapa.ToSnapshot();
        var sb = new StringBuilder();
        Linea(sb, 0, $"mapa {s.Id} «{s.Title}» {s.Metadata.Author} {s.Metadata.CreatedAt:O} {s.Metadata.ModifiedAt:O}");
        Linea(sb, 0, $"ajustes {s.Settings} {s.Settings.Grid}");
        Linea(sb, 0, $"disposición {s.Layout}");
        foreach (var t in s.NodeTypes)
        {
            Linea(sb, 0, $"estilo nodo {t}");
        }

        foreach (var t in s.ConnectorTypes)
        {
            Linea(sb, 0, $"estilo conector {t}");
        }

        foreach (var t in s.GroupTypes)
        {
            Linea(sb, 0, $"estilo grupo {t}");
        }

        var pendientes = new Stack<(NodeSnapshot Nodo, int Nivel)>();
        for (var i = s.FloatingNodes.Count - 1; i >= 0; i--)
        {
            pendientes.Push((s.FloatingNodes[i], 0));
        }

        pendientes.Push((s.Root, 0));
        while (pendientes.TryPop(out var actual))
        {
            var n = actual.Nodo;
            var prefijo = actual.Nivel == 0 && n != s.Root ? "libre " : string.Empty;
            Linea(sb, actual.Nivel, $"{prefijo}nodo {n.Id} {n.Kind} «{n.Text}» {D(n.Position.X)},{D(n.Position.Y)} {n.Size} {n.NodeTypeId} {n.StyleOverride} {n.Icon} {n.Image} plegado={n.IsCollapsed} disposición={n.BranchLayout} notas={(n.Notes is null ? "null" : $"«{n.Notes}»")}");
            foreach (var enlace in n.Links)
            {
                Linea(sb, actual.Nivel + 1, $"enlace {enlace.Kind} «{enlace.Target}» {enlace.TargetNodeId} {(enlace.Label is null ? "null" : $"«{enlace.Label}»")}");
            }

            if (n.Branch is { } b)
            {
                Linea(sb, actual.Nivel + 1, $"rama {b.Id} {b.ConnectorTypeId} {(b.Label is null ? "null" : $"«{b.Label}»")} {b.StyleOverride} [{Puntos(b.ControlPoints)}]");
            }

            for (var i = n.Children.Count - 1; i >= 0; i--)
            {
                pendientes.Push((n.Children[i], actual.Nivel + 1));
            }
        }

        foreach (var c in s.FreeConnectors)
        {
            Linea(sb, 0, $"conexión {c.Id} {c.SourceId}→{c.TargetId} {c.ConnectorTypeId} {(c.Label is null ? "null" : $"«{c.Label}»")} {c.StyleOverride} [{Puntos(c.ControlPoints)}]");
        }

        foreach (var g in s.Groups)
        {
            Linea(sb, 0, $"grupo {g.Id} {g.GroupTypeId} «{g.Title}» [{string.Join(", ", g.MemberIds)}]");
        }

        foreach (var t in s.NodeTemplates)
        {
            Linea(sb, 0, $"plantilla «{t.Id}» «{t.Name}» {(t.Description is null ? "null" : $"«{t.Description}»")}");
            foreach (var a in t.Attributes)
            {
                Linea(sb, 1, $"atributo «{a.Key}» «{a.Name}» «{a.DefaultValue}»");
            }

            var nodos = new Stack<(TemplateNode Nodo, int Nivel)>();
            nodos.Push((t.Root, 1));
            while (nodos.TryPop(out var actual))
            {
                var n = actual.Nodo;
                Linea(sb, actual.Nivel, $"nodo {n.Kind} «{n.Text}» {D(n.Offset.X)},{D(n.Offset.Y)} {n.Size} {n.NodeTypeId ?? "null"} {n.StyleOverride} {n.Icon} notas={(n.Notes is null ? "null" : $"«{n.Notes}»")}");
                for (var i = n.Children.Count - 1; i >= 0; i--)
                {
                    nodos.Push((n.Children[i], actual.Nivel + 1));
                }
            }
        }

        return sb.ToString();
    }

    /// <summary>Plantilla con todos los datos que admite el formato: atributos, estilos, iconos y varios niveles.</summary>
    public static NodeTemplate PlantillaCompleta() => new()
    {
        Id = "riesgo.v2",
        Name = "Riesgo «crítico» & <medidas>",
        Description = "Descripción\r\ncon dos líneas",
        Attributes =
        [
            new TemplateAttribute("titulo", "Título", "Riesgo"),
            new TemplateAttribute("responsable", "Responsable"),
            new TemplateAttribute("fecha_limite", "Fecha «límite»", "  31/12  "),
        ],
        Root = new TemplateNode
        {
            Text = "{titulo} — {{literal}}",
            NodeTypeId = "nodo.aviso",
            Size = NodeSize.Fixed(new Size2D(140.5, 60)),
            StyleOverride = new NodeStyleOverride { Shape = "flujo.decision", Fill = new ColorRgba(1, 2, 3, 4), IsBold = true },
            Icon = new IconRef("tabler:alert-triangle") { Color = new ColorRgba(200, 16, 46), Placement = IconPlacement.Top },
            Notes = "Responsable: {responsable}",
            Offset = new Point2D(-0.0, 1e-300),
            Children =
            [
                new TemplateNode { Text = "Probabilidad", Kind = NodeKind.PlainText, Offset = new Point2D(180, -40.25) },
                new TemplateNode
                {
                    Text = "Medidas",
                    Offset = new Point2D(180, 40),
                    Children = [new TemplateNode { Text = string.Empty, Notes = string.Empty, Offset = new Point2D(160, 0) }],
                },
            ],
        },
    };

    private static string D(double valor) => valor.ToString("R", CultureInfo.InvariantCulture) + (double.IsNegative(valor) && valor == 0 ? "(-0)" : string.Empty);

    private static string Puntos(IEnumerable<Point2D> puntos) => string.Join("; ", puntos.Select(p => $"{D(p.X)},{D(p.Y)}"));

    private static void Linea(StringBuilder sb, int nivel, FormattableString texto) =>
        sb.Append(' ', nivel * 2).AppendLine(texto.ToString(CultureInfo.InvariantCulture));

    // ───────────────────────────── Paquetes ─────────────────────────────

    public static byte[] Guardar(TmmDocument documento)
    {
        using var flujo = new MemoryStream();
        TmmWriter.Write(documento, flujo);
        return flujo.ToArray();
    }

    public static byte[] Guardar(MindMap mapa) => Guardar(new TmmDocument(mapa));

    public static TmmLoadResult Abrir(byte[] paquete, TmmReader? lector = null)
    {
        using var flujo = new MemoryStream(paquete);
        return (lector ?? new TmmReader()).Read(flujo);
    }

    public static string LeerEntrada(byte[] paquete, string entrada)
    {
        using var flujo = new MemoryStream(paquete);
        using var zip = new ZipArchive(flujo, ZipArchiveMode.Read);
        using var lector = new StreamReader(zip.GetEntry(entrada)!.Open(), Encoding.UTF8);
        return lector.ReadToEnd();
    }

    /// <summary>Copia del paquete con una entrada cambiada (<paramref name="contenido"/> nulo la quita).</summary>
    public static byte[] ConEntrada(byte[] paquete, string entrada, byte[]? contenido)
    {
        using var flujo = new MemoryStream();
        flujo.Write(paquete);
        using (var zip = new ZipArchive(flujo, ZipArchiveMode.Update, leaveOpen: true))
        {
            zip.GetEntry(entrada)?.Delete();
            if (contenido is not null)
            {
                using var destino = zip.CreateEntry(entrada).Open();
                destino.Write(contenido);
            }
        }

        return flujo.ToArray();
    }

    public static byte[] ConEntrada(byte[] paquete, string entrada, string contenido) =>
        ConEntrada(paquete, entrada, Encoding.UTF8.GetBytes(contenido));

    /// <summary>Copia del paquete con el texto de una entrada XML transformado.</summary>
    public static byte[] Transformar(byte[] paquete, string entrada, Func<string, string> cambio) =>
        ConEntrada(paquete, entrada, cambio(LeerEntrada(paquete, entrada)));
}

/// <summary>Carpeta temporal que se borra al terminar la prueba.</summary>
internal sealed class CarpetaTemporal : IDisposable
{
    public CarpetaTemporal()
    {
        Ruta = Path.Combine(Path.GetTempPath(), "sgmm-pruebas", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Ruta);
    }

    public string Ruta { get; }

    public string Archivo(string nombre) => Path.Combine(Ruta, nombre);

    public void Dispose()
    {
        foreach (var archivo in Directory.EnumerateFiles(Ruta))
        {
            File.SetAttributes(archivo, FileAttributes.Normal);
        }

        Directory.Delete(Ruta, recursive: true);
    }
}

/// <summary>Reloj que siempre da la misma hora.</summary>
internal sealed class RelojFijo(DateTimeOffset ahora) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => ahora;
}
