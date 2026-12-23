namespace SGMM.App.Shortcuts;

/// <summary>
/// Mapa de atajos: qué combinaciones tiene asignadas cada comando del registro.
/// </summary>
/// <remarks>
/// Una misma combinación nunca está asignada a dos comandos: al asignarla a uno se le quita al que la
/// tuviera. Un comando puede tener varias combinaciones (por ejemplo, Rehacer: Ctrl+Y y Ctrl+Mayús+Z);
/// la primera es la que se muestra en los menús.
/// </remarks>
public sealed class KeyMap
{
    private readonly Dictionary<string, List<KeyChord>> _chords = new(StringComparer.Ordinal);

    /// <summary>Crea el mapa con los atajos por defecto del registro.</summary>
    /// <param name="registry">Registro de comandos.</param>
    public KeyMap(CommandRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        Registry = registry;
        foreach (var definition in registry.All)
        {
            _chords[definition.Id] = [.. definition.Defaults];
        }
    }

    /// <summary>Se lanza cuando cambia cualquier atajo.</summary>
    public event EventHandler? Changed;

    /// <summary>Registro de comandos.</summary>
    public CommandRegistry Registry { get; }

    /// <summary>Atajos del comando, el principal primero.</summary>
    /// <param name="commandId">Comando.</param>
    /// <exception cref="KeyNotFoundException">Si el comando no existe.</exception>
    public IReadOnlyList<KeyChord> GetChords(string commandId) => ChordsOf(commandId);

    /// <summary>Atajo principal del comando para mostrarlo («Ctrl+D»); vacío si no tiene.</summary>
    /// <param name="commandId">Comando.</param>
    /// <exception cref="KeyNotFoundException">Si el comando no existe.</exception>
    public string GetDisplayText(string commandId)
    {
        var chords = ChordsOf(commandId);
        return chords.Count > 0 ? chords[0].ToDisplayString() : string.Empty;
    }

    /// <summary>Comando que tiene asignada la combinación; <see langword="null"/> si ninguno.</summary>
    /// <param name="chord">Combinación.</param>
    public string? FindCommand(KeyChord chord)
    {
        foreach (var definition in Registry.All)
        {
            if (_chords[definition.Id].Contains(chord))
            {
                return definition.Id;
            }
        }

        return null;
    }

    /// <summary>Indica si los atajos del comando son distintos de los de por defecto.</summary>
    /// <param name="commandId">Comando.</param>
    /// <exception cref="KeyNotFoundException">Si el comando no existe.</exception>
    public bool IsCustomized(string commandId) => !ChordsOf(commandId).SequenceEqual(Registry.Get(commandId).Defaults);

    /// <summary>
    /// Asigna una combinación a un comando y se la quita al comando que la tuviera.
    /// </summary>
    /// <param name="commandId">Comando.</param>
    /// <param name="chord">Combinación.</param>
    /// <param name="replace">
    /// <see langword="true"/> para que sea su único atajo; <see langword="false"/> para añadirla a los
    /// que ya tiene, como alternativa.
    /// </param>
    /// <returns>Comando al que se le ha quitado la combinación; <see langword="null"/> si no la tenía ninguno.</returns>
    /// <exception cref="KeyNotFoundException">Si el comando no existe.</exception>
    /// <exception cref="ArgumentException">Si la combinación no se puede asignar (véase <see cref="KeyChord.ReservedReason"/>).</exception>
    public string? Assign(string commandId, KeyChord chord, bool replace)
    {
        var chords = ChordsOf(commandId);
        if (chord.ReservedReason is { } reason)
        {
            throw new ArgumentException(reason, nameof(chord));
        }

        var previous = FindCommand(chord);
        if (previous is not null && previous != commandId)
        {
            _chords[previous].Remove(chord);
        }

        if (replace)
        {
            chords.Clear();
            chords.Add(chord);
        }
        else if (!chords.Contains(chord))
        {
            chords.Add(chord);
        }

        OnChanged();
        return previous == commandId ? null : previous;
    }

    /// <summary>Quita todos los atajos del comando.</summary>
    /// <param name="commandId">Comando.</param>
    /// <exception cref="KeyNotFoundException">Si el comando no existe.</exception>
    public void Clear(string commandId)
    {
        var chords = ChordsOf(commandId);
        if (chords.Count > 0)
        {
            chords.Clear();
            OnChanged();
        }
    }

