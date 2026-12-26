using System.Globalization;
using SGMM.App.Mvvm;
using SGMM.App.Services;
using SGMM.Core.Styles;

namespace SGMM.App.ViewModels;

/// <summary>Color de la paleta rápida del selector de color.</summary>
/// <param name="Color">Color.</param>
/// <param name="Name">Nombre para la ayuda emergente.</param>
public sealed record ColorSwatch(ColorRgba Color, string Name);

/// <summary>
/// Propiedad de color editable: paleta rápida, código hexadecimal y diálogo de colores de Windows.
/// </summary>
public sealed class ColorPropertyViewModel : ObservableObject
{
    private readonly IDialogService _dialogs;
    private ColorRgba _color;
    private string _hex;
    private bool _hasError;

    /// <summary>Crea la propiedad.</summary>
    /// <param name="label">Nombre de la propiedad.</param>
    /// <param name="color">Color inicial.</param>
    /// <param name="dialogs">Diálogos (para el selector de Windows).</param>
    public ColorPropertyViewModel(string label, ColorRgba color, IDialogService dialogs)
    {
        ArgumentNullException.ThrowIfNull(dialogs);
        Label = label;
        _dialogs = dialogs;
        _color = color;
        _hex = Format(color);
        PickCommand = new RelayCommand(Pick);
        SelectSwatchCommand = new RelayCommand<ColorSwatch>(swatch =>
        {
            if (swatch is not null)
            {
                Color = swatch.Color;
            }
        });
    }

    /// <summary>Se lanza cuando cambia el color.</summary>
    public event EventHandler? Changed;

    /// <summary>Nombre de la propiedad.</summary>
    public string Label { get; }

    /// <summary>Colores de la paleta rápida.</summary>
    public static IReadOnlyList<ColorSwatch> Swatches { get; } =
    [
        new(ColorRgba.Transparent, "Sin color"),
        new(ColorRgba.White, "Blanco"),
        new(new ColorRgba(242, 242, 242), "Gris muy claro"),
        new(new ColorRgba(191, 191, 191), "Gris claro"),
        new(new ColorRgba(127, 127, 127), "Gris"),
        new(new ColorRgba(64, 64, 64), "Gris oscuro"),
        new(ColorRgba.Black, "Negro"),
        new(new ColorRgba(31, 41, 51), "Pizarra"),
        new(new ColorRgba(0, 84, 147), "Azul TYPSA"),
        new(new ColorRgba(0, 51, 92), "Azul marino"),
        new(new ColorRgba(51, 122, 214), "Azul"),
        new(new ColorRgba(222, 235, 247), "Azul claro"),
        new(new ColorRgba(0, 150, 136), "Verde azulado"),
        new(new ColorRgba(46, 158, 91), "Verde"),
        new(new ColorRgba(226, 240, 217), "Verde claro"),
        new(new ColorRgba(255, 192, 0), "Amarillo"),
        new(new ColorRgba(255, 242, 204), "Amarillo claro"),
        new(new ColorRgba(242, 140, 40), "Naranja"),
        new(new ColorRgba(251, 229, 214), "Naranja claro"),
        new(new ColorRgba(209, 52, 56), "Rojo"),
        new(new ColorRgba(250, 219, 216), "Rojo claro"),
        new(new ColorRgba(136, 23, 152), "Morado"),
        new(new ColorRgba(234, 222, 244), "Morado claro"),
        new(new ColorRgba(127, 149, 184), "Azul grisáceo"),
    ];

    /// <summary>Color.</summary>
    public ColorRgba Color
    {
        get => _color;
        set
        {
            if (SetProperty(ref _color, value))
            {
                _hex = Format(value);
                HasError = false;
                OnPropertyChanged(nameof(Hex));
                OnPropertyChanged(nameof(IsTransparent));
                Changed?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>Indica si el color es totalmente transparente («sin color»).</summary>
    public bool IsTransparent => _color.A == 0;

    /// <summary>
    /// Código del color: <c>#RRGGBB</c>, o <c>#RRGGBBAA</c> si tiene transparencia. Un código no válido
    /// no cambia el color y activa <see cref="HasError"/>.
    /// </summary>
    public string Hex
    {
        get => _hex;
        set
        {
            if (!SetProperty(ref _hex, value ?? string.Empty))
            {
                return;
            }

            if (TryParse(_hex, out var color))
            {
                HasError = false;
                if (SetProperty(ref _color, color, nameof(Color)))
                {
                    OnPropertyChanged(nameof(IsTransparent));
                    Changed?.Invoke(this, EventArgs.Empty);
                }
            }
            else
            {
                HasError = true;
            }
        }
    }

    /// <summary>Indica si el código escrito no es un color válido.</summary>
    public bool HasError
    {
        get => _hasError;
        private set => SetProperty(ref _hasError, value);
    }

    /// <summary>Abre el selector de colores de Windows.</summary>
    public RelayCommand PickCommand { get; }

    /// <summary>Elige un color de la paleta rápida.</summary>
    public RelayCommand<ColorSwatch> SelectSwatchCommand { get; }

    /// <summary>Convierte un código <c>#RRGGBB</c> o <c>#RRGGBBAA</c> (con o sin almohadilla) en un color.</summary>
    /// <param name="text">Código.</param>
    /// <param name="color">Color, si el código es válido.</param>
    public static bool TryParse(string? text, out ColorRgba color)
    {
        color = default;
        var hex = (text ?? string.Empty).Trim().TrimStart('#');
        if ((hex.Length != 6 && hex.Length != 8)
            || !uint.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var value))
        {
            return false;
        }

        if (hex.Length == 6)
        {
            value = (value << 8) | 0xFF;
        }

        color = new ColorRgba((byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value);
        return true;
    }

    /// <summary>Código de un color: <c>#RRGGBB</c>, o <c>#RRGGBBAA</c> si no es opaco.</summary>
    /// <param name="color">Color.</param>
    public static string Format(ColorRgba color) => color.A == 255 ? color.ToHex()[..7] : color.ToHex();

    private void Pick()
    {
        if (_dialogs.PickColor(Color) is { } picked)
        {
            Color = picked;
        }
    }
}
