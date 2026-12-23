namespace SGMM.App.Shortcuts;

/// <summary>Datos de un evento que pide ejecutar el atajo de una combinación.</summary>
/// <param name="chord">Combinación.</param>
public sealed class KeyChordEventArgs(KeyChord chord) : EventArgs
{
    /// <summary>Combinación.</summary>
    public KeyChord Chord { get; } = chord;
}