    /// <summary>
    /// Vuelve a poner los atajos por defecto del comando. Si otro comando tiene ahora alguno de ellos,
    /// se le quita.
    /// </summary>
    /// <param name="commandId">Comando.</param>
    /// <returns>Comandos a los que se les ha quitado algún atajo.</returns>
    /// <exception cref="KeyNotFoundException">Si el comando no existe.</exception>
    public IReadOnlyList<string> Reset(string commandId)
    {
        var chords = ChordsOf(commandId);
        var losers = new List<string>();
        foreach (var chord in Registry.Get(commandId).Defaults)
        {
            if (FindCommand(chord) is { } other && other != commandId)
            {
                _chords[other].Remove(chord);
                if (!losers.Contains(other))
                {
                    losers.Add(other);
                }
            }
        }

        chords.Clear();
        chords.AddRange(Registry.Get(commandId).Defaults);
        OnChanged();
        return losers;
    }

    /// <summary>Vuelve a poner los atajos por defecto de todos los comandos.</summary>
    public void ResetAll()
    {
        foreach (var definition in Registry.All)
        {
            _chords[definition.Id] = [.. definition.Defaults];
        }

        OnChanged();
    }

    /// <summary>Atajos de los comandos que no tienen los de por defecto, en el orden del registro.</summary>
    public IReadOnlyList<KeyValuePair<string, IReadOnlyList<KeyChord>>> GetCustomizations() =>
        [.. Registry.All
            .Where(d => IsCustomized(d.Id))
            .Select(d => KeyValuePair.Create(d.Id, (IReadOnlyList<KeyChord>)[.. _chords[d.Id]]))];

    /// <summary>
    /// Parte de los atajos por defecto y aplica los cambios guardados. Se ignoran los comandos que no
    /// existen y las combinaciones reservadas. Si una combinación cambiada coincide con un atajo por
    /// defecto de otro comando, gana la cambiada; si dos comandos cambiados la repiten, se queda con el
    /// primero del registro.
    /// </summary>
    /// <param name="customizations">Atajos de cada comando cambiado.</param>
    public void Load(IEnumerable<KeyValuePair<string, IReadOnlyList<KeyChord>>> customizations)
    {
        ArgumentNullException.ThrowIfNull(customizations);
        var custom = new Dictionary<string, List<KeyChord>>(StringComparer.Ordinal);
        foreach (var (id, chords) in customizations)
        {
            if (Registry.Find(id) is not null)
            {
                custom[id] = [.. chords.Where(c => c.ReservedReason is null).Distinct()];
            }
        }

        var taken = new HashSet<KeyChord>();
        foreach (var definition in Registry.All)
        {
            if (custom.TryGetValue(definition.Id, out var chords))
            {
                chords.RemoveAll(c => !taken.Add(c));
            }
        }

        foreach (var definition in Registry.All)
        {
            _chords[definition.Id] = custom.TryGetValue(definition.Id, out var chords)
                ? chords
                : [.. definition.Defaults.Where(c => !taken.Contains(c))];
        }

        OnChanged();
    }

    /// <summary>Copia independiente del mapa (por ejemplo, para editarla y aceptar o cancelar).</summary>
    public KeyMap Clone()
    {
        var copy = new KeyMap(Registry);
        copy.CopyFrom(this);
        return copy;
    }

    /// <summary>Toma los atajos de otro mapa del mismo registro.</summary>
    /// <param name="other">Mapa de origen.</param>
    /// <exception cref="ArgumentException">Si es de otro registro.</exception>
    public void CopyFrom(KeyMap other)
    {
        ArgumentNullException.ThrowIfNull(other);
        if (!ReferenceEquals(other.Registry, Registry))
        {
            throw new ArgumentException("El mapa es de otro registro de comandos.", nameof(other));
        }

        foreach (var definition in Registry.All)
        {
            _chords[definition.Id] = [.. other._chords[definition.Id]];
        }

        OnChanged();
    }

    private List<KeyChord> ChordsOf(string commandId)
    {
        ArgumentNullException.ThrowIfNull(commandId);
        return _chords.TryGetValue(commandId, out var chords) ? chords : throw new KeyNotFoundException($"No hay ningún comando «{commandId}».");
    }

    private void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
