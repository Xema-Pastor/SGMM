using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using SGMM.App.ViewModels;
using SGMM.Core.Commands;
using SGMM.Core.Model;

namespace SGMM.App.Views;

/// <summary>
/// Lienzo infinito del mapa: dibuja nodos y conectores con elementos visuales ligeros y traduce
/// los gestos del ratón y del teclado en llamadas a <see cref="DocumentViewModel"/>.
/// </summary>
/// <remarks>
/// <para>
/// Los nodos se dibujan en coordenadas del lienzo, cada uno en su <see cref="NodeVisual"/>. El
/// desplazamiento y el zoom son una única transformación del conjunto, así que no obligan a volver a
/// dibujar nada. Al arrastrar nodos solo cambia una traslación compartida y se redibujan los conectores.
/// </para>
/// <para>
/// Gestos: botón central o Espacio + arrastrar para desplazarse; Ctrl + rueda para el zoom centrado en
/// el puntero; rueda y Mayús + rueda para desplazarse en vertical y en horizontal; clic, Ctrl + clic y
/// rectángulo para seleccionar; arrastrar para mover nodos con sus descendientes; doble clic o F2 para
/// editar el texto; Tab para crear un hijo y Enter para crear un hermano.
/// </para>
/// </remarks>
public sealed class MapCanvas : FrameworkElement
{
    /// <summary>Documento que se muestra.</summary>
    public static readonly DependencyProperty DocumentProperty = DependencyProperty.Register(
        nameof(Document), typeof(DocumentViewModel), typeof(MapCanvas),
        new PropertyMetadata(null, (d, e) => ((MapCanvas)d).OnDocumentChanged((DocumentViewModel?)e.OldValue, (DocumentViewModel?)e.NewValue)));

