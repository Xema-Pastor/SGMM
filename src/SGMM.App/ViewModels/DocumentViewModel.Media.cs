using System.IO;
using System.Security.Cryptography;
using SGMM.App.Icons;
using SGMM.App.Mvvm;
using SGMM.App.Services;
using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Styles;
using SGMM.Layout;

namespace SGMM.App.ViewModels;

/// <summary>Imágenes e iconos de los nodos.</summary>
public sealed partial class DocumentViewModel
{
    /// <summary>Carpeta de las imágenes dentro de <c>assets/</c>.</summary>
    public const string ImageAssetFolder = "images/";

    private const double FreeOffset = 40;

    private readonly MediaServices _media;
    private readonly Dictionary<string, IconDefinition> _embeddedIcons = new(StringComparer.Ordinal);
    private int _mediaVersion;

    /// <summary>Catálogo de iconos.</summary>
    public IconCatalog Icons => _media.Icons;

    /// <summary>Número que cambia cuando cambian los recursos o los iconos disponibles.</summary>
    public int MediaVersion => _mediaVersion + _media.Icons.Version;

    /// <summary>Inserta una imagen en el nodo principal de la selección (la pide al usuario).</summary>
    public RelayCommand InsertImageInNodeCommand { get; private set; } = null!;

    /// <summary>Inserta una imagen como nodo hijo del nodo principal de la selección.</summary>
    public RelayCommand InsertImageAsChildCommand { get; private set; } = null!;

    /// <summary>Inserta una imagen libre en el lienzo.</summary>
    public RelayCommand InsertFreeImageCommand { get; private set; } = null!;

    /// <summary>Cambia el archivo de la imagen del nodo principal, conservando su ancho.</summary>
    public RelayCommand ReplaceImageCommand { get; private set; } = null!;

    /// <summary>Quita la imagen de los nodos seleccionados.</summary>
    public RelayCommand RemoveImageCommand { get; private set; } = null!;

    /// <summary>Devuelve las imágenes seleccionadas a su tamaño natural.</summary>
    public RelayCommand ResetImageSizeCommand { get; private set; } = null!;

    /// <summary>Quita el icono de los nodos seleccionados.</summary>
    public RelayCommand RemoveIconCommand { get; private set; } = null!;

    /// <summary>Si algún nodo seleccionado tiene imagen.</summary>
    public bool SelectionHasImage => SelectedNodes().Any(n => n.Image is not null);

    /// <summary>Si algún nodo seleccionado tiene icono.</summary>
    public bool SelectionHasIcon => SelectedNodes().Any(n => n.Icon is not null);

    /// <summary>Contenido de un recurso del documento.</summary>
    /// <param name="name">Nombre (relativo a <c>assets/</c>).</param>
    /// <param name="content">Contenido.</param>
    /// <returns><see langword="true"/> si existe.</returns>
    public bool TryGetAsset(string name, out ReadOnlyMemory<byte> content) => _assets.TryGetValue(name, out content);

    /// <summary>
    /// Dibujo de un icono: el del catálogo o, si no está (por ejemplo, porque no se ha descargado la
    /// biblioteca completa), la copia guardada en el archivo.
    /// </summary>
    /// <param name="key">Clave del icono.</param>
    public IconDefinition? ResolveIcon(string key) =>
        string.IsNullOrEmpty(key) ? null : _media.Icons.Find(key) ?? _embeddedIcons.GetValueOrDefault(key);

