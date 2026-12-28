using System.Globalization;
using System.Text;
using SGMM.Core.Model;
using SGMM.Core.Styles;
using SGMM.Core.Templates;

namespace SGMM.Core.Tests.Model;

/// <summary>
/// Utilidades para construir descripciones de mapas (<see cref="MapSnapshot"/>) y compararlas.
/// </summary>
internal static class DescripcionDeMapa
{
    public static readonly DateTimeOffset Fecha = new(2026, 12, 23, 10, 30, 0, TimeSpan.FromHours(1));

    /// <summary>Nodo con su rama (no central).</summary>
    public static NodeSnapshot Nodo(string texto, params NodeSnapshot[] hijos) => new()
    {
        Id = Guid.NewGuid(),
        Text = texto,
        NodeTypeId = BuiltInStyleIds.SecondaryNode,
        Branch = Rama(),
        Children = hijos,
    };

    public static BranchSnapshot Rama() => new() { Id = Guid.NewGuid(), ConnectorTypeId = BuiltInStyleIds.HierarchicalConnector };

    /// <summary>Mapa con el nodo central indicado y la paleta predeterminada.</summary>
    public static MapSnapshot Mapa(params NodeSnapshot[] hijosDelCentral) => new()
    {
        Id = Guid.NewGuid(),
        Title = "Mapa",
        Metadata = new MapMetadata("Pruebas", Fecha, Fecha),
        NodeTypes = [.. MindMap.Create("x", "y").Palette.NodeTypes],
        ConnectorTypes = [.. MindMap.Create("x", "y").Palette.ConnectorTypes],
        GroupTypes = [.. MindMap.Create("x", "y").Palette.GroupTypes],
        Root = new NodeSnapshot
        {
            Id = Guid.NewGuid(),
            Text = "Central",
            NodeTypeId = BuiltInStyleIds.CentralNode,
            Children = hijosDelCentral,
        },
    };

    /// <summary>
    /// Texto canónico con todo el contenido de la descripción, para comparar dos mapas con un único
    /// <c>Assert.Equal</c> y ver con claridad en qué se diferencian.
    /// </summary>
    public static string Describir(MapSnapshot s)
    {
        var sb = new StringBuilder();
        Linea(sb, 0, $"mapa {s.Id} «{s.Title}» {s.Metadata}");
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
            Linea(sb, actual.Nivel, $"{prefijo}nodo {n.Id} {n.Kind} «{n.Text}» {n.Position} {n.Size} {n.NodeTypeId} {n.StyleOverride} {n.Icon} {n.Image} plegado={n.IsCollapsed} disposición={n.BranchLayout} notas=«{n.Notes}»");
            foreach (var enlace in n.Links)
            {
                Linea(sb, actual.Nivel + 1, $"enlace {enlace}");
            }

            if (n.Branch is { } b)
            {
                Linea(sb, actual.Nivel + 1, $"rama {b.Id} {b.ConnectorTypeId} «{b.Label}» {b.StyleOverride} [{string.Join("; ", b.ControlPoints)}]");
            }

            for (var i = n.Children.Count - 1; i >= 0; i--)
            {
                pendientes.Push((n.Children[i], actual.Nivel + 1));
            }
        }

        foreach (var c in s.FreeConnectors)
        {
            Linea(sb, 0, $"conexión {c.Id} {c.SourceId}→{c.TargetId} {c.ConnectorTypeId} «{c.Label}» {c.StyleOverride} [{string.Join("; ", c.ControlPoints)}]");
        }

        foreach (var g in s.Groups)
        {
            Linea(sb, 0, $"grupo {g.Id} {g.GroupTypeId} «{g.Title}» [{string.Join(", ", g.MemberIds)}]");
        }

        foreach (var t in s.NodeTemplates)
        {
            DescribirPlantilla(sb, t);
        }

        return sb.ToString();
    }

    /// <summary>Añade la descripción de una plantilla de nodo: sus datos, sus atributos y su estructura.</summary>
    public static void DescribirPlantilla(StringBuilder sb, NodeTemplate t)
    {
        Linea(sb, 0, $"plantilla «{t.Id}» «{t.Name}» «{t.Description}»");
        foreach (var a in t.Attributes)
        {
            Linea(sb, 1, $"atributo {a}");
        }

        var pendientes = new Stack<(TemplateNode Nodo, int Nivel)>();
        pendientes.Push((t.Root, 1));
        while (pendientes.TryPop(out var actual))
        {
            var n = actual.Nodo;
            Linea(sb, actual.Nivel, $"nodo {n.Kind} «{n.Text}» {n.Offset} {n.Size} {n.NodeTypeId} {n.StyleOverride} {n.Icon} notas=«{n.Notes}»");
            for (var i = n.Children.Count - 1; i >= 0; i--)
            {
                pendientes.Push((n.Children[i], actual.Nivel + 1));
            }
        }
    }

    private static void Linea(StringBuilder sb, int nivel, FormattableString texto) =>
        sb.Append(' ', nivel * 2).AppendLine(texto.ToString(CultureInfo.InvariantCulture));
}
