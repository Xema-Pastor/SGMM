namespace SGMM.Layout;

/// <summary>
/// Contorno de un conjunto de rectángulos visto desde un lado: función escalonada que da, para cada
/// profundidad, el borde más exterior (el mínimo del lado izquierdo o el máximo del derecho).
/// </summary>
/// <remarks>
/// <para>
/// Es la estructura de Reingold-Tilford generalizada a nodos de tamaños distintos: en lugar de un valor
/// por nivel, guarda tramos <c>[Start, End)</c> de profundidad, ordenados y sin solaparse, que pueden dejar
/// huecos donde no hay ningún rectángulo.
/// </para>
/// <para>Es inmutable; los desplazamientos se pasan como parámetro para no copiar los tramos.</para>
/// </remarks>
internal sealed class Contour
{
    private readonly Segment[] _segments;

    private Contour(Segment[] segments) => _segments = segments;

    /// <summary>Número de tramos.</summary>
    public int Count => _segments.Length;

    /// <summary>Contorno de un solo rectángulo: el valor <paramref name="value"/> entre las dos profundidades.</summary>
    public static Contour Box(double start, double end, double value) =>
        new(end > start ? [new Segment(start, end, value)] : []);

    /// <summary>
    /// Une dos contornos desplazados: donde solo hay uno, su valor; donde hay los dos, el mínimo (lado
    /// izquierdo) o el máximo (lado derecho).
    /// </summary>
    public static Contour Merge(Contour a, double offsetA, Contour b, double offsetB, bool takeMax)
    {
        if (a.Count == 0)
        {
            return Shifted(b, offsetB);
        }

        if (b.Count == 0)
        {
            return Shifted(a, offsetA);
        }

        var cuts = new List<double>((a.Count + b.Count) * 2);
        foreach (var s in a._segments)
        {
            cuts.Add(s.Start);
            cuts.Add(s.End);
        }

        foreach (var s in b._segments)
        {
            cuts.Add(s.Start);
            cuts.Add(s.End);
        }

        cuts.Sort();
        var result = new List<Segment>(cuts.Count);
        int ia = 0, ib = 0;
        for (var i = 0; i + 1 < cuts.Count; i++)
        {
            var from = cuts[i];
            var to = cuts[i + 1];
            if (to <= from)
            {
                continue;
            }

            var middle = (from + to) / 2;
            var va = ValueAt(a, ref ia, middle, offsetA);
            var vb = ValueAt(b, ref ib, middle, offsetB);
            double? value = (va, vb) switch
            {
                (double x, double y) => takeMax ? Math.Max(x, y) : Math.Min(x, y),
                (double x, null) => x,
                (null, double y) => y,
                _ => null,
            };

            if (value is not double v)
            {
                continue;
            }

            if (result.Count > 0 && result[^1].End == from && result[^1].Value == v)
            {
                result[^1] = result[^1] with { End = to };
            }
            else
            {
                result.Add(new Segment(from, to, v));
            }
        }

        return new Contour([.. result]);
    }

    /// <summary>
    /// Distancia mínima entre el origen de un conjunto A (a la izquierda) y el de un conjunto B (a la
    /// derecha) para que no se solapen: el máximo, en las profundidades que comparten, del lado derecho de
    /// A menos el lado izquierdo de B. Si no comparten ninguna profundidad, <see cref="double.NegativeInfinity"/>.
    /// </summary>
    public static double Separation(Contour rightOfA, Contour leftOfB)
    {
        var result = double.NegativeInfinity;
        int i = 0, j = 0;
        var a = rightOfA._segments;
        var b = leftOfB._segments;
        while (i < a.Length && j < b.Length)
        {
            var start = Math.Max(a[i].Start, b[j].Start);
            var end = Math.Min(a[i].End, b[j].End);
            if (end > start)
            {
                result = Math.Max(result, a[i].Value - b[j].Value);
            }

            if (a[i].End <= b[j].End)
            {
                i++;
            }
            else
            {
                j++;
            }
        }

        return result;
    }

    /// <summary>Valor mínimo y máximo de todos los tramos; (0, 0) si está vacío.</summary>
    public (double Min, double Max) Range()
    {
        if (_segments.Length == 0)
        {
            return (0, 0);
        }

        double min = double.PositiveInfinity, max = double.NegativeInfinity;
        foreach (var s in _segments)
        {
            min = Math.Min(min, s.Value);
            max = Math.Max(max, s.Value);
        }

        return (min, max);
    }

    private static Contour Shifted(Contour contour, double offset) =>
        offset == 0 ? contour : new Contour([.. contour._segments.Select(s => s with { Value = s.Value + offset })]);

    /// <summary>Valor en una profundidad que crece entre llamadas sucesivas (el índice avanza).</summary>
    private static double? ValueAt(Contour contour, ref int index, double depth, double offset)
    {
        var segments = contour._segments;
        while (index < segments.Length && segments[index].End <= depth)
        {
            index++;
        }

        return index < segments.Length && segments[index].Start <= depth ? segments[index].Value + offset : null;
    }

    private readonly record struct Segment(double Start, double End, double Value);
}
