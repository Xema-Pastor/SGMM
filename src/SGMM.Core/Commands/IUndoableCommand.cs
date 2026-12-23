namespace SGMM.Core.Commands;

/// <summary>
/// Cambio del mapa que se puede deshacer. Es la única vía para modificar el modelo desde fuera de Core.
/// </summary>
/// <remarks>
/// Los comandos se ejecutan a través de <see cref="UndoRedoStack"/>, que garantiza el orden:
/// <see cref="Undo"/> solo se llama justo después de <see cref="Execute"/>, y <see cref="Execute"/>
/// se vuelve a llamar (rehacer) justo después de <see cref="Undo"/>. Cada comando deja el modelo
/// exactamente como estaba antes.
/// </remarks>
public interface IUndoableCommand
{
    /// <summary>Descripción breve para la interfaz (por ejemplo, «Mover nodos»).</summary>
    string Description { get; }

    /// <summary>Aplica el cambio. También se usa para rehacer.</summary>
    void Execute();

    /// <summary>Deshace el cambio.</summary>
    void Undo();
}
