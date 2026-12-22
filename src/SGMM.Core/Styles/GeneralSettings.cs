namespace SGMM.Core.Styles;

/// <summary>Tema de los menús y paneles de la aplicación.</summary>
public enum MenuTheme
{
    /// <summary>Sigue la configuración de Windows.</summary>
    System,

    /// <summary>Claro.</summary>
    Light,

    /// <summary>Oscuro.</summary>
    Dark,
}

/// <summary>Configuración de la cuadrícula del lienzo.</summary>
public sealed record GridSettings
{
    /// <summary>Si la cuadrícula se dibuja.</summary>
    public bool IsVisible { get; init; }

    /// <summary>Separación entre líneas en unidades lógicas.</summary>
    public double Spacing { get; init; } = 20;

    /// <summary>Color de las líneas.</summary>
    public ColorRgba Color { get; init; } = new(220, 220, 220);

    /// <summary>Si los elementos se ajustan a la cuadrícula al moverlos.</summary>
    public bool SnapToGrid { get; init; }
}

/// <summary>
/// Ajustes generales de presentación: fondo, cuadrícula y tema de menús.
/// Por ahora es solo un contenedor de datos.
/// </summary>
public sealed record GeneralSettings
{
    /// <summary>Color de fondo del lienzo.</summary>
    public ColorRgba Background { get; init; } = ColorRgba.White;

    /// <summary>Cuadrícula.</summary>
    public GridSettings Grid { get; init; } = new();

    /// <summary>Tema de menús.</summary>
    public MenuTheme MenuTheme { get; init; } = MenuTheme.System;
}
