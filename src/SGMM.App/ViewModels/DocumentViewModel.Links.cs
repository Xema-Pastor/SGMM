using System.IO;
using SGMM.App.Mvvm;
using SGMM.App.Services;
using SGMM.Core.Commands;
using SGMM.Core.Model;

namespace SGMM.App.ViewModels;

/// <summary>Vínculos de los nodos: insertarlos, quitarlos y abrirlos.</summary>
public sealed partial class DocumentViewModel
{
    private ILinkLauncher _links = NoLinkLauncher.Instance;

    /// <summary>Insertar &gt; Vínculo (Ctrl+L): pone o cambia el vínculo del nodo principal de la selección.</summary>
    public RelayCommand InsertLinkCommand { get; private set; } = null!;

    /// <summary>Abre el vínculo del nodo principal de la selección (igual que Mayús + clic).</summary>
    public RelayCommand OpenLinkCommand { get; private set; } = null!;

    /// <summary>Quita los vínculos de los nodos seleccionados.</summary>
    public RelayCommand RemoveLinkCommand { get; private set; } = null!;

    /// <summary>
    /// Indica si el nodo tiene un vínculo que abrir: uno insertado o una URL escrita en su texto.
    /// </summary>
    /// <param name="nodeId">Nodo.</param>
    public bool HasLink(Guid nodeId) => Map.TryGetNode(nodeId, out var node) && LinkTargets.EffectiveLink(node) is not null;

    /// <summary>
    /// Texto que explica a dónde lleva el vínculo del nodo (para la ayuda emergente del lienzo).
    /// </summary>
    /// <param name="nodeId">Nodo.</param>
    /// <returns>El texto, o <see langword="null"/> si el nodo no tiene vínculo.</returns>
    public string? DescribeLink(Guid nodeId)
    {
        if (!Map.TryGetNode(nodeId, out var node) || LinkTargets.EffectiveLink(node) is not { } link)
        {
            return null;
        }

        var target = link.Kind switch
        {
            LinkKind.Url when node.Links.Count == 0 => $"{link.Target}\n(dirección escrita en el texto)",
            LinkKind.Url => link.Target,
            LinkKind.Node => Map.TryGetNode(link.TargetNodeId!.Value, out var destination)
                ? $"Nodo: «{OneLine(destination.Text)}»"
                : "Nodo que ya no existe",
            _ => $"{(LinkTargets.IsFolder(link.Target) ? "Carpeta" : link.Kind == LinkKind.Map ? "Mapa" : "Archivo")}: "
                + (LinkTargets.ResolvePath(link.Target, FilePath) ?? link.Target),
        };
        var action = link.Kind == LinkKind.Node ? "ir al nodo" : "abrir";
        return $"{target}\nMayús + clic para {action}.";
    }

    /// <summary>
    /// Abre el vínculo del nodo: la página web en el navegador, la carpeta en el Explorador de Windows,
    /// el archivo con su aplicación predeterminada; o selecciona el nodo de destino. Avisa si el archivo
    /// o la carpeta no existen y pide confirmación antes de abrir un ejecutable.
    /// </summary>
    /// <param name="nodeId">Nodo.</param>
    /// <returns><see langword="true"/> si el nodo tiene vínculo (aunque no se haya podido abrir).</returns>
    public bool OpenLink(Guid nodeId)
    {
        if (!Map.TryGetNode(nodeId, out var node) || LinkTargets.EffectiveLink(node) is not { } link)
        {
            return false;
        }

        CancelEdit();
        switch (link.Kind)
        {
            case LinkKind.Node:
                GoToNode(link.TargetNodeId!.Value);
                break;
            case LinkKind.Url:
                OpenUrl(link.Target);
                break;
            default:
                OpenPath(link.Target);
                break;
        }

        return true;
    }

    private void InitializeLinks(ILinkLauncher? links)
    {
        _links = links ?? NoLinkLauncher.Instance;
        InsertLinkCommand = new RelayCommand(InsertLink, () => PrimarySelectionId is not null);
        OpenLinkCommand = new RelayCommand(
            () => OpenLink(PrimarySelectionId!.Value),
            () => PrimarySelectionId is Guid id && HasLink(id));
        RemoveLinkCommand = new RelayCommand(RemoveLinks, () => SelectedNodes().Any(n => n.Links.Count > 0));
    }

