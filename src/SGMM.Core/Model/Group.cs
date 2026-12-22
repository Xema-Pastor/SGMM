using System.Collections.ObjectModel;

namespace SGMM.Core.Model;

/// <summary>
/// Agrupación visual de elementos del mapa (nodos o elementos libres).
/// </summary>
/// <remarks>Un grupo nunca está vacío: si pierde todos sus miembros, el mapa lo elimina.</remarks>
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

    /// <summary>Ids de los miembros, en orden.</summary>
    public IReadOnlyList<Guid> MemberIds { get; }

    /// <summary>Id del tipo visual (<see cref="Styles.GroupType"/>).</summary>
    public string GroupTypeId { get; internal set; }

    /// <summary>Lista modificable de miembros, solo para Core.</summary>
    internal List<Guid> MemberList => _memberIds;
}
