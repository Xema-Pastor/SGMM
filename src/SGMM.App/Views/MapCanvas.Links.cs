using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;

namespace SGMM.App.Views;

/// <summary>
/// Vínculos en el lienzo: Mayús + clic abre el vínculo de un nodo y, al dejar el puntero sobre un nodo
/// con vínculo, una ayuda emergente muestra su destino.
/// </summary>
public sealed partial class MapCanvas
{
    // Margen entre el puntero y la ayuda emergente, como el de las ayudas de Windows.
    private static readonly Vector LinkToolTipOffset = new(12, 20);

    private readonly ToolTip _linkToolTip = new() { Placement = PlacementMode.Relative };
    private readonly DispatcherTimer _linkToolTipTimer;
    private Guid? _linkToolTipNodeId;

    /// <summary>
    /// Nodo con vínculo bajo el punto (también sobre su indicador, que sobresale de la esquina); o
    /// <see langword="null"/> si no hay ninguno.
    /// </summary>
    private Guid? HitTestLinkedNode(Point worldPoint)
    {
        var tolerance = 2 / _scale;
        foreach (var visual in _visuals.Values)
        {
            if (visual.LinkBadgeBounds is Rect badge)
            {
                badge.Inflate(tolerance, tolerance);
                if (badge.Contains(worldPoint))
                {
                    return visual.NodeId;
                }
            }
        }

        return HitTestNode(worldPoint) is Guid id && _visuals.TryGetValue(id, out var node) && node.LinkBadgeBounds is not null ? id : null;
    }

    /// <summary>
    /// Mayús + clic en un nodo con vínculo: lo abre y no cambia la selección.
    /// </summary>
    /// <returns><see langword="true"/> si había un vínculo bajo el puntero.</returns>
    private bool TryOpenLinkAt(Point worldPoint, MouseButtonEventArgs e)
    {
        if (!ShiftDown || CtrlDown || AltDown || e.ClickCount != 1 || Document is not { } document
            || HitTestLinkedNode(worldPoint) is not Guid nodeId)
        {
            return false;
        }

        HideLinkToolTip();
        _hoverLink = false;
        UpdateCursor();
        return document.OpenLink(nodeId);
    }

    /// <summary>En reposo: prepara la ayuda emergente del nodo con vínculo que hay bajo el puntero.</summary>
    private void UpdateLinkHover(Point worldPoint)
    {
        var nodeId = _editor.IsKeyboardFocusWithin ? null : HitTestLinkedNode(worldPoint);
        _hoverLink = nodeId is not null && ShiftDown && !CtrlDown && !AltDown;
        if (nodeId == _linkToolTipNodeId)
        {
            return;
        }

        HideLinkToolTip();
        if (nodeId is Guid id)
        {
            _linkToolTipNodeId = id;
            _linkToolTipTimer.Start();
        }
    }

    private void ShowLinkToolTip()
    {
        _linkToolTipTimer.Stop();
        if (_linkToolTipNodeId is not Guid id || !IsMouseOver || _gesture != Gesture.None || Document?.DescribeLink(id) is not { } text)
        {
            return;
        }

        var point = Mouse.GetPosition(this) + LinkToolTipOffset;
        _linkToolTip.PlacementTarget = this;
        _linkToolTip.Content = text;
        _linkToolTip.HorizontalOffset = point.X;
        _linkToolTip.VerticalOffset = point.Y;
        _linkToolTip.IsOpen = true;
    }

    private void HideLinkToolTip()
    {
        _linkToolTipTimer.Stop();
        _linkToolTipNodeId = null;
        _linkToolTip.IsOpen = false;
    }
}
