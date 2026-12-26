using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using SGMM.App.Icons;
using SGMM.App.Services;
using SGMM.App.ViewModels;
using SGMM.Core.Geometry;

namespace SGMM.App.Views;

/// <summary>
/// Imágenes e iconos en el lienzo: caché de las imágenes del documento, tirador para redimensionar la
/// imagen del nodo seleccionado (manteniendo la proporción) y archivos de imagen soltados en el lienzo.
/// </summary>
public sealed partial class MapCanvas
{
    /// <summary>Lado del tirador de la imagen, en píxeles de pantalla.</summary>
    private const double ImageHandleSize = 9;

    private readonly DrawingVisual _imageHandleVisual = new();
    private readonly Dictionary<string, ImageSource?> _imageCache = new(StringComparer.Ordinal);
    private MediaSource? _mediaSource;
    private Guid _imageResizeNodeId;
    private Rect _imageResizeStart;
    private double _imageResizeWidth;

    /// <summary>Fuente de imágenes e iconos del documento que se muestra.</summary>
    private INodeMediaSource? Media => Document is null ? null : _mediaSource ??= new MediaSource(this);

    /// <inheritdoc />
    protected override void OnDragOver(DragEventArgs e)
    {
        base.OnDragOver(e);
        e.Effects = ImageFileOf(e) is not null && Document is not null ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnDrop(DragEventArgs e)
    {
        base.OnDrop(e);
        if (Document is not { } document || ImageFileOf(e) is not { } path)
        {
            return;
        }

        var world = ScreenToWorld(e.GetPosition(this));
        document.DropImageFile(path, new Point2D(world.X, world.Y), HitTestNode(world));
        e.Handled = true;
    }

    private static string? ImageFileOf(DragEventArgs e) =>
        e.Data.GetData(DataFormats.FileDrop) is string[] { Length: 1 } files && ImageFormats.IsSupported(Path.GetExtension(files[0])) ? files[0] : null;

    /// <summary>Vacía la caché de imágenes (al cambiar de documento).</summary>
    private void ResetMedia(DocumentViewModel? oldDocument, DocumentViewModel? newDocument)
    {
        if (oldDocument is not null)
        {
            oldDocument.Icons.IconsChanged -= OnIconsChanged;
        }

        if (newDocument is not null)
        {
            newDocument.Icons.IconsChanged += OnIconsChanged;
        }

        _imageCache.Clear();
        _mediaSource = null;
        AllowDrop = true;
    }

    private void OnIconsChanged(object? sender, EventArgs e) => Dispatcher.BeginInvoke(Sync);

    /// <summary>Nodo cuya imagen lleva tirador: el único nodo seleccionado, si tiene imagen.</summary>
    private NodeVisual? ImageHandleTarget()
    {
        if (Document is not { SelectionCount: 1 } document || document.PrimarySelectionId is not Guid id
            || !_visuals.TryGetValue(id, out var visual) || visual.ImageBounds is null)
        {
            return null;
        }

        return visual;
    }

    private Rect ImageHandleRect(Rect image)
    {
        var side = ImageHandleSize / _scale;
        return new Rect(image.Right - (side / 2), image.Bottom - (side / 2), side, side);
    }

    /// <summary>Dibuja el tirador de la imagen del nodo seleccionado (tamaño fijo en pantalla).</summary>
    private void DrawImageHandle()
    {
        using var dc = _imageHandleVisual.RenderOpen();
        if (_gesture != Gesture.None || ImageHandleTarget() is not { ImageBounds: Rect image })
        {
            return;
        }

        var pen = new Pen(NodeAppearance.RubberBandPen.Brush, 1 / _scale);
        pen.Freeze();
        dc.DrawRectangle(null, new Pen(NodeAppearance.RubberBandPen.Brush, 1 / _scale) { DashStyle = DashStyles.Dash }, image);
        dc.DrawRectangle(Brushes.White, pen, ImageHandleRect(image));
    }

    /// <summary>Si el punto está sobre el tirador de la imagen; da el nodo y el rectángulo de la imagen.</summary>
    private bool HitTestImageHandle(Point world, out Guid nodeId, out Rect image)
    {
        nodeId = Guid.Empty;
        image = Rect.Empty;
        if (ImageHandleTarget() is not { ImageBounds: Rect bounds } visual)
        {
            return false;
        }

        var handle = ImageHandleRect(bounds);
        handle.Inflate(2 / _scale, 2 / _scale);
        if (!handle.Contains(world))
        {
            return false;
        }

        nodeId = visual.NodeId;
        image = bounds;
        return true;
    }

    private void BeginImageResize(Guid nodeId, Rect image, Point screen)
    {
        _imageResizeNodeId = nodeId;
        _imageResizeStart = image;
        _imageResizeWidth = image.Width;
        StartGesture(Gesture.ImageResize, screen);
        DrawImageHandle();
        UpdateImageResize(screen);
    }

    /// <summary>
    /// Ancho nuevo según el puntero: el mayor de los dos lados que pide el puntero, con la proporción
    /// de la imagen; la esquina superior izquierda queda fija en la vista previa.
    /// </summary>
    private void UpdateImageResize(Point screen)
    {
        var world = ScreenToWorld(screen);
        var ratio = _imageResizeStart.Width / _imageResizeStart.Height;
        var width = Math.Max(world.X - _imageResizeStart.Left, (world.Y - _imageResizeStart.Top) * ratio);
        _imageResizeWidth = Math.Clamp(width, SGMM.Core.Model.NodeImage.MinSide, SGMM.Core.Model.NodeImage.MaxSide);
        using var dc = _previewVisual.RenderOpen();
        var pen = new Pen(NodeAppearance.RubberBandPen.Brush, 1.5 / _scale);
        dc.DrawRectangle(NodeAppearance.RubberBandFill, pen, new Rect(_imageResizeStart.Left, _imageResizeStart.Top, _imageResizeWidth, _imageResizeWidth / ratio));
    }

    private void EndImageResize()
    {
        var nodeId = _imageResizeNodeId;
        var width = _imageResizeWidth;
        EndGesture();
        Document?.ResizeImage(nodeId, width);
        DrawImageHandle();
    }

    /// <summary>Imágenes del documento (leídas una vez) e iconos del catálogo o del archivo.</summary>
    private sealed class MediaSource(MapCanvas canvas) : INodeMediaSource
    {
        public int Version => canvas.Document?.MediaVersion ?? 0;

        public ImageSource? GetImage(string assetName)
        {
            if (canvas._imageCache.TryGetValue(assetName, out var cached))
            {
                return cached;
            }

            ImageSource? image = null;
            if (canvas.Document?.TryGetAsset(assetName, out var content) == true)
            {
                try
                {
                    image = ImageDecoder.Decode(content.ToArray(), Path.GetExtension(assetName));
                }
                catch (FormatException)
                {
                    // Imagen dañada: se dibuja un hueco en su lugar.
                }
            }

            canvas._imageCache[assetName] = image;
            return image;
        }

        public IconDefinition? GetIcon(string key) => canvas.Document?.ResolveIcon(key);
    }
}
