namespace SGMM.Core.Styles;

/// <summary>Tema (claro u oscuro) de los menús, barras y paneles de la aplicación.</summary>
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
    /// <summary>Si la cuadrícula se dibuja sobre el fondo del lienzo.</summary>
    public bool IsVisible { get; init; }

    /// <summary>Separación entre líneas en unidades lógicas.</summary>
    public double Spacing { get; init; } = 20;

    /// <summary>Color de las líneas.</summary>
    public ColorRgba Color { get; init; } = new(220, 220, 220);

    /// <summary>Si los elementos se ajustan a la cuadrícula al moverlos. Reservado para una versión futura.</summary>
    public bool SnapToGrid { get; init; }
}

/// <summary>
/// Configuración general del mapa: fondo del lienzo (color y, opcionalmente, cuadrícula), tema de la
/// interfaz y color con el que se resaltan los nodos seleccionados.
/// </summary>
public sealed record GeneralSettings
{
    /// <summary>Color de selección predeterminado (naranja).</summary>
    public static readonly ColorRgba DefaultSelectionColor = new(242, 140, 40);

    /// <summary>Color de fondo del lienzo.</summary>
    public ColorRgba Background { get; init; } = ColorRgba.White;

    /// <summary>Cuadrícula.</summary>
    public GridSettings Grid { get; init; } = new();

    /// <summary>Tema claro u oscuro de la interfaz.</summary>
    public MenuTheme MenuTheme { get; init; } = MenuTheme.System;

    /// <summary>Color del resalte de los nodos seleccionados.</summary>
    public ColorRgba SelectionColor { get; init; } = DefaultSelectionColor;
}
