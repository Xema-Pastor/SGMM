using SGMM.App.Mvvm;
using SGMM.App.Services;
using SGMM.Core.Model;

namespace SGMM.App.ViewModels;

/// <summary>Clase de vínculo que se elige en el diálogo Insertar vínculo.</summary>
public enum LinkTargetKind
{
    /// <summary>Página de internet.</summary>
    Web,

    /// <summary>Carpeta local o de red.</summary>
    Folder,

    /// <summary>Archivo (Office, PDF…).</summary>
    File,

    /// <summary>Otro nodo del mapa.</summary>
    Node,
}

/// <summary>
/// ViewModel del diálogo Insertar vínculo (Ctrl+L): dirección web, carpeta, archivo (con ruta relativa
/// al <c>.tmm</c> o absoluta) u otro nodo del mapa. No cambia el mapa: quien lo abre lee
/// <see cref="ToLink"/> si el usuario acepta.
/// </summary>
public sealed class LinkDialogViewModel : ObservableObject
{
    private const int MaxNodeTextLength = 80;

    private readonly IDialogService _dialogs;
    private readonly string? _mapFilePath;
    private readonly IReadOnlyList<Option<Guid>> _allNodes;
    private LinkTargetKind _kind;
    private string _url = string.Empty;
    private string _path = string.Empty;
    private bool _useRelativePath;
    private string _nodeFilter = string.Empty;
    private IReadOnlyList<Option<Guid>> _nodeChoices;
    private Option<Guid>? _selectedNode;

    /// <summary>Crea el ViewModel.</summary>
    /// <param name="map">Mapa, para elegir el nodo de destino.</param>
    /// <param name="nodeId">Nodo que recibe el vínculo (no puede enlazarse a sí mismo).</param>
    /// <param name="mapFilePath">Archivo del mapa; <see langword="null"/> si no se ha guardado (no hay rutas relativas).</param>
    /// <param name="current">Vínculo que se edita; <see langword="null"/> si es nuevo.</param>
    /// <param name="dialogs">Diálogos, para elegir el archivo o la carpeta.</param>
    public LinkDialogViewModel(MindMap map, Guid nodeId, string? mapFilePath, LinkRef? current, IDialogService dialogs)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(dialogs);
        _dialogs = dialogs;
        _mapFilePath = mapFilePath;
        IsEditing = current is not null;
        _allNodes = NodesInOrder(map).Where(n => n.Id != nodeId).Select(n => new Option<Guid>(n.Id, NodeCaption(n))).ToList();
        _nodeChoices = _allNodes;

        AcceptCommand = new RelayCommand(() => CloseRequested?.Invoke(this, true), () => IsValid);
        CancelCommand = new RelayCommand(() => CloseRequested?.Invoke(this, false));
        BrowseCommand = new RelayCommand(Browse, () => Kind is LinkTargetKind.File or LinkTargetKind.Folder);