    private void InsertLink()
    {
        if (PrimarySelectionId is not Guid id || !Map.TryGetNode(id, out var node))
        {
            return;
        }

        CancelEdit();
        CancelReparentPick();
        var current = node.Links.Count > 0 ? node.Links[0] : null;
        var dialog = new LinkDialogViewModel(Map, id, FilePath, current, _dialogs);
        if (!_dialogs.ShowLink(dialog) || !dialog.IsValid)
        {
            return;
        }

        // Se cambia el primer vínculo, que es el que se abre; los demás (si los hay) se conservan.
        List<LinkRef> links = [dialog.ToLink(), .. node.Links.Skip(1)];
        if (SetNodeLinksCommand.WouldChange(Map, id, links))
        {
            Execute(new SetNodeLinksCommand(Map, id, links, current is null ? "Insertar vínculo" : "Cambiar vínculo"));
        }
    }

    private void RemoveLinks()
    {
        var commands = SelectedNodes()
            .Where(n => n.Links.Count > 0)
            .Select(n => (IUndoableCommand)new SetNodeLinksCommand(Map, n.Id, [], "Quitar vínculo"))
            .ToList();
        if (commands.Count == 0)
        {
            return;
        }

        CancelEdit();
        Execute(commands.Count == 1 ? commands[0] : new CompositeCommand("Quitar vínculos", commands));
    }

    /// <summary>Selecciona el nodo de destino de un vínculo interno, desplegando las ramas que lo ocultan.</summary>
    private void GoToNode(Guid targetId)
    {
        if (!Map.TryGetNode(targetId, out var target))
        {
            _dialogs.ShowError("El nodo de destino del vínculo ya no existe.");
            return;
        }

        var collapsed = new List<Guid>();
        for (var parentId = target.ParentId; parentId is Guid id; parentId = Map.GetNode(id).ParentId)
        {
            if (Map.GetNode(id).IsCollapsed)
            {
                collapsed.Add(id);
            }
        }

        if (collapsed.Count > 0)
        {
            Execute(new SetCollapsedCommand(Map, collapsed, collapsed: false));
        }

        SelectOnly(targetId);
        BringIntoViewRequested?.Invoke(this, targetId);
    }

    private void OpenUrl(string url)
    {
        if (!LinkTargets.IsSafeUrl(url)
            && !_dialogs.Confirm($"El vínculo no es una página web normal y puede abrir otro programa del equipo:\n\n{url}\n\n¿Quiere abrirlo de todos modos?"))
        {
            return;
        }

        Launch(url);
    }

    private void OpenPath(string target)
    {
        if (LinkTargets.ResolvePath(target, FilePath) is not { } full)
        {
            _dialogs.ShowError(FilePath is null && target.Trim().Length > 0 && !Path.IsPathRooted(target.Trim())
                ? $"La ruta «{target}» es relativa a la carpeta del mapa, y el mapa todavía no se ha guardado.\n\nGuarde el mapa para poder abrir el vínculo."
                : $"La ruta del vínculo no es válida:\n\n{target}");
            return;
        }

        var isFolder = LinkTargets.IsFolder(target) || _links.DirectoryExists(full);
        if (isFolder ? !_links.DirectoryExists(full) : !_links.FileExists(full))
        {
            _dialogs.ShowError(
                $"No se encuentra {(isFolder ? "la carpeta" : "el archivo")} del vínculo:\n\n{full}\n\n" +
                "Puede que se haya movido, borrado o cambiado de nombre, o que la unidad de red no esté disponible.");
            return;
        }

        if (!isFolder && LinkTargets.IsExecutable(full)
            && !_dialogs.Confirm($"El vínculo abre un archivo que puede ejecutar programas en el equipo:\n\n{full}\n\nÁbralo solo si confía en su origen. ¿Quiere abrirlo?"))
        {
            return;
        }

        Launch(full);
    }

    private void Launch(string target)
    {
        try
        {
            _links.Open(target);
        }
        catch (InvalidOperationException e)
        {
            _dialogs.ShowError($"No se puede abrir el vínculo:\n\n{target}\n\n{e.Message}");
        }
    }

    private static string OneLine(string text)
    {
        var line = string.Join(' ', text.Split(['\n', '\r'], StringSplitOptions.RemoveEmptyEntries)).Trim();
        return line.Length > 60 ? string.Concat(line.AsSpan(0, 59), "…") : line;
    }
}
