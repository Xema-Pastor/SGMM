using SGMM.App.Mvvm;
using SGMM.App.Services;
using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.App.ViewModels;

/// <summary>
/// Secciones «Imagen» e «Icono» del panel Propiedades: tamaño de la imagen y color, tamaño y posición del
/// icono de los nodos seleccionados. Cada cambio es un paso de deshacer a través de <see cref="DocumentViewModel"/>.
/// </summary>
public sealed class SelectionMediaViewModel : ObservableObject, IDisposable
{
    private readonly DocumentViewModel _document;
    private bool _refreshing;
    private double _imageWidth;
    private double _iconSize;
    private IconPlacement _iconPlacement;
    private bool _iconUsesTextColor;

    /// <summary>Crea las secciones para un documento.</summary>
    /// <param name="document">Documento abierto.</param>
    /// <param name="dialogs">Diálogos (selector de colores).</param>
    public SelectionMediaViewModel(DocumentViewModel document, IDialogService dialogs)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(dialogs);
        _document = document;
        IconColor = new ColorPropertyViewModel("Color del icono", ColorRgba.Black, dialogs);
        IconColor.Changed += (_, _) =>
        {
            if (!_refreshing)
            {
                SetIcon(i => i with { Color = IconColor.Color }, "Cambiar el color del icono");
            }
        };
        _document.SelectionChanged += OnDocumentChanged;
        _document.MapChanged += OnDocumentChanged;
        Refresh();
    }

    /// <summary>Posiciones del icono respecto al texto.</summary>
    public static IReadOnlyList<Option<IconPlacement>> Placements { get; } =
    [
        new(IconPlacement.Left, "A la izquierda"),
        new(IconPlacement.Right, "A la derecha"),
        new(IconPlacement.Top, "Encima"),
        new(IconPlacement.Bottom, "Debajo"),
    ];

    /// <summary>Si algún nodo seleccionado tiene imagen.</summary>
    public bool HasImage => ReferenceImage() is not null;

    /// <summary>Si algún nodo seleccionado tiene icono.</summary>
    public bool HasIcon => ReferenceIcon() is not null;

    /// <summary>Ancho de la imagen (el alto sigue la proporción).</summary>
    public double ImageWidth
    {
        get => _imageWidth;
        set
        {
            if (SetProperty(ref _imageWidth, value) && !_refreshing && double.IsFinite(value) && value > 0)
            {
                if (!_document.ApplyNodeImage(i => i?.WithWidth(value), "Cambiar el tamaño de la imagen"))
                {
                    Refresh();
                }
            }
        }
    }

    /// <summary>Tamaño y tamaño natural de la imagen.</summary>
    public string ImageSizeText => ReferenceImage() is { } image
        ? $"{Math.Round(image.Size.Width)} × {Math.Round(image.Size.Height)} (original: {Math.Round(image.NaturalSize.Width)} × {Math.Round(image.NaturalSize.Height)})"
        : string.Empty;

    /// <summary>Nombre del icono.</summary>
    public string IconName => ReferenceIcon() is { } icon ? $"{icon.Name.Replace('-', ' ')} ({icon.Library})" : string.Empty;

    /// <summary>Tamaño del icono.</summary>
    public double IconSize
    {
        get => _iconSize;
        set
        {
            var clamped = double.IsFinite(value) ? Math.Clamp(value, IconRef.MinSize, IconRef.MaxSize) : IconRef.DefaultSize;
            if (SetProperty(ref _iconSize, clamped) && !_refreshing)
            {
                SetIcon(i => i with { Size = clamped }, "Cambiar el tamaño del icono");
            }
        }
    }

    /// <summary>Posición del icono respecto al texto.</summary>
    public IconPlacement IconPlacement
    {
        get => _iconPlacement;
        set
        {
            if (SetProperty(ref _iconPlacement, value) && !_refreshing)
            {
                SetIcon(i => i with { Placement = value }, "Cambiar la posición del icono");
            }
        }
    }

    /// <summary>Si el icono usa el color del texto del nodo.</summary>
    public bool IconUsesTextColor
    {
        get => _iconUsesTextColor;
        set
        {
            if (SetProperty(ref _iconUsesTextColor, value) && !_refreshing)
            {
                SetIcon(i => i with { Color = value ? null : IconColor.Color }, value ? "Usar el color del texto en el icono" : "Cambiar el color del icono");
            }
        }
    }

    /// <summary>Color propio del icono.</summary>
    public ColorPropertyViewModel IconColor { get; }

    /// <summary>Cambia el archivo de la imagen.</summary>
    public RelayCommand ReplaceImageCommand => _document.ReplaceImageCommand;

    /// <summary>Quita la imagen.</summary>
    public RelayCommand RemoveImageCommand => _document.RemoveImageCommand;

    /// <summary>Devuelve la imagen a su tamaño original.</summary>
    public RelayCommand ResetImageSizeCommand => _document.ResetImageSizeCommand;

    /// <summary>Quita el icono.</summary>
    public RelayCommand RemoveIconCommand => _document.RemoveIconCommand;

    /// <summary>Deja de seguir los cambios del documento.</summary>
    public void Dispose()
    {
        _document.SelectionChanged -= OnDocumentChanged;
        _document.MapChanged -= OnDocumentChanged;
    }

    private void SetIcon(Func<IconRef, IconRef> change, string description)
    {
        if (!_document.ApplyNodeIcon(i => i is null ? null : change(i), description))
        {
            Refresh();
        }
    }

    private void OnDocumentChanged(object? sender, EventArgs e) => Refresh();

    private void Refresh()
    {
        _refreshing = true;
        try
        {
            if (ReferenceImage() is { } image)
            {
                ImageWidth = Math.Round(image.Size.Width, 1);
            }

            if (ReferenceIcon() is { } icon)
            {
                IconSize = icon.ClampedSize;
                IconPlacement = icon.Placement;
                IconUsesTextColor = icon.Color is null;
                IconColor.Color = icon.Color ?? (ReferenceNode(n => n.Icon is not null) is { } node ? _document.Map.GetEffectiveStyle(node.Id).TextColor : ColorRgba.Black);
            }
        }
        finally
        {
            _refreshing = false;
        }

        OnPropertyChanged(nameof(HasImage));
        OnPropertyChanged(nameof(HasIcon));
        OnPropertyChanged(nameof(ImageSizeText));
        OnPropertyChanged(nameof(IconName));
    }

    private NodeImage? ReferenceImage() => ReferenceNode(n => n.Image is not null)?.Image;

    private IconRef? ReferenceIcon() => ReferenceNode(n => n.Icon is not null)?.Icon;

    /// <summary>El nodo principal de la selección si cumple la condición; si no, el primero que la cumpla.</summary>
    private Node? ReferenceNode(Func<Node, bool> predicate)
    {
        var map = _document.Map;
        if (_document.PrimarySelectionId is Guid primary && map.TryGetNode(primary, out var node) && predicate(node))
        {
            return node;
        }

        foreach (var id in _document.SelectedIds)
        {
            if (map.TryGetNode(id, out var selected) && predicate(selected))
            {
                return selected;
            }
        }

        return null;
    }
}
