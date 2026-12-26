using System.Collections.ObjectModel;

namespace SGMM.Core.Model;

/// <summary>
/// Agrupación visual de nodos.
/// </summary>
/// <remarks>
/// Un grupo nunca está vacío: si pierde todos sus nodos, el mapa lo elimina. Un nodo pertenece como
/// mucho a un grupo.
/// </remarks>
public sealed class Group
{
    private readonly List<Guid> _memberIds;

    internal Group(Guid id, IEnumerable<Guid> memberIds, string groupTypeId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(groupTypeId);
        Id = id;
        _memberIds = [.. memberIds];
        GroupTypeId = groupTypeId;
        MemberIds = new ReadOnlyCollection<Guid>(_memberIds);
    }

    /// <summary>Identificador único.</summary>
    public Guid Id { get; }

    /// <summary>Ids de los nodos miembros, en orden.</summary>
    public IReadOnlyList<Guid> MemberIds { get; }

    /// <summary>Id de su estilo (<see cref="Styles.GroupType"/>) en la paleta del mapa.</summary>
    public string GroupTypeId { get; internal set; }

    /// <summary>
    /// Título visible del grupo; vacío si no tiene. Su aspecto (letra, tamaño, color y negrita) lo
    /// decide el tipo de grupo.
    /// </summary>
    public string Title
    {
        get;
        internal set => field = value ?? throw new ArgumentNullException(nameof(value));
    } = string.Empty;

    /// <summary>Lista modificable de miembros, solo para Core.</summary>
    internal List<Guid> MemberList => _memberIds;
}
