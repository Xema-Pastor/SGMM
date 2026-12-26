using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.Core.Commands;

/// <summary>
/// Aplica una biblioteca de estilos a un mapa en un único paso de deshacer: cambia la configuración
/// general y empareja los tipos de nodo, de conector y de grupo de la biblioteca con los del mapa.
/// </summary>
/// <remarks>
/// <para>Reglas del emparejamiento, para cada clase de tipo (nodo, conector y grupo):</para>
/// <list type="number">
///   <item>Un tipo de la biblioteca se empareja con el tipo del mapa que tiene el mismo nombre
///   (<see cref="StyleLibrary.SameName"/>). Cada tipo del mapa se empareja como mucho una vez.</item>
///   <item>Si no hay ninguno con su nombre y su Id es el de un tipo integrado
///   (<see cref="BuiltInStyleIds"/>), se empareja con ese tipo integrado del mapa. Así una biblioteca
///   que renombra «Central» sigue aplicándose al nodo central.</item>
///   <item>El tipo emparejado toma todos los valores de la biblioteca, también el nombre, y conserva su
///   Id: los nodos, conectores y grupos que lo usan cambian de aspecto.</item>
///   <item>Los tipos de la biblioteca sin pareja se añaden al mapa, con su Id si está libre o con
///   uno nuevo si no. Si la biblioteca repite un nombre, solo cuenta el primero.</item>
///   <item>Los tipos del mapa que no están en la biblioteca no cambian.</item>
/// </list>
/// <para>Los cambios se calculan al crear el comando, con el estado del mapa en ese momento.</para>
/// </remarks>
public sealed class ApplyStyleLibraryCommand : IUndoableCommand
{
    private readonly CompositeCommand _commands;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="library">Biblioteca que se aplica.</param>
    public ApplyStyleLibraryCommand(MindMap map, StyleLibrary library)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(library);
        ArgumentNullException.ThrowIfNull(library.Settings, nameof(library));
        Library = library;
        Description = $"Aplicar el estilo «{library.Name}»";

        var commands = new List<IUndoableCommand>();
        if (library.Settings != map.Settings)
        {
            commands.Add(new SetGeneralSettingsCommand(map, library.Settings));
            ChangesSettings = true;
        }

        var palette = map.Palette;
        Plan(
            palette.NodeTypes,
            library.NodeTypes,
            new Kind<NodeType>(
                "nodo",
                t => t.Id,
                t => t.Name,
                (t, id) => t with { Id = id },
                BuiltInStyleIds.IsBuiltInNodeType,
                t => new UpdateNodeTypeCommand(map, t),
                t => new AddNodeTypeCommand(map, t)),
            commands);
        Plan(
            palette.ConnectorTypes,
            library.ConnectorTypes,
            new Kind<ConnectorType>(
                "conector",
                t => t.Id,
                t => t.Name,
                (t, id) => t with { Id = id },
                BuiltInStyleIds.IsBuiltInConnectorType,
                t => new UpdateConnectorTypeCommand(map, t),
                t => new AddConnectorTypeCommand(map, t)),
            commands);
        Plan(
            palette.GroupTypes,
            library.GroupTypes,
            new Kind<GroupType>(
                "grupo",
                t => t.Id,
                t => t.Name,
                (t, id) => t with { Id = id },
                id => id == BuiltInStyleIds.DefaultGroup,
                t => new UpdateGroupTypeCommand(map, t),
                t => new AddGroupTypeCommand(map, t)),
            commands);

        _commands = new CompositeCommand(Description, commands);
    }

    /// <inheritdoc />
    public string Description { get; }

    /// <summary>Biblioteca que se aplica.</summary>
    public StyleLibrary Library { get; }

    /// <summary>Indica si la configuración general cambia.</summary>
    public bool ChangesSettings { get; }

    /// <summary>Número de tipos del mapa que cambian (emparejados con uno de la biblioteca con otros valores).</summary>
    public int UpdatedTypeCount { get; private set; }

    /// <summary>Número de tipos de la biblioteca que se añaden al mapa por no tener pareja.</summary>
    public int AddedTypeCount { get; private set; }

    /// <summary>Indica si aplicar la biblioteca cambia algo; si no, no hace falta ejecutar el comando.</summary>
    public bool HasChanges => _commands.Commands.Count > 0;

    /// <inheritdoc />
    public void Execute() => _commands.Execute();

    /// <inheritdoc />
    public void Undo() => _commands.Undo();

    private void Plan<T>(IReadOnlyList<T> mapTypes, IReadOnlyList<T> libraryTypes, Kind<T> kind, List<IUndoableCommand> commands)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(libraryTypes);

        // Tipos de la biblioteca que cuentan: con nombre y sin repetir el de uno anterior.
        var candidates = new List<T>();
        foreach (var type in libraryTypes)
        {
            if (type is not null
                && !string.IsNullOrWhiteSpace(kind.NameOf(type))
                && !candidates.Exists(c => StyleLibrary.SameName(kind.NameOf(c), kind.NameOf(type))))
            {
                candidates.Add(type);
            }
        }

        // Primero por nombre y después, para los que quedan, por Id integrado.
        var matches = new T?[candidates.Count];
        var used = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < candidates.Count; i++)
        {
            var name = kind.NameOf(candidates[i]);
            var match = mapTypes.FirstOrDefault(m => !used.Contains(kind.IdOf(m)) && StyleLibrary.SameName(kind.NameOf(m), name));
            if (match is not null)
            {
                matches[i] = match;
                used.Add(kind.IdOf(match));
            }
        }

        for (var i = 0; i < candidates.Count; i++)
        {
            var id = kind.IdOf(candidates[i]);
            if (matches[i] is null && kind.IsBuiltIn(id) && !used.Contains(id)
                && mapTypes.FirstOrDefault(m => kind.IdOf(m) == id) is { } builtIn)
            {
                matches[i] = builtIn;
                used.Add(id);
            }
        }

        var takenIds = new HashSet<string>(mapTypes.Select(kind.IdOf), StringComparer.Ordinal);
        for (var i = 0; i < candidates.Count; i++)
        {
            var type = candidates[i];
            if (matches[i] is { } match)
            {
                var updated = kind.WithId(type, kind.IdOf(match));
                if (!updated.Equals(match))
                {
                    commands.Add(kind.Update(updated));
                    UpdatedTypeCount++;
                }
            }
            else
            {
                var id = UniqueId(kind.IdOf(type), kind.Prefix, takenIds);
                takenIds.Add(id);
                commands.Add(kind.Add(kind.WithId(type, id)));
                AddedTypeCount++;
            }
        }
    }

    private static string UniqueId(string? id, string prefix, HashSet<string> taken)
    {
        var baseId = string.IsNullOrWhiteSpace(id) ? $"{prefix}.{Guid.NewGuid():N}"[..(prefix.Length + 9)] : id;
        if (!taken.Contains(baseId))
        {
            return baseId;
        }

        for (var n = 2; ; n++)
        {
            var candidate = $"{baseId}-{n}";
            if (!taken.Contains(candidate))
            {
                return candidate;
            }
        }
    }

    /// <summary>Lo que distingue a cada clase de tipo (nodo, conector o grupo) al emparejar.</summary>
    private sealed record Kind<T>(
        string Prefix,
        Func<T, string> IdOf,
        Func<T, string> NameOf,
        Func<T, string, T> WithId,
        Func<string?, bool> IsBuiltIn,
        Func<T, IUndoableCommand> Update,
        Func<T, IUndoableCommand> Add);
}