    /// <summary>
    /// Lee un archivo de imagen y lo añade a los recursos del documento.
    /// </summary>
    /// <param name="path">Ruta del archivo.</param>
    /// <returns>La imagen, con el tamaño de inserción; o <see langword="null"/> si no se puede usar (ya se ha avisado al usuario).</returns>
    public NodeImage? LoadImageFile(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        var extension = ImageFormats.Normalize(path);
        if (!ImageFormats.IsSupported(extension))
        {
            _dialogs.ShowError($"El formato de «{Path.GetFileName(path)}» no se admite. Use PNG, JPG, BMP, GIF o SVG.");
            return null;
        }

        var preferences = _media.Preferences.Current;
        byte[] content;
        try
        {
            var length = new FileInfo(path).Length;
            if (length > preferences.MaxImageBytes)
            {
                _dialogs.ShowError(
                    $"La imagen «{Path.GetFileName(path)}» ocupa {length / 1024.0 / 1024.0:0.##} MB y el límite es de {preferences.Normalized().MaxImageSizeMb:0.##} MB.\n\n" +
                    "Puede reducirla con otro programa o cambiar el límite en Herramientas > Opciones.");
                return null;
            }

            content = File.ReadAllBytes(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _dialogs.ShowError($"No se puede leer «{Path.GetFileName(path)}»: {e.Message}");
            return null;
        }

        return AddImageAsset(content, extension, preferences.ImageInsertSide, Path.GetFileName(path));
    }

    /// <summary>
    /// Añade una imagen a los recursos del documento con un nombre derivado de su contenido (dos
    /// imágenes iguales se guardan una sola vez).
    /// </summary>
    /// <param name="content">Contenido.</param>
    /// <param name="extension">Extensión.</param>
    /// <param name="insertSide">Lado mayor con el que se inserta.</param>
    /// <param name="displayName">Nombre para los mensajes de error.</param>
    /// <returns>La imagen, o <see langword="null"/> si no se puede leer (ya se ha avisado al usuario).</returns>
    public NodeImage? AddImageAsset(byte[] content, string extension, double insertSide, string displayName)
    {
        ArgumentNullException.ThrowIfNull(content);
        Size2D natural;
        try
        {
            natural = _media.Images.GetNaturalSize(content, extension);
        }
        catch (FormatException e)
        {
            _dialogs.ShowError($"No se puede leer la imagen «{displayName}».\n\n{e.Message}");
            return null;
        }

        if (!(natural.Width > 0 && natural.Height > 0 && double.IsFinite(natural.Width) && double.IsFinite(natural.Height)))
        {
            _dialogs.ShowError($"La imagen «{displayName}» no tiene un tamaño válido.");
            return null;
        }

        var name = ImageAssetName(content, extension);
        if (!_assets.ContainsKey(name))
        {
            _assets[name] = content;
            _mediaVersion++;
        }

        return NodeImage.Create(name, natural, insertSide);
    }

    /// <summary>Nombre del recurso de una imagen: <c>images/</c> y los primeros 16 caracteres de su SHA-256.</summary>
    /// <param name="content">Contenido.</param>
    /// <param name="extension">Extensión.</param>
    public static string ImageAssetName(byte[] content, string extension) =>
        $"{ImageAssetFolder}{Convert.ToHexStringLower(SHA256.HashData(content))[..16]}{ImageFormats.Normalize(extension)}";

    /// <summary>Pone una imagen en los nodos seleccionados (un paso de deshacer).</summary>
    /// <param name="image">Imagen.</param>
    /// <returns><see langword="true"/> si ha cambiado algo.</returns>
    public bool SetImageOnSelection(NodeImage image)
    {
        ArgumentNullException.ThrowIfNull(image);
        return ApplyNodeImage(_ => image, "Insertar imagen");
    }

    /// <summary>Inserta una imagen como hijo de un nodo (un paso de deshacer) y la selecciona.</summary>
    /// <param name="parentId">Nodo padre.</param>
    /// <param name="image">Imagen.</param>
    public void InsertImageAsChild(Guid parentId, NodeImage image)
    {
        ArgumentNullException.ThrowIfNull(image);
        InsertMediaChild(parentId, image, null);
    }

    /// <summary>Inserta una imagen libre centrada en un punto (un paso de deshacer) y la selecciona.</summary>
    /// <param name="center">Centro, en coordenadas del lienzo.</param>
    /// <param name="image">Imagen.</param>
    public void InsertFreeImage(Point2D center, NodeImage image)
    {
        ArgumentNullException.ThrowIfNull(image);
        InsertMediaFree(center, image, null);
    }

    /// <summary>
    /// Cambia el ancho de la imagen de un nodo manteniendo la proporción (al soltar el tirador de la imagen).
    /// </summary>
    /// <param name="nodeId">Nodo.</param>
    /// <param name="width">Ancho nuevo.</param>
    /// <returns><see langword="true"/> si ha cambiado.</returns>
    public bool ResizeImage(Guid nodeId, double width)
    {
        if (!Map.TryGetNode(nodeId, out var node) || node.Image is null || !double.IsFinite(width))
        {
            return false;
        }

        Func<NodeImage?, NodeImage?> change = i => i?.WithWidth(width);
        if (!SetNodeImageCommand.WouldChange(Map, [nodeId], change))
        {
            return false;
        }

        CancelEdit();
        Execute(new SetNodeImageCommand(Map, [nodeId], change, "Cambiar el tamaño de la imagen"));
        return true;
    }

    /// <summary>
    /// Cambia la imagen de los nodos seleccionados (un paso de deshacer). No hace nada si ninguno cambiaría.
    /// </summary>
    /// <param name="change">Imagen nueva de un nodo a partir de la actual.</param>
    /// <param name="description">Descripción para el menú Deshacer.</param>
    /// <returns><see langword="true"/> si ha cambiado algo.</returns>
    public bool ApplyNodeImage(Func<NodeImage?, NodeImage?> change, string description)
    {
        ArgumentNullException.ThrowIfNull(change);
        if (!SetNodeImageCommand.WouldChange(Map, _selection, change))
        {
            return false;
        }

        CancelEdit();
        Execute(new SetNodeImageCommand(Map, [.. _selection], change, description));
        return true;
    }

    /// <summary>
    /// Cambia el icono de los nodos seleccionados (un paso de deshacer). No hace nada si ninguno cambiaría.
    /// </summary>
    /// <param name="change">Icono nuevo de un nodo a partir del actual.</param>
    /// <param name="description">Descripción para el menú Deshacer.</param>
    /// <returns><see langword="true"/> si ha cambiado algo.</returns>
    public bool ApplyNodeIcon(Func<IconRef?, IconRef?> change, string description)
    {
        ArgumentNullException.ThrowIfNull(change);
        if (!SetNodeIconCommand.WouldChange(Map, _selection, change))
        {
            return false;
        }

        CancelEdit();
        Execute(new SetNodeIconCommand(Map, [.. _selection], change, description));
        return true;
    }

    /// <summary>
    /// Asocia un icono a los nodos seleccionados. Si ya tenían uno, se conservan su color, su tamaño y su posición.
    /// </summary>
    /// <param name="key">Clave del icono.</param>
    /// <returns><see langword="true"/> si ha cambiado algo.</returns>
    public bool AssociateIcon(string key)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        return ApplyNodeIcon(i => i is null ? new IconRef(key) : i with { Key = key }, "Asociar icono");
    }

