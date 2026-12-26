using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace SGMM.App.Svg;

/// <summary>
/// Convierte los datos de un trazado SVG (el atributo <c>d</c> de <c>&lt;path&gt;</c>) en una geometría de WPF.
/// </summary>
/// <remarks>
/// <para>
/// Admite todas las órdenes de SVG 1.1 (<c>M L H V C S Q T A Z</c>, absolutas y relativas), la repetición
/// implícita de órdenes, los números pegados (<c>1-2</c>, <c>.5.5</c>) y los indicadores de arco sin
/// separador (<c>a1 1 0 011 1</c>). No usa <see cref="Geometry.Parse(string)"/> porque la sintaxis de WPF
/// no admite todas esas formas compactas.
/// </para>
/// <para>
/// Como pide la especificación de SVG, ante un error se conserva lo leído hasta él.
/// </para>
/// </remarks>
public static class SvgPathParser
{
    /// <summary>Convierte un trazado SVG en una geometría congelada.</summary>
    /// <param name="data">Datos del trazado.</param>
    /// <param name="fillRule">Regla de relleno (en SVG, por defecto <see cref="FillRule.Nonzero"/>).</param>
    /// <param name="filled">Si las figuras se rellenan cuando se dibujan con un pincel.</param>
    public static PathGeometry Parse(string? data, FillRule fillRule = FillRule.Nonzero, bool filled = true)
    {
        var geometry = new PathGeometry { FillRule = fillRule };
        if (!string.IsNullOrWhiteSpace(data))
        {
            new Reader(data, geometry.Figures, filled).Run();
        }

        geometry.Freeze();
        return geometry;
    }