        _useRelativePath = CanUseRelativePath;
        Load(current);
    }

    /// <summary>Pide a la vista que se cierre; el argumento indica si el usuario acepta.</summary>
    public event EventHandler<bool>? CloseRequested;

    /// <summary>Si se edita un vínculo que ya existía.</summary>
    public bool IsEditing { get; }

    /// <summary>Título de la ventana.</summary>
    public string Title => IsEditing ? "Editar vínculo" : "Insertar vínculo";

    /// <summary>Clase de vínculo.</summary>
    public LinkTargetKind Kind
    {
        get => _kind;
        set
        {
            if (SetProperty(ref _kind, value))
            {
                OnPropertyChanged(nameof(IsWeb));
                OnPropertyChanged(nameof(IsFolder));
                OnPropertyChanged(nameof(IsFile));
                OnPropertyChanged(nameof(IsNode));
                OnPropertyChanged(nameof(IsPath));
                OnTargetChanged();
            }
        }
    }

    /// <summary>Para el botón de opción «Página web».</summary>
    public bool IsWeb
    {
        get => Kind == LinkTargetKind.Web;
        set { if (value) { Kind = LinkTargetKind.Web; } }
    }

    /// <summary>Para el botón de opción «Carpeta».</summary>
    public bool IsFolder
    {
        get => Kind == LinkTargetKind.Folder;
        set { if (value) { Kind = LinkTargetKind.Folder; } }
    }

    /// <summary>Para el botón de opción «Archivo».</summary>
    public bool IsFile
    {
        get => Kind == LinkTargetKind.File;
        set { if (value) { Kind = LinkTargetKind.File; } }
    }

    /// <summary>Para el botón de opción «Nodo del mapa».</summary>
    public bool IsNode
    {
        get => Kind == LinkTargetKind.Node;
        set { if (value) { Kind = LinkTargetKind.Node; } }
    }

    /// <summary>Si el vínculo es a una carpeta o a un archivo.</summary>
    public bool IsPath => Kind is LinkTargetKind.Folder or LinkTargetKind.File;

    /// <summary>Dirección web.</summary>
    public string Url
    {
        get => _url;
        set
        {
            if (SetProperty(ref _url, value ?? string.Empty))
            {
                OnTargetChanged();
            }
        }
    }

    /// <summary>Ruta de la carpeta o del archivo, tal como se escribe o se elige.</summary>
    public string Path
    {
        get => _path;
        set
        {
            if (SetProperty(ref _path, value ?? string.Empty))
            {
                OnTargetChanged();
            }
        }
    }

    /// <summary>Si la ruta se guarda relativa a la carpeta del <c>.tmm</c>.</summary>
    public bool UseRelativePath
    {
        get => _useRelativePath;
        set
        {
            if (SetProperty(ref _useRelativePath, value && CanUseRelativePath))
            {
                OnTargetChanged();
            }
        }
    }

    /// <summary>Si se pueden usar rutas relativas (el mapa tiene archivo).</summary>
    public bool CanUseRelativePath => _mapFilePath is not null;

    /// <summary>Explicación de la opción de ruta relativa.</summary>
    public string RelativePathHint => _mapFilePath is null
        ? "Guarde el mapa para poder usar rutas relativas."
        : $"Relativa a la carpeta del mapa ({System.IO.Path.GetDirectoryName(_mapFilePath)}). Sigue funcionando si se mueve la carpeta entera.";

    /// <summary>Texto para buscar el nodo de destino.</summary>
    public string NodeFilter
    {
        get => _nodeFilter;
        set
        {
            if (SetProperty(ref _nodeFilter, value ?? string.Empty))
            {
                var filter = _nodeFilter.Trim();
                NodeChoices = filter.Length == 0
                    ? _allNodes
                    : _allNodes.Where(n => n.Name.Contains(filter, StringComparison.CurrentCultureIgnoreCase)).ToList();
            }
        }
    }

    /// <summary>Nodos que se pueden elegir como destino (los que coinciden con <see cref="NodeFilter"/>).</summary>
    public IReadOnlyList<Option<Guid>> NodeChoices
    {
        get => _nodeChoices;
        private set => SetProperty(ref _nodeChoices, value);
    }

    /// <summary>Nodo de destino elegido.</summary>
    public Option<Guid>? SelectedNode
    {
        get => _selectedNode;
        set
        {
            if (SetProperty(ref _selectedNode, value))
            {
                OnTargetChanged();
            }
        }
    }

    /// <summary>Cómo se guardará el destino, o por qué todavía no se puede aceptar.</summary>
    public string Preview
    {
        get
        {
            if (Kind == LinkTargetKind.Node)
            {
                return SelectedNode is { } node ? $"Irá al nodo «{node.Name}»." : "Elija el nodo de destino.";
            }

            if (Kind == LinkTargetKind.Web)
            {
                return Url.Trim().Length == 0 ? "Escriba la dirección." : $"Se abrirá {LinkTargets.NormalizeUrl(Url)}";
            }

            return StoredPath() is { } stored ? $"Se guardará: {stored}"
                : Path.Trim().Length == 0 ? (Kind == LinkTargetKind.Folder ? "Elija la carpeta." : "Elija el archivo.")
                : "La ruta no es válida: escriba una ruta completa (por ejemplo, C:\\Proyectos o \\\\servidor\\carpeta).";
        }
    }

    /// <summary>Si los datos permiten crear el vínculo.</summary>
    public bool IsValid => Kind switch
    {
        LinkTargetKind.Web => Url.Trim().Length > 0,
        LinkTargetKind.Node => SelectedNode is not null,
        _ => StoredPath() is not null,
    };

    /// <summary>Acepta (solo con datos válidos).</summary>
    public RelayCommand AcceptCommand { get; }

    /// <summary>Cierra sin cambios.</summary>
    public RelayCommand CancelCommand { get; }

    /// <summary>Elige la carpeta o el archivo con el diálogo de Windows.</summary>
    public RelayCommand BrowseCommand { get; }

    /// <summary>El vínculo con los datos elegidos.</summary>
    /// <exception cref="InvalidOperationException">Si los datos no son válidos (<see cref="IsValid"/>).</exception>
    public LinkRef ToLink()
    {
        if (!IsValid)
        {
            throw new InvalidOperationException("Los datos del vínculo no son válidos.");
        }

        switch (Kind)
        {
            case LinkTargetKind.Web:
                return LinkRef.ToExternal(LinkKind.Url, LinkTargets.NormalizeUrl(Url));
            case LinkTargetKind.Node:
                return LinkRef.ToNode(SelectedNode!.Value);
            default:
                // Un archivo .tmm se guarda como enlace a otro mapa; se abre igual que cualquier archivo.
                var path = StoredPath()!;
                var kind = path.EndsWith(".tmm", StringComparison.OrdinalIgnoreCase) ? LinkKind.Map : LinkKind.File;
                return LinkRef.ToExternal(kind, path);
        }
    }

    /// <summary>
    /// Ruta que se guarda: absoluta, o relativa si se ha pedido y se puede (misma unidad o servidor
    /// que el mapa). Las carpetas terminan en un separador.
    /// </summary>
    private string? StoredPath()
    {
        if (LinkTargets.ResolvePath(Path, _mapFilePath) is not { } full)
        {
            return null;
        }

        if (Kind == LinkTargetKind.Folder)
        {
            full = LinkTargets.AsFolder(full);
        }
        else if (LinkTargets.IsFolder(full))
        {
            return null;
        }

        return UseRelativePath && _mapFilePath is not null ? LinkTargets.MakeRelative(full, _mapFilePath) ?? full : full;
    }

    private void Load(LinkRef? current)
    {
        switch (current)
        {
            case null:
                _kind = LinkTargetKind.Web;
                break;
            case { Kind: LinkKind.Url }:
                _kind = LinkTargetKind.Web;
                _url = current.Target;
                break;
            case { TargetNodeId: Guid targetId }:
                _kind = LinkTargetKind.Node;
                _selectedNode = _allNodes.FirstOrDefault(n => n.Value == targetId);
                break;
            default:
                _kind = LinkTargets.IsFolder(current.Target) ? LinkTargetKind.Folder : LinkTargetKind.File;
                _path = LinkTargets.ResolvePath(current.Target, _mapFilePath) ?? current.Target;
                _useRelativePath = CanUseRelativePath && !System.IO.Path.IsPathFullyQualified(current.Target.Trim());
                break;
        }
    }

    private void Browse()
    {
        var initial = LinkTargets.ResolvePath(Path, _mapFilePath) is { } full
            ? (Kind == LinkTargetKind.Folder ? full.TrimEnd('\\', '/') : System.IO.Path.GetDirectoryName(full))
            : _mapFilePath is null ? null : System.IO.Path.GetDirectoryName(_mapFilePath);
        var chosen = Kind == LinkTargetKind.Folder
            ? _dialogs.AskFolder("Elegir la carpeta del vínculo", initial)
            : _dialogs.AskLinkFilePath(initial);
        if (chosen is not null)
        {
            Path = Kind == LinkTargetKind.Folder ? LinkTargets.AsFolder(chosen) : chosen;
        }
    }

    private void OnTargetChanged()
    {
        OnPropertyChanged(nameof(Preview));
        OnPropertyChanged(nameof(IsValid));
        RelayCommand.RaiseCanExecuteChanged();
    }

    private static IEnumerable<Node> NodesInOrder(MindMap map)
    {
        yield return map.Root;
        foreach (var node in map.GetDescendants(map.Root.Id))
        {
            yield return node;
        }

        foreach (var floating in map.FloatingNodes)
        {
            yield return floating;
            foreach (var node in map.GetDescendants(floating.Id))
            {
                yield return node;
            }
        }
    }

    private static string NodeCaption(Node node)
    {
        var text = string.Join(' ', node.Text.Split(['\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries)).Trim();
        if (text.Length == 0)
        {
            text = node.Image is not null ? "(imagen)" : node.Icon is not null ? "(icono)" : "(sin texto)";
        }

        return text.Length > MaxNodeTextLength ? string.Concat(text.AsSpan(0, MaxNodeTextLength - 1), "…") : text;
    }
}