    /// <summary>Inserta un icono como hijo del nodo principal de la selección (un paso de deshacer).</summary>
    /// <param name="key">Clave del icono.</param>
    /// <param name="size">Tamaño del icono.</param>
    /// <returns><see langword="true"/> si se ha insertado.</returns>
    public bool InsertIconAsChild(string key, double size = 48)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        if (PrimarySelectionId is not Guid parent)
        {
            return false;
        }

        InsertMediaChild(parent, null, new IconRef(key) { Size = size });
        return true;
    }

    /// <summary>Inserta un icono libre en el centro de la vista (un paso de deshacer).</summary>
    /// <param name="key">Clave del icono.</param>
    /// <param name="size">Tamaño del icono.</param>
    public void InsertFreeIcon(string key, double size = 48)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        InsertMediaFree(FreeInsertCenter(), null, new IconRef(key) { Size = size });
    }

    /// <summary>Inserta un archivo de imagen soltado en el lienzo: en un nodo, si se suelta sobre él, o libre.</summary>
    /// <param name="path">Ruta del archivo.</param>
    /// <param name="center">Punto donde se suelta, en coordenadas del lienzo.</param>
    /// <param name="targetNodeId">Nodo sobre el que se suelta, si hay.</param>
    public void DropImageFile(string path, Point2D center, Guid? targetNodeId)
    {
        if (LoadImageFile(path) is not { } image)
        {
            return;
        }

        if (targetNodeId is Guid target && Map.ContainsNode(target))
        {
            SelectOnly(target);
            SetImageOnSelection(image);
        }
        else
        {
            InsertFreeImage(center, image);
        }
    }

    /// <summary>
    /// Recursos que se guardan: las imágenes que usa el mapa, una copia de cada icono usado y los demás
    /// recursos que traía el archivo. Las imágenes que ya no usa ningún nodo (ni el historial) se descartan.
    /// </summary>
    internal IEnumerable<KeyValuePair<string, byte[]>> AssetsToSave()
    {
        var usedImages = Map.Nodes.Select(n => n.Image?.AssetName).Where(n => n is not null).ToHashSet(StringComparer.Ordinal);
        var usedIcons = Map.Nodes.Select(n => n.Icon?.Key).Where(k => k is not null).Select(k => k!).ToHashSet(StringComparer.Ordinal);
        var result = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        foreach (var (name, content) in _assets)
        {
            var unusedImage = name.StartsWith(ImageAssetFolder, StringComparison.Ordinal) && !usedImages.Contains(name);
            var icon = IconSvgFormat.KeyFromAssetName(name);
            var unusedIcon = icon is not null && !usedIcons.Contains(icon);
            if (!unusedImage && !unusedIcon)
            {
                result[name] = content.ToArray();
            }
        }

        foreach (var key in usedIcons)
        {
            if (IconSvgFormat.AssetName(key) is { } name && ResolveIcon(key) is { } icon)
            {
                result[name] = IconSvgFormat.Write(icon);
            }
        }

        return result;
    }

    private void InitializeMedia()
    {
        foreach (var (name, content) in _assets)
        {
            if (IconSvgFormat.KeyFromAssetName(name) is { } key && IconSvgFormat.Read(key, content.ToArray()) is { } icon)
            {
                _embeddedIcons[key] = icon;
            }
        }

        InsertImageInNodeCommand = new RelayCommand(
            () => { if (AskImage() is { } image) { SetImageOnSelection(image); } },
            () => _selection.Count > 0);
        InsertImageAsChildCommand = new RelayCommand(
            () => { if (PrimarySelectionId is Guid parent && AskImage() is { } image) { InsertImageAsChild(parent, image); } },
            () => PrimarySelectionId is not null);
        InsertFreeImageCommand = new RelayCommand(() =>
        {
            if (AskImage() is { } image)
            {
                InsertFreeImage(FreeInsertCenter(), image);
            }
        });
        ReplaceImageCommand = new RelayCommand(
            () =>
            {
                if (AskImage() is { } image)
                {
                    ApplyNodeImage(i => i?.WithAsset(image.AssetName, image.NaturalSize), "Cambiar la imagen");
                }
            },
            () => SelectionHasImage);
        RemoveImageCommand = new RelayCommand(() => RemoveMedia(image: true), () => SelectionHasImage);
        ResetImageSizeCommand = new RelayCommand(
            () => ApplyNodeImage(i => i?.WithNaturalSize(), "Tamaño original de la imagen"),
            () => SetNodeImageCommand.WouldChange(Map, _selection, i => i?.WithNaturalSize()));
        RemoveIconCommand = new RelayCommand(() => RemoveMedia(image: false), () => SelectionHasIcon);
    }

    /// <summary>
    /// Quita la imagen o el icono. Un nodo que se quedaría vacío (sin texto, imagen ni icono) recibe el
    /// texto de un nodo nuevo, en el mismo paso de deshacer.
    /// </summary>
    private void RemoveMedia(bool image)
    {
        var targets = SelectedNodes().Where(n => image ? n.Image is not null : n.Icon is not null).ToList();
        if (targets.Count == 0)
        {
            return;
        }

        CancelEdit();
        var description = image ? "Quitar la imagen" : "Quitar el icono";
        using var transaction = History.BeginTransaction(description);
        foreach (var node in targets.Where(n => string.IsNullOrWhiteSpace(n.Text) && (image ? n.Icon is null : n.Image is null)))
        {
            History.Execute(new SetNodeTextCommand(Map, node.Id, NewTextNodeText));
        }

        if (image)
        {
            History.Execute(new SetNodeImageCommand(Map, targets.Select(n => n.Id), _ => null, description));
        }
        else
        {
            History.Execute(new SetNodeIconCommand(Map, targets.Select(n => n.Id), _ => null, description));
        }

        if (HasAutomaticLayout)
        {
            Relayout(balance: false);
        }

        transaction.Commit();
    }

    private void InsertMediaChild(Guid parentId, NodeImage? image, IconRef? icon)
    {
        if (!Map.ContainsNode(parentId))
        {
            return;
        }

        CancelEdit();
        var typeId = Map.GetDefaultNodeTypeId(parentId, NodeKind.PlainText);
        var size = NewMediaNodeSize(typeId, image, icon);
        var position = NewNodePlacement.ForChild(Map, parentId, size, SizeOf, NewChildSide(parentId, null));
        var command = new AddChildNodeCommand(Map, parentId, string.Empty, position, null, NodeKind.PlainText) { Image = image, Icon = icon };
        using var transaction = History.BeginTransaction(command.Description);
        ExpandIfCollapsed(parentId);
        Execute(command);
        Relayout(balance: false);
        transaction.Commit();
        SelectOnly(command.CreatedNode!.Id);
        BringIntoViewRequested?.Invoke(this, command.CreatedNode.Id);
    }

    private void InsertMediaFree(Point2D center, NodeImage? image, IconRef? icon)
    {
        CancelEdit();
        CancelReparentPick();
        SetEnteredGroup(null);
        var size = NewMediaNodeSize(MindMap.GetDefaultFloatingNodeTypeId(NodeKind.PlainText), image, icon);
        var position = new Point2D(center.X - (size.Width / 2), center.Y - (size.Height / 2));
        var command = new AddFloatingNodeCommand(Map, string.Empty, position) { Image = image, Icon = icon };
        Execute(command);
        SelectOnly(command.CreatedNode!.Id);
        BringIntoViewRequested?.Invoke(this, command.CreatedNode.Id);
    }

    private Size2D NewMediaNodeSize(string nodeTypeId, NodeImage? image, IconRef? icon)
    {
        try
        {
            return _measurer.SizeOfNewNode(Map, string.Empty, nodeTypeId, image, icon);
        }
        catch (KeyNotFoundException)
        {
            return image?.Size ?? new Size2D(icon?.ClampedSize ?? 40, icon?.ClampedSize ?? 40);
        }
    }

    private Point2D FreeInsertCenter()
    {
        if (ViewCenter is Point2D view)
        {
            return view;
        }

        var root = Map.Root;
        var size = SizeOf(root);
        return new Point2D(root.Position.X + size.Width + FreeOffset + 120, root.Position.Y + (size.Height / 2));
    }

    private NodeImage? AskImage()
    {
        var path = _dialogs.AskImagePath();
        return path is null ? null : LoadImageFile(path);
    }

    private IEnumerable<Node> SelectedNodes()
    {
        foreach (var id in _selection)
        {
            if (Map.TryGetNode(id, out var node))
            {
                yield return node;
            }
        }
    }
}