    private ref struct Reader(string data, PathFigureCollection figures, bool filled)
    {
        private readonly string _data = data;
        private readonly PathFigureCollection _figures = figures;
        private readonly bool _filled = filled;
        private PathFigure? _figure;
        private int _position;
        private Point _current;
        private Point _start;
        private Point _lastControl;
        private char _lastCommand;

        public void Run()
        {
            char command = '\0';
            while (true)
            {
                SkipSeparators();
                if (_position >= _data.Length)
                {
                    return;
                }

                var c = _data[_position];
                if (char.IsAsciiLetter(c))
                {
                    if (_lastCommand == '\0' && c is not ('M' or 'm'))
                    {
                        // Un trazado tiene que empezar con M (especificación de SVG): si no, es un error.
                        return;
                    }

                    command = c;
                    _position++;
                }
                else if (command is '\0' or 'Z' or 'z')
                {
                    // Un número sin orden delante (o detrás de Z) es un error: se para aquí.
                    return;
                }

                if (!Execute(command))
                {
                    return;
                }

                // Tras un M, las parejas de coordenadas que siguen son líneas.
                command = command switch
                {
                    'M' => 'L',
                    'm' => 'l',
                    _ => command,
                };
            }
        }

        private bool Execute(char command)
        {
            var relative = char.IsAsciiLetterLower(command);
            var origin = relative ? _current : default;
            switch (char.ToUpperInvariant(command))
            {
                case 'M':
                {
                    if (!TryPoint(origin, out var p))
                    {
                        return false;
                    }

                    BeginFigure(p);
                    _current = _lastControl = p;
                    break;
                }

                case 'L':
                {
                    if (!TryPoint(origin, out var p))
                    {
                        return false;
                    }

                    LineTo(p);
                    break;
                }

                case 'H':
                {
                    if (!TryNumber(out var x))
                    {
                        return false;
                    }

                    LineTo(new Point(relative ? _current.X + x : x, _current.Y));
                    break;
                }

                case 'V':
                {
                    if (!TryNumber(out var y))
                    {
                        return false;
                    }

                    LineTo(new Point(_current.X, relative ? _current.Y + y : y));
                    break;
                }

                case 'C':
                {
                    if (!TryPoint(origin, out var c1) || !TryPoint(origin, out var c2) || !TryPoint(origin, out var p))
                    {
                        return false;
                    }

                    CubicTo(c1, c2, p);
                    break;
                }

                case 'S':
                {
                    if (!TryPoint(origin, out var c2) || !TryPoint(origin, out var p))
                    {
                        return false;
                    }

                    var c1 = char.ToUpperInvariant(_lastCommand) is 'C' or 'S' ? Reflect(_lastControl) : _current;
                    CubicTo(c1, c2, p);
                    break;
                }

                case 'Q':
                {
                    if (!TryPoint(origin, out var c) || !TryPoint(origin, out var p))
                    {
                        return false;
                    }

                    QuadraticTo(c, p);
                    break;
                }

                case 'T':
                {
                    if (!TryPoint(origin, out var p))
                    {
                        return false;
                    }

                    var c = char.ToUpperInvariant(_lastCommand) is 'Q' or 'T' ? Reflect(_lastControl) : _current;
                    QuadraticTo(c, p);
                    break;
                }

                case 'A':
                {
                    if (!TryNumber(out var rx) || !TryNumber(out var ry) || !TryNumber(out var rotation)
                        || !TryFlag(out var largeArc) || !TryFlag(out var sweep) || !TryPoint(origin, out var p))
                    {
                        return false;
                    }

                    // Un arco con radio nulo es una recta (especificación de SVG).
                    Add(rx == 0 || ry == 0
                        ? new LineSegment(p, isStroked: true)
                        : new ArcSegment(p, new Size(Math.Abs(rx), Math.Abs(ry)), rotation, largeArc, sweep ? SweepDirection.Clockwise : SweepDirection.Counterclockwise, isStroked: true));
                    _current = _lastControl = p;
                    break;
                }

                case 'Z':
                {
                    if (_figure is not null)
                    {
                        // La siguiente orden de dibujo empieza otra figura desde el mismo inicio.
                        _figure.IsClosed = true;
                        _figure = null;
                    }

                    _current = _lastControl = _start;
                    break;
                }

                default:
                    return false;
            }

            _lastCommand = command;
            return true;
        }

        private void BeginFigure(Point start)
        {
            _figure = new PathFigure { StartPoint = start, IsFilled = _filled };
            _figures.Add(_figure);
            _start = start;
        }

        private void Add(PathSegment segment)
        {
            if (_figure is null)
            {
                BeginFigure(_current);
            }

            _figure!.Segments.Add(segment);
        }

        private void LineTo(Point p)
        {
            Add(new LineSegment(p, isStroked: true));
            _current = _lastControl = p;
        }

        private void CubicTo(Point c1, Point c2, Point p)
        {
            Add(new BezierSegment(c1, c2, p, isStroked: true));
            _lastControl = c2;
            _current = p;
        }

        private void QuadraticTo(Point c, Point p)
        {
            Add(new QuadraticBezierSegment(c, p, isStroked: true));
            _lastControl = c;
            _current = p;
        }

        private readonly Point Reflect(Point control) => new((2 * _current.X) - control.X, (2 * _current.Y) - control.Y);

        private bool TryPoint(Point origin, out Point point)
        {
            if (TryNumber(out var x) && TryNumber(out var y))
            {
                point = new Point(origin.X + x, origin.Y + y);
                return true;
            }

            point = default;
            return false;
        }

        private bool TryFlag(out bool flag)
        {
            SkipSeparators();
            if (_position < _data.Length && _data[_position] is '0' or '1')
            {
                flag = _data[_position] == '1';
                _position++;
                return true;
            }

            flag = false;
            return false;
        }

        private bool TryNumber(out double value)
        {
            SkipSeparators();
            var start = _position;
            var i = _position;
            if (i < _data.Length && _data[i] is '+' or '-')
            {
                i++;
            }

            var digits = 0;
            while (i < _data.Length && char.IsAsciiDigit(_data[i]))
            {
                i++;
                digits++;
            }

            if (i < _data.Length && _data[i] == '.')
            {
                i++;
                while (i < _data.Length && char.IsAsciiDigit(_data[i]))
                {
                    i++;
                    digits++;
                }
            }

            if (digits == 0)
            {
                value = 0;
                return false;
            }

            if (i < _data.Length && _data[i] is 'e' or 'E')
            {
                var exponent = i + 1;
                if (exponent < _data.Length && _data[exponent] is '+' or '-')
                {
                    exponent++;
                }

                if (exponent < _data.Length && char.IsAsciiDigit(_data[exponent]))
                {
                    i = exponent;
                    while (i < _data.Length && char.IsAsciiDigit(_data[i]))
                    {
                        i++;
                    }
                }
            }

            _position = i;
            return double.TryParse(_data.AsSpan(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture, out value) && double.IsFinite(value);
        }

        private void SkipSeparators()
        {
            while (_position < _data.Length && (char.IsWhiteSpace(_data[_position]) || _data[_position] == ','))
            {
                _position++;
            }
        }
    }
}