    /// <summary>Zoom (1 = 100 %). Se enlaza en los dos sentidos por defecto.</summary>
    public static readonly DependencyProperty ZoomProperty = DependencyProperty.Register(
        nameof(Zoom), typeof(double), typeof(MapCanvas),
        new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, (d, e) => ((MapCanvas)d).OnZoomChanged((double)e.NewValue)));

    private const double FitMargin = 40;
    private const double WheelPanFactor = 0.6;
    private const double WheelZoomBase = 1.1;

    private readonly VisualCollection _children;
    private readonly ContainerVisual _world = new();
    private readonly MatrixTransform _worldTransform = new();
    private readonly DrawingVisual _connectorsVisual = new();
    private readonly ContainerVisual _nodesLayer = new();
    private readonly DrawingVisual _overlay = new();
    private readonly TextBox _editor;
    private readonly ScaleTransform _editorScale = new();
    private readonly TranslateTransform _dragTransform = new();
    private readonly Dictionary<Guid, NodeVisual> _visuals = [];

    private double _scale = 1;
    private Vector _offset;
    private bool _updatingZoom;
    private bool _fitPending = true;
    private bool _spaceDown;

    private Gesture _gesture;
    private Point _gestureStart;
    private Point _lastPoint;
    private Guid _pressedNodeId;
    private bool _pressedWasSelected;
    private bool _additiveRubberBand;
    private List<Guid> _dragIds = [];
    private HashSet<Guid> _dragSet = [];
    private Vector _dragDelta;

    /// <summary>Crea el lienzo.</summary>
    public MapCanvas()
    {
        _world.Transform = _worldTransform;
        _world.Children.Add(_connectorsVisual);
        _world.Children.Add(_nodesLayer);

        _editor = new TextBox
        {
            Visibility = Visibility.Collapsed,
            AcceptsReturn = true,
            AcceptsTab = false,
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            BorderThickness = new Thickness(1.5),
            BorderBrush = NodeAppearance.SelectionPen.Brush,
            Padding = new Thickness(4, 3, 4, 3),
            LayoutTransform = _editorScale,
        };
        _editor.PreviewKeyDown += OnEditorPreviewKeyDown;
        _editor.LostKeyboardFocus += OnEditorLostKeyboardFocus;

        _children = new VisualCollection(this) { _world, _overlay, _editor };
        AddLogicalChild(_editor);

        Focusable = true;
        FocusVisualStyle = null;
        ClipToBounds = true;
        UpdateWorldTransform();
    }

    private enum Gesture
    {
        None,
        Pan,
        NodePending,
        NodeDrag,
        RubberBand,
    }

    /// <summary>Documento que se muestra.</summary>
    public DocumentViewModel? Document
    {
        get => (DocumentViewModel?)GetValue(DocumentProperty);
        set => SetValue(DocumentProperty, value);
    }

    /// <summary>Zoom (1 = 100 %).</summary>
    public double Zoom
    {
        get => (double)GetValue(ZoomProperty);
        set => SetValue(ZoomProperty, value);
    }

    /// <inheritdoc />
    protected override int VisualChildrenCount => _children.Count;

    /// <inheritdoc />
    protected override System.Collections.IEnumerator LogicalChildren => new[] { _editor }.GetEnumerator();

    /// <summary>Ajusta el zoom y el desplazamiento para ver todo el mapa (sin pasar del 100 %).</summary>
    public void FitToWindow()
    {
        if (ActualWidth <= 0 || ActualHeight <= 0)
        {
            _fitPending = true;
            InvalidateArrange();
            return;
        }

        _fitPending = false;
        if (_visuals.Count == 0)
        {
            return;
        }

        var bounds = Rect.Empty;
        foreach (var visual in _visuals.Values)
        {
            bounds.Union(visual.Bounds);
        }

        var scale = Math.Min(
            (ActualWidth - (2 * FitMargin)) / Math.Max(1, bounds.Width),
            (ActualHeight - (2 * FitMargin)) / Math.Max(1, bounds.Height));
        _scale = Math.Clamp(scale, MainViewModel.MinZoom, 1.0);
        var center = new Point(bounds.Left + (bounds.Width / 2), bounds.Top + (bounds.Height / 2));
        _offset = new Vector((ActualWidth / 2) - (center.X * _scale), (ActualHeight / 2) - (center.Y * _scale));
        UpdateWorldTransform();
        PublishZoom();
    }

    /// <inheritdoc />
    protected override Visual GetVisualChild(int index) => _children[index];

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        _editor.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return new Size(
            double.IsInfinity(availableSize.Width) ? 0 : availableSize.Width,
            double.IsInfinity(availableSize.Height) ? 0 : availableSize.Height);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (_editor.Visibility == Visibility.Visible && Document?.EditingNodeId is Guid id && _visuals.TryGetValue(id, out var visual))
        {
            var bounds = visual.Bounds;
            var desired = _editor.DesiredSize;
            var centerX = ((bounds.Left + (bounds.Width / 2)) * _scale) + _offset.X;
            var top = (bounds.Top * _scale) + _offset.Y - (2 * _scale);
            _editor.Arrange(new Rect(new Point(centerX - (desired.Width / 2), top), desired));
        }
        else
        {
            _editor.Arrange(new Rect(0, 0, 0, 0));
        }

        if (_fitPending && finalSize.Width > 0 && finalSize.Height > 0)
        {
            // Se ajusta después de esta pasada de disposición, cuando ya se conoce el tamaño real.
            Dispatcher.BeginInvoke(FitToWindow, DispatcherPriority.Loaded);
            _fitPending = false;
        }

        return finalSize;
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext drawingContext)
    {
        drawingContext.DrawRectangle(NodeAppearance.CanvasBackground, null, new Rect(RenderSize));
    }

    /// <inheritdoc />
    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        InvalidateVisual();
    }

    /// <inheritdoc />
    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        Sync();
    }

    // ───────────────────────────── Ratón ─────────────────────────────

    /// <inheritdoc />
    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        base.OnMouseDown(e);
        if (ReferenceEquals(e.Source, _editor))
        {
            // Pulsación dentro del cuadro de edición: la gestiona el propio cuadro.
            return;
        }

        Focus();
        if (_gesture != Gesture.None || Document is not { } document)
        {
            return;
        }

        var point = e.GetPosition(this);
        if (e.ChangedButton == MouseButton.Middle || (e.ChangedButton == MouseButton.Left && _spaceDown))
        {
            StartGesture(Gesture.Pan, point);
            e.Handled = true;
            return;
        }

        if (e.ChangedButton != MouseButton.Left)
        {
            return;
        }

        var ctrl = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
        if (HitTestNode(ScreenToWorld(point)) is Guid nodeId)
        {
            if (e.ClickCount == 2)
            {
                document.BeginEdit(nodeId);
                e.Handled = true;
                return;
            }

            _pressedWasSelected = document.IsSelected(nodeId);
            if (ctrl)
            {
                document.ToggleSelection(nodeId);
            }
            else if (!_pressedWasSelected)
            {
                document.SelectOnly(nodeId);
            }

            if (document.IsSelected(nodeId))
            {
                _pressedNodeId = nodeId;
                StartGesture(Gesture.NodePending, point);
            }
        }
        else
        {
            if (!ctrl)
            {
                document.ClearSelection();
            }

            _additiveRubberBand = ctrl;
            StartGesture(Gesture.RubberBand, point);
        }

        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var point = e.GetPosition(this);
        switch (_gesture)
        {
            case Gesture.Pan:
                _offset += point - _lastPoint;
                UpdateWorldTransform();
                break;

            case Gesture.NodePending:
                var moved = point - _gestureStart;
                if (Math.Abs(moved.X) >= SystemParameters.MinimumHorizontalDragDistance
                    || Math.Abs(moved.Y) >= SystemParameters.MinimumVerticalDragDistance)
                {
                    BeginNodeDrag();
                    UpdateNodeDrag(point);
                }

                break;

            case Gesture.NodeDrag:
                UpdateNodeDrag(point);
                break;

            case Gesture.RubberBand:
                DrawRubberBand(new Rect(_gestureStart, point));
                break;
        }

        _lastPoint = point;
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseButtonEventArgs e)
    {
        base.OnMouseUp(e);
        var document = Document;
        if (_gesture == Gesture.None || document is null)
        {
            return;
        }

        var point = e.GetPosition(this);
        switch (_gesture)
        {
            case Gesture.Pan when e.ChangedButton is MouseButton.Middle or MouseButton.Left:
                EndGesture();
                break;

            case Gesture.NodePending when e.ChangedButton == MouseButton.Left:
                // Clic sin arrastrar sobre un nodo de una selección múltiple: se queda solo ese.
                var reduce = _pressedWasSelected && !Keyboard.Modifiers.HasFlag(ModifierKeys.Control) && document.SelectionCount > 1;
                EndGesture();
                if (reduce)
                {
                    document.SelectOnly(_pressedNodeId);
                }

                break;

            case Gesture.NodeDrag when e.ChangedButton == MouseButton.Left:
                var delta = _dragDelta;
                var ids = _dragIds;
                EndGesture();
                ClearDragPreview();
                document.MoveNodes(ids, delta.X, delta.Y);
                break;

            case Gesture.RubberBand when e.ChangedButton == MouseButton.Left:
                var area = ScreenRectToWorld(new Rect(_gestureStart, point));
                var additive = _additiveRubberBand;
                EndGesture();
                ClearOverlay();
                document.SetSelection(_visuals.Values.Where(v => v.Bounds.IntersectsWith(area)).Select(v => v.NodeId), additive);
                break;
        }

        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        CancelGesture();
    }

    /// <inheritdoc />
    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);
        var modifiers = Keyboard.Modifiers;
        if (modifiers.HasFlag(ModifierKeys.Control))
        {
            SetScale(_scale * Math.Pow(WheelZoomBase, e.Delta / 120.0), e.GetPosition(this));
        }
        else if (modifiers.HasFlag(ModifierKeys.Shift))
        {
            _offset.X += e.Delta * WheelPanFactor;
            UpdateWorldTransform();
        }
        else
        {
            _offset.Y += e.Delta * WheelPanFactor;
            UpdateWorldTransform();
        }

        e.Handled = true;
    }

    // ───────────────────────────── Teclado ─────────────────────────────

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || _editor.IsKeyboardFocusWithin || Document is not { } document)
        {
            return;
        }

        var noModifiers = Keyboard.Modifiers == ModifierKeys.None;
        switch (e.Key)
        {
            case Key.Space:
                if (!e.IsRepeat)
                {
                    _spaceDown = true;
                    UpdateCursor();
                }

                e.Handled = true;
                break;

            case Key.Tab when noModifiers:
                Execute(document.AddChildCommand);
                e.Handled = true;
                break;

            case Key.Enter when noModifiers:
                Execute(document.AddSiblingCommand);
                e.Handled = true;
                break;

            case Key.F2 when noModifiers:
                Execute(document.EditTextCommand);
                e.Handled = true;
                break;

            case Key.Escape:
                if (_gesture != Gesture.None)
                {
                    CancelGesture();
                }
                else
                {
                    document.ClearSelection();
                }

                e.Handled = true;
                break;
        }
    }

    /// <inheritdoc />
    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (e.Key == Key.Space)
        {
            _spaceDown = false;
            UpdateCursor();
            e.Handled = true;
        }
    }

    /// <inheritdoc />
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        if (!IsKeyboardFocusWithin)
        {
            _spaceDown = false;
            UpdateCursor();
        }
    }

    // ───────────────────────────── Documento ─────────────────────────────

    private void OnDocumentChanged(DocumentViewModel? oldDocument, DocumentViewModel? newDocument)
    {
        if (oldDocument is not null)
        {
            oldDocument.MapChanged -= OnMapChanged;
            oldDocument.SelectionChanged -= OnMapChanged;
            oldDocument.PropertyChanged -= OnDocumentPropertyChanged;
        }

        CancelGesture();
        _nodesLayer.Children.Clear();
        _visuals.Clear();

        if (newDocument is not null)
        {
            newDocument.MapChanged += OnMapChanged;
            newDocument.SelectionChanged += OnMapChanged;
            newDocument.PropertyChanged += OnDocumentPropertyChanged;
        }

        Sync();
        UpdateEditor();
        FitToWindow();
    }

    private void OnMapChanged(object? sender, EventArgs e) => Sync();

    private void OnDocumentPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DocumentViewModel.EditingNodeId))
        {
            UpdateEditor();
        }
    }

    /// <summary>Pone los elementos visuales al día con el mapa: solo redibuja los nodos que han cambiado.</summary>
    private void Sync()
    {
        if (Document is not { } document)
        {
            _nodesLayer.Children.Clear();
            _visuals.Clear();
            RedrawConnectors();
            return;
        }

        var map = document.Map;
        var pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;

        if (_visuals.Count > map.Nodes.Count || _visuals.Keys.Any(id => !map.ContainsNode(id)))
        {
            foreach (var id in _visuals.Keys.Where(id => !map.ContainsNode(id)).ToList())
            {
                _nodesLayer.Children.Remove(_visuals[id]);
                _visuals.Remove(id);
            }
        }

        foreach (var node in map.Nodes)
        {
            if (!_visuals.TryGetValue(node.Id, out var visual))
            {
                visual = new NodeVisual(node.Id);
                _visuals.Add(node.Id, visual);
                _nodesLayer.Children.Add(visual);
            }

            visual.Update(node, document.IsSelected(node.Id), pixelsPerDip);
        }

        RedrawConnectors();
        if (_editor.Visibility == Visibility.Visible)
        {
            InvalidateArrange();
        }
    }

    private void RedrawConnectors()
    {
        using var dc = _connectorsVisual.RenderOpen();
        if (Document is not { } document)
        {
            return;
        }

        var branches = new StreamGeometry();
        var free = new StreamGeometry();
        using (var branchContext = branches.Open())
        using (var freeContext = free.Open())
        {
            foreach (var connector in document.Map.Connectors)
            {
                if (!TryGetDisplayedBounds(connector.SourceId, out var source) || !TryGetDisplayedBounds(connector.TargetId, out var target))
                {
                    continue;
                }

                if (connector.IsHierarchical)
                {
                    AddBranch(branchContext, source, target);
                }
                else
                {
                    freeContext.BeginFigure(Center(source), isFilled: false, isClosed: false);
                    freeContext.LineTo(Center(target), isStroked: true, isSmoothJoin: false);
                }
            }
        }

        branches.Freeze();
        free.Freeze();
        dc.DrawGeometry(null, NodeAppearance.BranchPen, branches);
        dc.DrawGeometry(null, NodeAppearance.FreeConnectorPen, free);
    }

    private static void AddBranch(StreamGeometryContext context, Rect parent, Rect child)
    {
        // Curva horizontal desde el borde del padre que mira al hijo hasta el borde del hijo que mira al padre.
        var toRight = Center(child).X >= Center(parent).X;
        var start = new Point(toRight ? parent.Right : parent.Left, Center(parent).Y);
        var end = new Point(toRight ? child.Left : child.Right, Center(child).Y);
        var midX = (start.X + end.X) / 2;
        context.BeginFigure(start, isFilled: false, isClosed: false);
        context.BezierTo(new Point(midX, start.Y), new Point(midX, end.Y), end, isStroked: true, isSmoothJoin: true);
    }

    private static Point Center(Rect rect) => new(rect.Left + (rect.Width / 2), rect.Top + (rect.Height / 2));

    private bool TryGetDisplayedBounds(Guid nodeId, out Rect bounds)
    {
        if (!_visuals.TryGetValue(nodeId, out var visual))
        {
            bounds = Rect.Empty;
            return false;
        }

        bounds = visual.Bounds;
        if (_gesture == Gesture.NodeDrag && _dragSet.Contains(nodeId))
        {
            bounds.Offset(_dragDelta);
        }

        return true;
    }

    private Guid? HitTestNode(Point worldPoint)
    {
        // Del último dibujado (el de encima) al primero.
        var tolerance = 2 / _scale;
        for (var i = _nodesLayer.Children.Count - 1; i >= 0; i--)
        {
            var visual = (NodeVisual)_nodesLayer.Children[i];
            var bounds = visual.Bounds;
            bounds.Inflate(tolerance, tolerance);
            if (bounds.Contains(worldPoint))
            {
                return visual.NodeId;
            }
        }

        return null;
    }

    // ───────────────────────────── Gestos ─────────────────────────────

    private void StartGesture(Gesture gesture, Point point)
    {
        _gesture = gesture;
        _gestureStart = point;
        _lastPoint = point;
        CaptureMouse();
        UpdateCursor();
    }

    private void EndGesture()
    {
        _gesture = Gesture.None;
        if (IsMouseCaptured)
        {
            ReleaseMouseCapture();
        }

        UpdateCursor();
    }

    private void CancelGesture()
    {
        if (_gesture == Gesture.None)
        {
            return;
        }

        var wasDragging = _gesture == Gesture.NodeDrag;
        EndGesture();
        ClearOverlay();
        if (wasDragging)
        {
            ClearDragPreview();
        }
    }

    private void BeginNodeDrag()
    {
        var document = Document!;
        _dragIds = [.. document.SelectedIds];
        _dragSet = [.. MoveNodesCommand.CollectWithDescendants(document.Map, _dragIds)];
        _dragDelta = default;
        _dragTransform.X = 0;
        _dragTransform.Y = 0;
        foreach (var id in _dragSet)
        {
            if (_visuals.TryGetValue(id, out var visual))
            {
                visual.Transform = _dragTransform;
            }
        }

        _gesture = Gesture.NodeDrag;
        UpdateCursor();
    }

    private void UpdateNodeDrag(Point point)
    {
        _dragDelta = (point - _gestureStart) / _scale;
        _dragTransform.X = _dragDelta.X;
        _dragTransform.Y = _dragDelta.Y;
        RedrawConnectors();
    }

    private void ClearDragPreview()
    {
        foreach (var id in _dragSet)
        {
            if (_visuals.TryGetValue(id, out var visual))
            {
                visual.Transform = null;
            }
        }

        _dragSet = [];
        _dragDelta = default;
        RedrawConnectors();
    }

    private void DrawRubberBand(Rect rect)
    {
        using var dc = _overlay.RenderOpen();
        dc.DrawRectangle(NodeAppearance.RubberBandFill, NodeAppearance.RubberBandPen, rect);
    }

    private void ClearOverlay()
    {
        using var dc = _overlay.RenderOpen();
    }

    private void UpdateCursor()
    {
        Cursor = _gesture switch
        {
            Gesture.Pan => Cursors.ScrollAll,
            Gesture.NodeDrag => Cursors.SizeAll,
            _ when _spaceDown => Cursors.Hand,
            _ => null,
        };
    }

    private static void Execute(ICommand command)
    {
        if (command.CanExecute(null))
        {
            command.Execute(null);
        }
    }

    // ───────────────────────────── Vista ─────────────────────────────

    private Point ScreenToWorld(Point point) => new((point.X - _offset.X) / _scale, (point.Y - _offset.Y) / _scale);

    private Rect ScreenRectToWorld(Rect rect) => new(ScreenToWorld(rect.TopLeft), ScreenToWorld(rect.BottomRight));

    private void SetScale(double scale, Point anchor)
    {
        var clamped = Math.Clamp(scale, MainViewModel.MinZoom, MainViewModel.MaxZoom);
        var world = ScreenToWorld(anchor);
        _scale = clamped;
        _offset = new Vector(anchor.X - (world.X * _scale), anchor.Y - (world.Y * _scale));
        UpdateWorldTransform();
        PublishZoom();
    }

    private void PublishZoom()
    {
        _updatingZoom = true;
        try
        {
            SetCurrentValue(ZoomProperty, _scale);
        }
        finally
        {
            _updatingZoom = false;
        }
    }

    private void OnZoomChanged(double zoom)
    {
        if (_updatingZoom || Math.Abs(zoom - _scale) < 1e-9)
        {
            return;
        }

        // Zoom pedido desde fuera (menú, barra de herramientas): se centra en la ventana.
        SetScale(zoom, new Point(ActualWidth / 2, ActualHeight / 2));
    }

    private void UpdateWorldTransform()
    {
        _worldTransform.Matrix = new Matrix(_scale, 0, 0, _scale, _offset.X, _offset.Y);
        if (_editor.Visibility == Visibility.Visible)
        {
            _editorScale.ScaleX = _scale;
            _editorScale.ScaleY = _scale;
            InvalidateArrange();
        }
    }

    // ───────────────────────────── Edición de texto ─────────────────────────────

    private void UpdateEditor()
    {
        if (Document is { EditingNodeId: Guid id } document && document.Map.TryGetNode(id, out var node) && _visuals.TryGetValue(id, out var visual))
        {
            var typeface = NodeAppearance.TypefaceOf(node);
            _editor.FontFamily = typeface.FontFamily;
            _editor.FontWeight = typeface.Weight;
            _editor.FontSize = NodeAppearance.FontSizeOf(node);
            _editor.Width = Math.Max(visual.Bounds.Width + 8, 140);
            _editor.MinHeight = visual.Bounds.Height + 4;
            _editor.Text = node.Text;
            _editorScale.ScaleX = _scale;
            _editorScale.ScaleY = _scale;
            _editor.Visibility = Visibility.Visible;
            InvalidateMeasure();
            InvalidateArrange();
            Dispatcher.BeginInvoke(
                () =>
                {
                    if (_editor.Visibility == Visibility.Visible)
                    {
                        _editor.Focus();
                        _editor.SelectAll();
                    }
                },
                DispatcherPriority.Input);
        }
        else if (_editor.Visibility == Visibility.Visible)
        {
            var hadFocus = _editor.IsKeyboardFocusWithin;
            _editor.Visibility = Visibility.Collapsed;
            if (hadFocus)
            {
                Focus();
            }
        }
    }

    private void OnEditorPreviewKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Enter when !Keyboard.Modifiers.HasFlag(ModifierKeys.Shift):
                // Enter confirma; Mayús + Enter añade una línea.
                Document?.CommitEdit(_editor.Text);
                e.Handled = true;
                break;

            case Key.Escape:
                Document?.CancelEdit();
                e.Handled = true;
                break;

            case Key.Tab:
                // Confirma el texto y crea un hijo del nodo editado, como en otros editores de mapas.
                if (Document is { } document)
                {
                    document.CommitEdit(_editor.Text);
                    Execute(document.AddChildCommand);
                }

                e.Handled = true;
                break;
        }
    }

    private void OnEditorLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        // Al pulsar fuera del cuadro de texto se confirma lo escrito.
        if (_editor.Visibility == Visibility.Visible)
        {
            Document?.CommitEdit(_editor.Text);
        }
    }
}
