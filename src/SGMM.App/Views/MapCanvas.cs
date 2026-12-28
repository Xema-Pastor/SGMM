using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using SGMM.App.Shortcuts;
using SGMM.App.ViewModels;
using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Styles;
using SGMM.Layout;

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
/// rectángulo para seleccionar; arrastrar para mover nodos con sus descendientes; Alt + arrastrar sobre
/// otro nodo para reconectarlos a él; Ctrl + arrastrar desde el borde de un nodo para crear una conexión
/// libre; doble clic para editar el texto; clic en el indicador de una rama plegada para desplegarla;
/// Mayús + clic en un nodo con vínculo para abrirlo (al pasar por encima, una ayuda muestra su destino).
/// </para>
/// <para>
/// Los conectores se dibujan con su tipo (<see cref="ConnectorRenderer"/>) y el trazado de
/// <see cref="ConnectorRouter"/>. Clic en una línea o en su etiqueta selecciona el conector (Ctrl + clic
/// lo añade a la selección) y doble clic lleva a escribir su etiqueta en el panel lateral. Las
/// conexiones libres seleccionadas muestran sus puntos de control, que se ajustan arrastrándolos.
/// </para>
/// <para>
/// Los atajos de teclado (Tab, Enter, F2, Supr, flechas…) no se gestionan aquí: la ventana los resuelve
/// con el mapa de atajos. El lienzo solo se ocupa de Esc, de Espacio (mantenerlo y arrastrar desplaza;
/// pulsarlo y soltarlo sin arrastrar lanza <see cref="ShortcutRequested"/>) y de Tab mientras se edita.
/// Los descendientes de las ramas plegadas no se dibujan.
/// </para>
/// </remarks>
public sealed partial class MapCanvas : FrameworkElement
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

    // Franja del borde de un nodo (en píxeles de pantalla) desde la que Ctrl + arrastrar crea una conexión.
    private const double ConnectBorderBand = 7;

    // Radio de los puntos de control y distancia a la que un clic alcanza una línea (en píxeles de pantalla).
    private const double HandleRadius = 5;
    private const double ConnectorHitTolerance = 5;

    private readonly VisualCollection _children;
    private readonly ContainerVisual _world = new();
    private readonly MatrixTransform _worldTransform = new();
    private readonly DrawingVisual _groupsVisual = new();
    private readonly DrawingVisual _connectorsVisual = new();
    private readonly ContainerVisual _nodesLayer = new();
    private readonly DrawingVisual _previewVisual = new();
    private readonly DrawingVisual _overlay = new();
    private readonly TextBox _editor;
    private readonly ScaleTransform _editorScale = new();
    private readonly TranslateTransform _dragTransform = new();
    private readonly Dictionary<Guid, NodeVisual> _visuals = [];
    private readonly Dictionary<Guid, DrawnConnector> _drawnConnectors = [];
    private readonly List<DrawnGroup> _drawnGroups = [];

    // Nodos dibujados con resalte de selección, y selección de conectores y grupos con la que se
    // dibujaron conectores y grupos (para redibujar solo lo necesario al cambiar la selección).
    private readonly HashSet<Guid> _highlighted = [];
    private readonly HashSet<Guid> _drawnConnectorSelection = [];
    private readonly HashSet<Guid> _drawnGroupSelection = [];
    private Guid? _drawnEnteredGroupId;

    private double _scale = 1;
    private Vector _offset;
    private bool _updatingZoom;
    private bool _fitPending = true;
    private bool _spaceDown;
    private bool _spacePanned;

    private Gesture _gesture;
    private Point _gestureStart;
    private Point _lastPoint;
    private Guid _pressedNodeId;
    private bool _pressedWasSelected;
    private bool _additiveRubberBand;
    private List<Guid> _dragIds = [];
    private HashSet<Guid> _dragSet = [];
    private Vector _dragDelta;

    // Destino bajo el puntero al reconectar (Alt + arrastrar o «Reconectar a…») o al conectar.
    private Guid? _dropTarget;
    private bool _dropValid;
    private Guid _connectSourceId;
    private bool _hoverBorder;
    private bool _hoverHandle;
    private bool _hoverConnector;
    private bool _hoverImageHandle;
    private bool _hoverLink;
    private bool _suppressAltUp;

    // Punto de control que se arrastra y los puntos de control que resultarían (vista previa).
    private Guid _handleConnectorId;
    private int _handleIndex;
    private IReadOnlyList<Point2D>? _handlePreview;

    /// <summary>Crea el lienzo.</summary>
    public MapCanvas()
    {
        _world.Transform = _worldTransform;
        _world.Children.Add(_groupsVisual);
        _world.Children.Add(_connectorsVisual);
        _world.Children.Add(_nodesLayer);
        _world.Children.Add(_imageHandleVisual);
        _world.Children.Add(_previewVisual);

        _editor = new TextBox
        {
            Visibility = Visibility.Collapsed,
            AcceptsReturn = true,
            AcceptsTab = false,
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            BorderThickness = new Thickness(1.5),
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
        _linkToolTipTimer = new DispatcherTimer { Interval = SystemParameters.MouseHoverTime };
        _linkToolTipTimer.Tick += (_, _) => ShowLinkToolTip();
        Unloaded += (_, _) =>
        {
            StopAnimations();
            HideLinkToolTip();
        };
    }

    private enum Gesture
    {
        None,
        Pan,
        NodePending,
        NodeDrag,
        RubberBand,
        Connect,
        HandleDrag,
        ImageResize,
    }

    private static bool AltDown => Keyboard.Modifiers.HasFlag(ModifierKeys.Alt);

    private static bool CtrlDown => Keyboard.Modifiers.HasFlag(ModifierKeys.Control);

    private static bool ShiftDown => Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);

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

    /// <summary>
    /// Pide ejecutar el atajo de una combinación que el lienzo recibe de forma especial: Espacio pulsado
    /// y soltado sin arrastrar, o Tab (con o sin modificadores) mientras se edita el texto de un nodo,
    /// después de confirmarlo.
    /// </summary>
    public event EventHandler<KeyChordEventArgs>? ShortcutRequested;

    /// <summary>Indica si hay un gesto del ratón en curso (arrastre, selección, conexión…).</summary>
    public bool IsGestureActive => _gesture != Gesture.None;

    /// <summary>Indica si se está editando el texto de un nodo.</summary>
    public bool IsEditingText => _editor.IsKeyboardFocusWithin;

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
        ArgumentNullException.ThrowIfNull(drawingContext);
        var settings = Document?.Map.Settings ?? new GeneralSettings();
        var area = new Rect(RenderSize);
        drawingContext.DrawRectangle(NodeRenderer.BrushOf(settings.Background) ?? Brushes.White, null, area);
        if (settings.Grid.IsVisible)
        {
            DrawGrid(drawingContext, area, settings.Grid);
        }
    }

    /// <summary>Cuadrícula del fondo, en coordenadas del lienzo: se desplaza y escala con el mapa.</summary>
    private void DrawGrid(DrawingContext dc, Rect area, GridSettings grid)
    {
        var spacing = double.IsFinite(grid.Spacing) ? grid.Spacing * _scale : 0;
        if (spacing < 4 || NodeRenderer.BrushOf(grid.Color) is not { } brush)
        {
            // Con mucho alejamiento, las líneas estarían tan juntas que solo se vería una mancha.
            return;
        }

        var lines = new StreamGeometry();
        using (var context = lines.Open())
        {
            for (var x = Mod(_offset.X, spacing); x < area.Width; x += spacing)
            {
                context.BeginFigure(new Point(Math.Round(x) + 0.5, 0), isFilled: false, isClosed: false);
                context.LineTo(new Point(Math.Round(x) + 0.5, area.Height), isStroked: true, isSmoothJoin: false);
            }

            for (var y = Mod(_offset.Y, spacing); y < area.Height; y += spacing)
            {
                context.BeginFigure(new Point(0, Math.Round(y) + 0.5), isFilled: false, isClosed: false);
                context.LineTo(new Point(area.Width, Math.Round(y) + 0.5), isStroked: true, isSmoothJoin: false);
            }
        }

        lines.Freeze();
        dc.DrawGeometry(null, new Pen(brush, 1), lines);

        static double Mod(double value, double step) => ((value % step) + step) % step;
    }

    /// <inheritdoc />
    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        InvalidateVisual();
        PublishViewCenter();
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
        HideLinkToolTip();
        if (_gesture != Gesture.None || Document is not { } document)
        {
            return;
        }

        var point = e.GetPosition(this);
        if (e.ChangedButton == MouseButton.Middle || (e.ChangedButton == MouseButton.Left && _spaceDown))
        {
            _spacePanned |= _spaceDown;
            StartGesture(Gesture.Pan, point);
            e.Handled = true;
            return;
        }

        if (e.ChangedButton != MouseButton.Left)
        {
            return;
        }

        var world = ScreenToWorld(point);
        if (!document.IsPickingParent && HitTestFoldBadge(world) is Guid foldedId)
        {
            // Clic en el indicador de una rama plegada: se despliega.
            document.ToggleFold(foldedId);
            e.Handled = true;
            return;
        }
        if (document.IsPickingParent)
        {
            // «Reconectar a…»: un clic en un nodo válido lo elige como padre; fuera de los nodos, cancela.
            if (HitTestNode(world) is Guid parentId)
            {
                document.CompleteReparentPick(parentId);
            }
            else
            {
                document.CancelReparentPick();
            }

            e.Handled = true;
            return;
        }

        var ctrl = CtrlDown;
        if (TryOpenLinkAt(world, e))
        {
            // Mayús + clic en un nodo con vínculo: se abre (un clic normal sigue seleccionando).
            e.Handled = true;
            return;
        }

        if (!ctrl && HitTestImageHandle(world, out var imageNodeId, out var imageRect))
        {
            // Tirador de la imagen del nodo seleccionado: se redimensiona manteniendo la proporción.
            BeginImageResize(imageNodeId, imageRect, point);
            e.Handled = true;
            return;
        }

        if (!ctrl && HitTestHandle(world) is var (handleConnectorId, handleIndex))
        {
            // Punto de control de una conexión libre seleccionada: se arrastra.
            _handleConnectorId = handleConnectorId;
            _handleIndex = handleIndex;
            _handlePreview = null;
            StartGesture(Gesture.HandleDrag, point);
            e.Handled = true;
            return;
        }

        if (ctrl && e.ClickCount == 1 && HitTestNodeBorder(world) is Guid sourceId)
        {
            _connectSourceId = sourceId;
            StartGesture(Gesture.Connect, point);
            UpdateConnectPreview(point);
            e.Handled = true;
            return;
        }

        if (HitTestNode(world) is Guid nodeId)
        {
            if (e.ClickCount == 2)
            {
                // Doble clic en un miembro de un grupo: se entra en el grupo; ya dentro, se edita el texto.
                if (document.Map.GetGroupOf(nodeId) is { } group && document.EnteredGroupId != group.Id)
                {
                    document.EnterGroup(group.Id, nodeId);
                }
                else
                {
                    document.BeginEdit(nodeId);
                }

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
        else if (HitTestConnector(world) is Guid connectorId)
        {
            if (e.ClickCount == 2)
            {
                document.BeginConnectorLabelEdit(connectorId);
            }
            else if (ctrl)
            {
                document.ToggleConnectorSelection(connectorId);
            }
            else
            {
                document.SelectConnectorOnly(connectorId);
            }
        }
        else if (HitTestGroup(world) is Guid groupId && document.EnteredGroupId != groupId)
        {
            // Fondo o título de un grupo: se selecciona entero y se puede arrastrar; doble clic entra en él.
            if (e.ClickCount == 2)
            {
                document.EnterGroup(groupId);
                e.Handled = true;
                return;
            }

            _pressedWasSelected = document.IsGroupSelected(groupId);
            if (ctrl)
            {
                document.ToggleGroupSelection(groupId);
            }
            else if (!_pressedWasSelected)
            {
                document.SelectGroupOnly(groupId);
            }

            var members = document.Map.GetGroup(groupId).MemberIds;
            if (document.IsGroupSelected(groupId) && members.Count > 0)
            {
                _pressedNodeId = members[0];
                StartGesture(Gesture.NodePending, point);
            }
        }
        else if (e.ClickCount == 2 && !ctrl && document.EnteredGroupId is null)
        {
            // Doble clic en una zona vacía: texto libre en ese punto.
            document.InsertTextAt(new Point2D(world.X, world.Y));
        }
        else
        {
            if (document.EnteredGroupId is Guid entered && HitTestGroup(world) == entered)
            {
                // Fondo del grupo en el que se ha entrado: se sigue dentro, sin nada seleccionado.
                document.EnterGroup(entered);
            }
            else if (!ctrl)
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

            case Gesture.Connect:
                UpdateConnectPreview(point);
                break;

            case Gesture.HandleDrag:
                UpdateHandleDrag(point);
                break;

            case Gesture.ImageResize:
                UpdateImageResize(point);
                break;

            case Gesture.None:
                UpdateHover(point);
                break;
        }

        _lastPoint = point;
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        HideLinkToolTip();
        _hoverLink = false;
        if (_gesture == Gesture.None && (_hoverBorder || _hoverHandle || _hoverConnector))
        {
            _hoverBorder = false;
            _hoverHandle = false;
            _hoverConnector = false;
            UpdateCursor();
        }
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
                UpdateReparentPreview(point);
                var delta = _dragDelta;
                var ids = _dragIds;
                var reparentTarget = _dropTarget;
                var reparentValid = _dropValid;
                _displayedBeforeChange = CaptureDisplayed();
                EndGesture();
                ClearDragPreview();
                if (reparentTarget is Guid newParentId)
                {
                    // Alt + soltar sobre un nodo: se reconecta si es válido; si no (ciclo), no cambia nada.
                    if (reparentValid)
                    {
                        document.Reparent(ids, newParentId);
                    }
                }
                else
                {
                    document.MoveNodes(ids, delta.X, delta.Y);
                }

                // Si soltarlo no ha cambiado el mapa, los nodos vuelven a su sitio con la misma transición.
                if (_displayedBeforeChange is { } pending)
                {
                    _displayedBeforeChange = null;
                    AnimateFrom(pending);
                }

                break;

            case Gesture.Connect when e.ChangedButton == MouseButton.Left:
                UpdateConnectPreview(point);
                var connectTarget = _dropValid ? _dropTarget : null;
                var source = _connectSourceId;
                EndGesture();
                if (connectTarget is Guid targetId)
                {
                    document.Connect(source, targetId);
                }

                break;

            case Gesture.HandleDrag when e.ChangedButton == MouseButton.Left:
                var handleConnector = _handleConnectorId;
                var newPoints = _handlePreview;
                EndGesture();
                _handlePreview = null;
                if (newPoints is null || !document.SetControlPoints(handleConnector, newPoints))
                {
                    RedrawConnectors();
                }

                break;

            case Gesture.ImageResize when e.ChangedButton == MouseButton.Left:
                EndImageResize();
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

        if (IsModifierKey(e))
        {
            // Pulsar Alt o Ctrl a mitad de un gesto cambia lo que pasará al soltar: se actualiza la vista previa.
            // En reposo, Ctrl muestra el borde desde el que se conecta y Mayús, los nodos con vínculo.
            RefreshModifierFeedback();
            if (_gesture == Gesture.NodeDrag && AltDown)
            {
                // Evita que al soltar Alt se active la barra de menús.
                _suppressAltUp = true;
                e.Handled = true;
            }

            return;
        }

        // Los demás atajos (Tab, Enter, F2, Supr, flechas…) los resuelve la ventana con el mapa de atajos.
        switch (e.Key)
        {
            case Key.Space when Keyboard.Modifiers == ModifierKeys.None:
                // Mantener Espacio y arrastrar desplaza el lienzo; pulsarlo y soltarlo sin arrastrar
                // ejecuta su atajo (por defecto, plegar o desplegar), al soltar.
                if (!e.IsRepeat && !_spaceDown)
                {
                    _spaceDown = true;
                    _spacePanned = false;
                    UpdateCursor();
                }

                e.Handled = true;
                break;

            case Key.Escape:
                if (_gesture != Gesture.None)
                {
                    CancelGesture();
                }
                else if (document.IsPickingParent)
                {
                    document.CancelReparentPick();
                }
                else if (!document.ExitGroup())
                {
                    // Esc dentro de un grupo sale de él y lo deja seleccionado; si no, vacía la selección.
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
        if (e.Key == Key.Space && _spaceDown)
        {
            var tapped = !_spacePanned && _gesture == Gesture.None && !_editor.IsKeyboardFocusWithin;
            _spaceDown = false;
            UpdateCursor();
            e.Handled = true;
            if (tapped)
            {
                ShortcutRequested?.Invoke(this, new KeyChordEventArgs(new KeyChord(Key.Space)));
            }
        }
        else if (IsModifierKey(e))
        {
            RefreshModifierFeedback();
            var key = e.Key == Key.System ? e.SystemKey : e.Key;
            if (_suppressAltUp && key is Key.LeftAlt or Key.RightAlt)
            {
                _suppressAltUp = false;
                e.Handled = true;
            }
        }
    }

    private static bool IsModifierKey(KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        return key is Key.LeftAlt or Key.RightAlt or Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift;
    }

    private void RefreshModifierFeedback()
    {
        switch (_gesture)
        {
            case Gesture.NodeDrag:
                UpdateReparentPreview(_lastPoint);
                break;
            case Gesture.None:
                UpdateHover(_lastPoint);
                break;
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
            oldDocument.SelectionChanged -= OnSelectionChanged;
            oldDocument.PropertyChanged -= OnDocumentPropertyChanged;
            oldDocument.BringIntoViewRequested -= OnBringIntoViewRequested;
        }

        CancelGesture();
        HideLinkToolTip();
        StopAnimations();
        _nodesLayer.Children.Clear();
        _visuals.Clear();
        _highlighted.Clear();
        ResetMedia(oldDocument, newDocument);

        if (newDocument is not null)
        {
            newDocument.MapChanged += OnMapChanged;
            newDocument.SelectionChanged += OnSelectionChanged;
            newDocument.PropertyChanged += OnDocumentPropertyChanged;
            newDocument.BringIntoViewRequested += OnBringIntoViewRequested;
        }

        InvalidateVisual();
        Sync();
        UpdateEditor();
        FitToWindow();
    }

    private void OnMapChanged(object? sender, EventArgs e)
    {
        // La configuración general (fondo, cuadrícula, color de selección) también puede haber cambiado.
        HideLinkToolTip();
        InvalidateVisual();
        // Cada nodo que se mueve parte de donde se veía (véase MapCanvas.Animation.cs).
        var displayed = _displayedBeforeChange ?? CaptureDisplayed();
        _displayedBeforeChange = null;

        // AnimateFrom dibuja los conectores: Sync no tiene que hacerlo antes (con mapas grandes es lo más caro).
        Sync(redrawConnectors: false);
        AnimateFrom(displayed);
    }

    private void OnSelectionChanged(object? sender, EventArgs e) => SyncSelection();

    /// <summary>Desplaza el lienzo lo justo para que el nodo se vea entero, con un pequeño margen.</summary>
    private void OnBringIntoViewRequested(object? sender, Guid nodeId)
    {
        if (!_visuals.TryGetValue(nodeId, out var visual) || ActualWidth <= 0 || ActualHeight <= 0)
        {
            return;
        }

        const double Margin = 24;
        var bounds = visual.Bounds;
        var left = (bounds.Left * _scale) + _offset.X;
        var top = (bounds.Top * _scale) + _offset.Y;
        var right = (bounds.Right * _scale) + _offset.X;
        var bottom = (bounds.Bottom * _scale) + _offset.Y;

        static double Shift(double start, double end, double size) =>
            start < Margin || end - start > size - (2 * Margin) ? Margin - start
            : end > size - Margin ? size - Margin - end
            : 0;

        var shift = new Vector(Shift(left, right, ActualWidth), Shift(top, bottom, ActualHeight));
        if (shift.X != 0 || shift.Y != 0)
        {
            _offset += shift;
            UpdateWorldTransform();
        }
    }

    private void OnDocumentPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DocumentViewModel.EditingNodeId))
        {
            UpdateEditor();
        }
        else if (e.PropertyName == nameof(DocumentViewModel.IsPickingParent))
        {
            _dropTarget = null;
            _dropValid = false;
            ClearPreview();
            if (Document?.IsPickingParent == true && IsMouseOver)
            {
                UpdateHover(Mouse.GetPosition(this));
            }

            UpdateCursor();
        }
    }

    /// <summary>Pone los elementos visuales al día con el mapa: solo redibuja los nodos que han cambiado.</summary>
    /// <param name="redrawConnectors">Si es <see langword="false"/>, quien llama dibuja después los conectores y grupos.</param>
    private void Sync(bool redrawConnectors = true)
    {
        if (Document is not { } document)
        {
            _nodesLayer.Children.Clear();
            _visuals.Clear();
            _highlighted.Clear();
            RedrawConnectors();
            return;
        }

        var map = document.Map;
        var pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;

        // Los descendientes de las ramas plegadas no se dibujan; sus conectores tampoco, porque les falta un extremo.
        var hidden = new HashSet<Guid>();
        foreach (var node in map.Nodes)
        {
            if (node.IsCollapsed)
            {
                hidden.UnionWith(map.GetDescendants(node.Id).Select(n => n.Id));
            }
        }

        foreach (var id in _visuals.Keys.Where(id => !map.ContainsNode(id) || hidden.Contains(id)).ToList())
        {
            _nodesLayer.Children.Remove(_visuals[id]);
            _visuals.Remove(id);
            _highlighted.Remove(id);
        }

        var rootCenterX = RootCenterX(map);
        _highlighted.Clear();
        foreach (var node in map.Nodes)
        {
            if (hidden.Contains(node.Id))
            {
                continue;
            }

            if (!_visuals.TryGetValue(node.Id, out var visual))
            {
                visual = new NodeVisual(node.Id);
                _visuals.Add(node.Id, visual);
                _nodesLayer.Children.Add(visual);
            }

            UpdateNodeVisual(document, node, visual, rootCenterX, pixelsPerDip);
        }

        if (redrawConnectors)
        {
            RedrawConnectors();
        }
        DrawImageHandle();
        if (_editor.Visibility == Visibility.Visible)
        {
            InvalidateArrange();
        }
    }

    /// <summary>
    /// Pone al día lo que depende de la selección cuando solo ha cambiado esta: el resalte de los nodos
    /// que lo ganan o lo pierden y, si cambian los conectores o grupos seleccionados, conectores y grupos.
    /// Con mapas grandes es mucho más rápido que <see cref="Sync"/>, que repasa todos los nodos.
    /// </summary>
    private void SyncSelection()
    {
        if (Document is not { } document)
        {
            Sync();
            return;
        }

        var map = document.Map;
        var changed = new List<Guid>();
        foreach (var id in _visuals.Keys)
        {
            if (IsHighlighted(document, id) != _highlighted.Contains(id))
            {
                changed.Add(id);
            }
        }

        // Si algún nodo dibujado ya no está en el mapa, el mapa ha cambiado sin avisar todavía: se repasa entero.
        if (changed.Any(id => !map.ContainsNode(id)))
        {
            Sync();
            return;
        }

        if (changed.Count > 0)
        {
            var pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
            var rootCenterX = RootCenterX(map);
            foreach (var id in changed)
            {
                UpdateNodeVisual(document, map.GetNode(id), _visuals[id], rootCenterX, pixelsPerDip);
            }
        }

        if (!SelectionDrawnIsCurrent(document))
        {
            RedrawConnectors();
        }

        DrawImageHandle();
        if (_editor.Visibility == Visibility.Visible)
        {
            InvalidateArrange();
        }
    }

    private static double RootCenterX(MindMap map) => map.Root.Position.X + (NodeRenderer.SizeOf(map, map.Root).Width / 2);

    /// <summary>
    /// Indica si el nodo lleva resalte de selección. Los miembros de un grupo seleccionado no lo llevan:
    /// ya lo lleva el contorno del grupo.
    /// </summary>
    private static bool IsHighlighted(DocumentViewModel document, Guid nodeId) =>
        document.IsSelected(nodeId)
        && !(document.HasGroupSelection && document.Map.GetGroupOf(nodeId) is { } group && document.IsGroupSelected(group.Id));

    private void UpdateNodeVisual(DocumentViewModel document, Node node, NodeVisual visual, double rootCenterX, double pixelsPerDip)
    {
        var map = document.Map;
        var style = map.GetEffectiveStyle(node.Id);
        var foldedCount = node.IsCollapsed ? map.GetDescendants(node.Id).Count : 0;
        var badgeOnLeft = !node.IsRoot && node.Position.X + (NodeRenderer.Measure(node.Text, style, node.Size, NodeMedia.Of(node)).Width / 2) < rootCenterX;
        var highlighted = IsHighlighted(document, node.Id);
        if (highlighted)
        {
            _highlighted.Add(node.Id);
        }
        else
        {
            _highlighted.Remove(node.Id);
        }

        visual.Update(node, style, highlighted ? map.Settings.SelectionColor : null, pixelsPerDip, foldedCount, badgeOnLeft, Media, LinkTargets.EffectiveLink(node) is not null);
    }

    /// <summary>Indica si los conectores y grupos dibujados tienen ya la selección actual de conectores y grupos.</summary>
    private bool SelectionDrawnIsCurrent(DocumentViewModel document) =>
        _drawnEnteredGroupId == document.EnteredGroupId
        && _drawnConnectorSelection.SetEquals(document.SelectedConnectorIds)
        && _drawnGroupSelection.SetEquals(document.SelectedGroupIds);

    private void RememberDrawnSelection(DocumentViewModel? document)
    {
        _drawnConnectorSelection.Clear();
        _drawnGroupSelection.Clear();
        _drawnEnteredGroupId = document?.EnteredGroupId;
        if (document is not null)
        {
            _drawnConnectorSelection.UnionWith(document.SelectedConnectorIds);
            _drawnGroupSelection.UnionWith(document.SelectedGroupIds);
        }
    }

    /// <summary>
    /// Dibuja todos los conectores con su tipo y guarda sus trazados para saber después dónde se hace
    /// clic. Los conectores seleccionados llevan un resalte, y las conexiones libres seleccionadas, sus
    /// puntos de control.
    /// </summary>
    private void RedrawConnectors()
    {
        // Los contornos de los grupos dependen de dónde se ven sus miembros (también al arrastrarlos).
        RedrawGroups();
        _drawnConnectors.Clear();
        RememberDrawnSelection(Document);
        using var dc = _connectorsVisual.RenderOpen();
        if (Document is not { } document)
        {
            return;
        }

        var map = document.Map;
        var pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var selectionColor = map.Settings.SelectionColor;
        var withHandles = new List<ConnectorRoute>();
        foreach (var connector in map.Connectors)
        {
            if (!TryGetDisplayedBounds(connector.SourceId, out var source) || !TryGetDisplayedBounds(connector.TargetId, out var target))
            {
                continue;
            }

            var style = map.GetEffectiveStyle(connector);
            var route = ConnectorRouter.Route(style, ConnectorRenderer.ToRect2D(source), ConnectorRenderer.ToRect2D(target), DisplayedControlPoints(connector), connector.IsHierarchical);
            var label = string.IsNullOrEmpty(connector.Label) ? (Rect?)null : ConnectorRenderer.LabelBounds(route, style, connector.Label, pixelsPerDip);
            _drawnConnectors[connector.Id] = new DrawnConnector(route, ConnectorRenderer.ThicknessOf(style) / 2, label);

            if (document.IsConnectorSelected(connector.Id))
            {
                ConnectorRenderer.DrawSelection(dc, route, style, selectionColor);
                if (!connector.IsHierarchical)
                {
                    withHandles.Add(route);
                }
            }

            ConnectorRenderer.Draw(dc, route, style, connector.Label, pixelsPerDip);
        }

        // Los puntos de control, encima de todo y con un tamaño fijo en pantalla.
        if (withHandles.Count > 0)
        {
            var (pen, _) = NodeAppearance.SelectionOf(NodeRenderer.ToColor(selectionColor));
            var handlePen = new Pen(pen.Brush, 1.5 / _scale);
            handlePen.Freeze();
            foreach (var handle in withHandles.SelectMany(r => r.Handles))
            {
                dc.DrawEllipse(Brushes.White, handlePen, ConnectorRenderer.ToPoint(handle), HandleRadius / _scale, HandleRadius / _scale);
            }
        }
    }

    /// <summary>
    /// Dibuja los grupos detrás de conectores y nodos, con el contorno que rodea a sus miembros visibles.
    /// El grupo seleccionado lleva un resalte, y aquel en el que se ha entrado, un resalte discontinuo.
    /// </summary>
    private void RedrawGroups()
    {
        _drawnGroups.Clear();
        using var dc = _groupsVisual.RenderOpen();
        if (Document is not { } document)
        {
            return;
        }

        var map = document.Map;
        var pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var selectionColor = map.Settings.SelectionColor;
        foreach (var group in map.Groups)
        {
            var members = new List<Rect2D>();
            foreach (var memberId in group.MemberIds)
            {
                if (TryGetDisplayedBounds(memberId, out var bounds))
                {
                    members.Add(ConnectorRenderer.ToRect2D(bounds));
                }
            }

            if (members.Count == 0)
            {
                continue;
            }

            var style = map.Palette.FindGroupType(group.GroupTypeId) ?? map.Palette.GroupTypes[0];
            var outline = GroupOutline.Compute(members, style);
            var entered = document.EnteredGroupId == group.Id;
            ColorRgba? highlight = entered || document.IsGroupSelected(group.Id) ? selectionColor : null;
            var title = GroupRenderer.Draw(dc, outline, style, group.Title, pixelsPerDip, highlight, entered);
            _drawnGroups.Add(new DrawnGroup(group.Id, outline, title));
        }
    }

    /// <summary>Grupo cuyo contorno o título está bajo el punto; el de encima si hay varios.</summary>
    private Guid? HitTestGroup(Point worldPoint)
    {
        var point = new Point2D(worldPoint.X, worldPoint.Y);
        for (var i = _drawnGroups.Count - 1; i >= 0; i--)
        {
            var drawn = _drawnGroups[i];
            if (drawn.Outline.Contains(point) || drawn.Title?.Contains(worldPoint) == true)
            {
                return drawn.GroupId;
            }
        }

        return null;
    }

    /// <summary>Indica al documento qué punto del lienzo está en el centro de la ventana (Insertar &gt; Texto).</summary>
    private void PublishViewCenter()
    {
        if (Document is { } document && ActualWidth > 0 && ActualHeight > 0)
        {
            var center = ScreenToWorld(new Point(ActualWidth / 2, ActualHeight / 2));
            document.ViewCenter = new Point2D(center.X, center.Y);
        }
    }

    /// <summary>
    /// Puntos de control con los que se dibuja un conector: los que se están arrastrando o, si sus dos
    /// nodos se están arrastrando, desplazados con ellos.
    /// </summary>
    private IReadOnlyList<Point2D> DisplayedControlPoints(Connector connector)
    {
        if (_gesture == Gesture.HandleDrag && connector.Id == _handleConnectorId && _handlePreview is { } preview)
        {
            return preview;
        }

        if (_gesture == Gesture.NodeDrag && connector.ControlPoints.Count > 0 && _dragSet.Contains(connector.SourceId) && _dragSet.Contains(connector.TargetId))
        {
            return [.. connector.ControlPoints.Select(p => p.Offset(_dragDelta.X, _dragDelta.Y))];
        }

        return connector.ControlPoints;
    }

    /// <summary>Conector cuya línea (o etiqueta) está bajo el punto; el más cercano si hay varios.</summary>
    private Guid? HitTestConnector(Point worldPoint)
    {
        var point = new Point2D(worldPoint.X, worldPoint.Y);
        var tolerance = ConnectorHitTolerance / _scale;
        Guid? best = null;
        var bestDistance = double.MaxValue;
        foreach (var (id, drawn) in _drawnConnectors)
        {
            if (drawn.Label is Rect label && label.Contains(worldPoint))
            {
                return id;
            }

            var distance = drawn.Route.DistanceTo(point) - drawn.HalfThickness;
            if (distance <= tolerance && distance < bestDistance)
            {
                best = id;
                bestDistance = distance;
            }
        }

        return best;
    }

    /// <summary>Punto de control de una conexión libre seleccionada que está bajo el punto.</summary>
    private (Guid ConnectorId, int Index)? HitTestHandle(Point worldPoint)
    {
        if (Document is not { HasConnectorSelection: true } document)
        {
            return null;
        }

        var reach = (HandleRadius + 2) / _scale;
        foreach (var id in document.SelectedConnectorIds)
        {
            if (document.Map.FindConnector(id) is not { IsHierarchical: false } || !_drawnConnectors.TryGetValue(id, out var drawn))
            {
                continue;
            }

            for (var i = 0; i < drawn.Route.Handles.Count; i++)
            {
                var handle = drawn.Route.Handles[i];
                if ((worldPoint - ConnectorRenderer.ToPoint(handle)).Length <= reach)
                {
                    return (id, i);
                }
            }
        }

        return null;
    }

    /// <summary>Arrastre de un punto de control: calcula los puntos que resultarían y redibuja.</summary>
    private void UpdateHandleDrag(Point point)
    {
        if (Document is not { } document || document.Map.FindConnector(_handleConnectorId) is not { } connector)
        {
            CancelGesture();
            return;
        }

        var moved = point - _gestureStart;
        if (_handlePreview is null
            && Math.Abs(moved.X) < SystemParameters.MinimumHorizontalDragDistance
            && Math.Abs(moved.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            // Un clic sin arrastrar no cambia nada (ni fija los puntos automáticos de una curva).
            return;
        }

        if (!TryGetDisplayedBounds(connector.SourceId, out var source) || !TryGetDisplayedBounds(connector.TargetId, out var target))
        {
            CancelGesture();
            return;
        }

        var world = ScreenToWorld(point);
        _handlePreview = ConnectorRouter.MoveHandle(
            document.Map.GetEffectiveStyle(connector),
            ConnectorRenderer.ToRect2D(source),
            ConnectorRenderer.ToRect2D(target),
            connector.ControlPoints,
            connector.IsHierarchical,
            _handleIndex,
            new Point2D(world.X, world.Y));
        RedrawConnectors();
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
        bounds.Offset(AnimationOffset(nodeId));
        if (_gesture == Gesture.NodeDrag && _dragSet.Contains(nodeId))
        {
            bounds.Offset(_dragDelta);
        }

        return true;
    }

    private Guid? HitTestNode(Point worldPoint, Func<Guid, bool>? exclude = null)
    {
        // Del último dibujado (el de encima) al primero.
        var tolerance = 2 / _scale;
        for (var i = _nodesLayer.Children.Count - 1; i >= 0; i--)
        {
            var visual = (NodeVisual)_nodesLayer.Children[i];
            if (exclude?.Invoke(visual.NodeId) == true)
            {
                continue;
            }

            var bounds = visual.Bounds;
            bounds.Inflate(tolerance, tolerance);
            if (bounds.Contains(worldPoint))
            {
                return visual.NodeId;
            }
        }

        return null;
    }

    /// <summary>Nodo plegado cuyo indicador (el círculo con el número de nodos ocultos) está bajo el punto.</summary>
    private Guid? HitTestFoldBadge(Point worldPoint)
    {
        var tolerance = 2 / _scale;
        foreach (var visual in _visuals.Values)
        {
            if (visual.BadgeBounds is Rect badge)
            {
                badge.Inflate(tolerance, tolerance);
                if (badge.Contains(worldPoint))
                {
                    return visual.NodeId;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Nodo cuyo borde está bajo el punto: la franja exterior del nodo, desde la que Ctrl + arrastrar
    /// crea una conexión libre. Si el punto está en el interior, devuelve <see langword="null"/>.
    /// </summary>
    private Guid? HitTestNodeBorder(Point worldPoint)
    {
        if (HitTestNode(worldPoint) is not Guid nodeId || !_visuals.TryGetValue(nodeId, out var visual))
        {
            return null;
        }

        var inner = visual.Bounds;
        var band = Math.Min(ConnectBorderBand / _scale, Math.Min(inner.Width, inner.Height) / 4);
        inner.Inflate(-band, -band);
        return inner.Contains(worldPoint) ? null : nodeId;
    }

    /// <summary>Punto del borde del rectángulo en la dirección de <paramref name="toward"/>, visto desde su centro.</summary>
    private static Point BorderPoint(Rect rect, Point toward)
    {
        var center = Center(rect);
        var dx = toward.X - center.X;
        var dy = toward.Y - center.Y;
        if (dx == 0 && dy == 0)
        {
            return center;
        }

        var sx = dx == 0 ? double.PositiveInfinity : rect.Width / 2 / Math.Abs(dx);
        var sy = dy == 0 ? double.PositiveInfinity : rect.Height / 2 / Math.Abs(dy);
        var s = Math.Min(1, Math.Min(sx, sy));
        return new Point(center.X + (dx * s), center.Y + (dy * s));
    }

    // ───────────────────────────── Gestos ─────────────────────────────

    private void StartGesture(Gesture gesture, Point point)
    {
        HideLinkToolTip();
        _gesture = gesture;
        _gestureStart = point;
        _lastPoint = point;
        CaptureMouse();
        UpdateCursor();
    }

    private void EndGesture()
    {
        _gesture = Gesture.None;
        _dropTarget = null;
        _dropValid = false;
        ClearPreview();
        if (IsMouseCaptured)
        {
            ReleaseMouseCapture();
        }

        UpdateCursor();
        DrawImageHandle();
    }

    private void CancelGesture()
    {
        if (_gesture == Gesture.None)
        {
            return;
        }

        var wasDragging = _gesture == Gesture.NodeDrag;
        var wasHandleDrag = _gesture == Gesture.HandleDrag;
        var wasImageResize = _gesture == Gesture.ImageResize;
        EndGesture();
        ClearOverlay();
        if (wasDragging)
        {
            ClearDragPreview();
        }

        if (wasHandleDrag)
        {
            _handlePreview = null;
            RedrawConnectors();
        }

        if (wasImageResize)
        {
            DrawImageHandle();
        }
    }

    private void BeginNodeDrag()
    {
        StopAnimations();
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
        DrawImageHandle();
    }

    private void UpdateNodeDrag(Point point)
    {
        _dragDelta = (point - _gestureStart) / _scale;
        _dragTransform.X = _dragDelta.X;
        _dragTransform.Y = _dragDelta.Y;
        RedrawConnectors();
        UpdateReparentPreview(point);
    }

    /// <summary>
    /// Con Alt pulsado durante el arrastre, busca el nodo bajo el puntero (sin contar los arrastrados)
    /// y lo resalta como nuevo padre: en verde si la reconexión es válida, en rojo si no.
    /// </summary>
    private void UpdateReparentPreview(Point point)
    {
        if (_gesture != Gesture.NodeDrag || Document is not { } document)
        {
            return;
        }

        if (!AltDown)
        {
            if (_dropTarget is not null)
            {
                _dropTarget = null;
                _dropValid = false;
                ClearPreview();
                UpdateCursor();
            }

            return;
        }

        _suppressAltUp = true;
        var world = ScreenToWorld(point);
        _dropTarget = HitTestNode(world, _dragSet.Contains);
        _dropValid = _dropTarget is Guid target && document.CanReparent(_dragIds, target);
        DrawTargetPreview(world);
        UpdateCursor();
    }

    private void UpdateConnectPreview(Point point)
    {
        if (Document is not { } document)
        {
            return;
        }

        var world = ScreenToWorld(point);
        var source = _connectSourceId;
        _dropTarget = HitTestNode(world, id => id == source);
        _dropValid = _dropTarget is Guid target && document.CanConnect(source, target);

        using (var dc = _previewVisual.RenderOpen())
        {
            if (_visuals.TryGetValue(source, out var sourceVisual))
            {
                var end = _dropValid && _visuals.TryGetValue(_dropTarget!.Value, out var targetVisual)
                    ? BorderPoint(targetVisual.Bounds, Center(sourceVisual.Bounds))
                    : world;
                dc.DrawLine(NodeAppearance.PreviewLinePen, BorderPoint(sourceVisual.Bounds, end), end);
            }

            DrawTargetHighlight(dc);
        }

        UpdateCursor();
    }

    /// <summary>En reposo: resalta el nodo bajo el puntero en «Reconectar a…» o indica el borde desde el que se conecta.</summary>
    private void UpdateHover(Point point)
    {
        if (Document is not { } document)
        {
            return;
        }

        var world = ScreenToWorld(point);
        if (document.IsPickingParent)
        {
            _dropTarget = HitTestNode(world);
            _dropValid = _dropTarget is Guid target && document.CanReparent(document.PendingReparentIds, target);
            DrawTargetPreview(world: null);
            _hoverBorder = false;
            _hoverLink = false;
            HideLinkToolTip();
        }
        else
        {
            _hoverBorder = CtrlDown && HitTestNodeBorder(world) is not null;
            _hoverImageHandle = !CtrlDown && HitTestImageHandle(world, out _, out _);
            _hoverHandle = !CtrlDown && HitTestHandle(world) is not null;
            _hoverConnector = !_hoverHandle && !_hoverBorder && HitTestNode(world) is null && HitTestConnector(world) is not null;
            UpdateLinkHover(world);
        }

        UpdateCursor();
    }

    /// <summary>Dibuja el resalte del nuevo padre y, si es válido, la rama que se creará hasta el puntero.</summary>
    private void DrawTargetPreview(Point? world)
    {
        using var dc = _previewVisual.RenderOpen();
        if (_dropValid && world is Point pointer && _visuals.TryGetValue(_dropTarget!.Value, out var target))
        {
            dc.DrawLine(NodeAppearance.PreviewLinePen, BorderPoint(target.Bounds, pointer), pointer);
        }

        DrawTargetHighlight(dc);
    }

    private void DrawTargetHighlight(DrawingContext dc)
    {
        if (_dropTarget is not Guid id || !_visuals.TryGetValue(id, out var visual))
        {
            return;
        }

        var rect = visual.Bounds;
        rect.Inflate(6, 6);
        dc.DrawRoundedRectangle(
            _dropValid ? NodeAppearance.TargetFill : null,
            _dropValid ? NodeAppearance.TargetPen : NodeAppearance.InvalidTargetPen,
            rect,
            10,
            10);
    }

    private void ClearPreview()
    {
        using var dc = _previewVisual.RenderOpen();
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
        var invalidTarget = _dropTarget is not null && !_dropValid;
        Cursor = _gesture switch
        {
            Gesture.Pan => Cursors.ScrollAll,
            Gesture.NodeDrag or Gesture.Connect when invalidTarget => Cursors.No,
            Gesture.NodeDrag => Cursors.SizeAll,
            Gesture.Connect => Cursors.Cross,
            Gesture.HandleDrag => Cursors.SizeAll,
            Gesture.ImageResize => Cursors.SizeNWSE,
            Gesture.None when _spaceDown => Cursors.Hand,
            Gesture.None when Document?.IsPickingParent == true => invalidTarget ? Cursors.No : _dropTarget is not null ? Cursors.Hand : Cursors.Cross,
            Gesture.None when _hoverImageHandle => Cursors.SizeNWSE,
            Gesture.None when _hoverBorder => Cursors.Cross,
            Gesture.None when _hoverHandle => Cursors.SizeAll,
            Gesture.None when _hoverConnector => Cursors.Hand,
            Gesture.None when _hoverLink => Cursors.Hand,
            _ => null,
        };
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
        if (Document?.HasConnectorSelection == true)
        {
            // Los puntos de control tienen un tamaño fijo en pantalla.
            RedrawConnectors();
        }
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
        DrawImageHandle();
        PublishViewCenter();
        if (Document?.Map.Settings.Grid.IsVisible == true)
        {
            // La cuadrícula se mueve con el mapa.
            InvalidateVisual();
        }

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
            var style = document.Map.GetEffectiveStyle(id);
            var typeface = NodeRenderer.TypefaceOf(style);
            _editor.FontFamily = typeface.FontFamily;
            _editor.FontWeight = typeface.Weight;
            _editor.FontStyle = typeface.Style;
            _editor.FontSize = NodeRenderer.FontSizeInDips(style);
            _editor.TextAlignment = style.TextAlignment switch
            {
                TextAlign.Left => TextAlignment.Left,
                TextAlign.Right => TextAlignment.Right,
                _ => TextAlignment.Center,
            };
            _editor.BorderBrush = NodeRenderer.BrushOf(document.Map.Settings.SelectionColor) ?? Brushes.DarkOrange;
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
                // Confirma el texto y ejecuta el atajo de la combinación con Tab (por defecto, Tab crea
                // un hijo del nodo editado), como en otros editores de mapas.
                if (Document is { } document)
                {
                    var chord = new KeyChord(Key.Tab, Keyboard.Modifiers);
                    document.CommitEdit(_editor.Text);
                    ShortcutRequested?.Invoke(this, new KeyChordEventArgs(chord));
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

    /// <summary>Conector tal como se ha dibujado, para saber dónde se hace clic.</summary>
    private sealed record DrawnConnector(ConnectorRoute Route, double HalfThickness, Rect? Label);

    /// <summary>Contorno dibujado de un grupo y el rectángulo de su título, para saber dónde se hace clic.</summary>
    private sealed record DrawnGroup(Guid GroupId, GroupOutline Outline, Rect? Title);
}
