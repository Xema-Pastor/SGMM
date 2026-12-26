using System.Diagnostics;
using System.Windows;
using System.Windows.Media;

namespace SGMM.App.Views;

/// <summary>
/// Animación de los cambios de posición: cuando el mapa cambia (una disposición automática, deshacer,
/// soltar un nodo…), cada nodo que se ha movido parte de donde se veía y llega a su sitio nuevo con
/// una transición corta. Es solo visual: el modelo ya tiene las posiciones finales y los clics usan esas.
/// </summary>
public sealed partial class MapCanvas
{
    private const double AnimationMilliseconds = 250;

    // Movimientos menores (en unidades del lienzo) no se animan.
    private const double AnimationThreshold = 0.5;

    private readonly Dictionary<Guid, (Vector From, TranslateTransform Transform)> _animations = [];
    private readonly Stopwatch _animationClock = new();
    private bool _animating;

    // Dónde se veía cada nodo antes de un cambio que la vista provoca ella misma (soltar un arrastre).
    private Dictionary<Guid, Point>? _displayedBeforeChange;

    /// <summary>Esquina superior izquierda con que se ve ahora cada nodo (con el arrastre y la animación en curso).</summary>
    private Dictionary<Guid, Point> CaptureDisplayed()
    {
        var result = new Dictionary<Guid, Point>(_visuals.Count);
        foreach (var (id, visual) in _visuals)
        {
            var point = visual.Bounds.TopLeft + AnimationOffset(id);
            if (_dragSet.Contains(id))
            {
                point += _dragDelta;
            }

            result[id] = point;
        }

        return result;
    }

    /// <summary>Desplazamiento de la animación en curso de un nodo; cero si no se está animando.</summary>
    private Vector AnimationOffset(Guid nodeId) =>
        _animations.TryGetValue(nodeId, out var animation) ? new Vector(animation.Transform.X, animation.Transform.Y) : default;

    /// <summary>
    /// Empieza a animar los nodos que se ven en un sitio distinto del que tenían: cada uno sale de
    /// <paramref name="displayed"/> y llega a su posición actual. Sustituye a la animación en curso.
    /// </summary>
    private void AnimateFrom(Dictionary<Guid, Point> displayed)
    {
        StopAnimations();
        if (!SystemParameters.ClientAreaAnimation || _gesture == Gesture.NodeDrag)
        {
            RedrawConnectors();
            return;
        }

        foreach (var (id, visual) in _visuals)
        {
            if (!displayed.TryGetValue(id, out var before))
            {
                continue;
            }

            var offset = before - visual.Bounds.TopLeft;
            if (Math.Abs(offset.X) < AnimationThreshold && Math.Abs(offset.Y) < AnimationThreshold)
            {
                continue;
            }

            var transform = new TranslateTransform(offset.X, offset.Y);
            visual.Transform = transform;
            _animations[id] = (offset, transform);
        }

        if (_animations.Count > 0)
        {
            _animationClock.Restart();
            CompositionTarget.Rendering += OnAnimationFrame;
            _animating = true;
        }

        RedrawConnectors();
    }

    private void OnAnimationFrame(object? sender, EventArgs e)
    {
        var t = Math.Min(1, _animationClock.Elapsed.TotalMilliseconds / AnimationMilliseconds);

        // Salida suave (cúbica): rápido al principio y frenando al llegar.
        var remaining = Math.Pow(1 - t, 3);
        foreach (var (from, transform) in _animations.Values)
        {
            transform.X = from.X * remaining;
            transform.Y = from.Y * remaining;
        }

        if (t >= 1)
        {
            StopAnimations();
        }

        RedrawConnectors();
    }

    /// <summary>Termina la animación en curso: los nodos quedan en su sitio.</summary>
    private void StopAnimations()
    {
        foreach (var (id, animation) in _animations)
        {
            if (_visuals.TryGetValue(id, out var visual) && ReferenceEquals(visual.Transform, animation.Transform))
            {
                visual.Transform = null;
            }
        }

        _animations.Clear();
        if (_animating)
        {
            CompositionTarget.Rendering -= OnAnimationFrame;
            _animating = false;
        }
    }
}
