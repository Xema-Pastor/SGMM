namespace SGMM.Persistence;

/// <summary>
/// Aviso de la lectura tolerante: el archivo tenía algo que no se reconoce o que no es coherente,
/// y se ha ignorado o corregido sin perder el resto del contenido.
/// </summary>
/// <param name="Part">Parte del paquete a la que se refiere (por ejemplo, <c>map.xml</c>).</param>
/// <param name="Message">Descripción para el usuario.</param>
public sealed record TmmWarning(string Part, string Message)
{
    /// <summary>Texto <c>parte: mensaje</c>.</summary>
    public override string ToString() => $"{Part}: {Message}";
}

/// <summary>Resultado de abrir un archivo <c>.tmm</c>.</summary>
/// <param name="Document">Contenido leído.</param>
/// <param name="FileVersion">Versión del formato con la que se guardó el archivo.</param>
/// <param name="Warnings">Avisos de la lectura tolerante; vacío si el archivo estaba completo y era coherente.</param>
public sealed record TmmLoadResult(TmmDocument Document, FormatVersion FileVersion, IReadOnlyList<TmmWarning> Warnings);

/// <summary>Motivo por el que no se puede abrir un archivo <c>.tmm</c>.</summary>
public enum TmmErrorKind
{
    /// <summary>No es un paquete ZIP, está dañado o una parte XML no se puede leer.</summary>
    Corrupt = 0,

    /// <summary>Falta una parte obligatoria (<c>manifest.xml</c> o <c>map.xml</c>).</summary>
    MissingPart = 1,

    /// <summary>La versión del formato no se reconoce o no se puede convertir a la actual.</summary>
    UnsupportedVersion = 2,
}

/// <summary>Error que impide abrir un archivo <c>.tmm</c>.</summary>
public sealed class TmmFormatException : Exception
{
    /// <summary>Crea la excepción.</summary>
    /// <param name="kind">Motivo.</param>
    /// <param name="message">Descripción para el usuario.</param>
    /// <param name="innerException">Excepción original, si la hay.</param>
    public TmmFormatException(TmmErrorKind kind, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        Kind = kind;
    }

    /// <summary>Motivo.</summary>
    public TmmErrorKind Kind { get; }
}
