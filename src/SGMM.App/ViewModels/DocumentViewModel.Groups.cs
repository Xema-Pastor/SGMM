using SGMM.App.Mvvm;
using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.App.ViewModels;

/// <summary>
/// Grupos y nodos de texto libres del documento.
/// </summary>
/// <remarks>
/// <para>
/// Un grupo seleccionado equivale a sus miembros en la selección de nodos, más su Id en
/// <see cref="SelectedGroupIds"/>: así mover, borrar o cambiar el tipo funcionan igual que con nodos.
/// </para>
/// <para>
/// Con doble clic se entra en un grupo (<see cref="EnteredGroupId"/>): sus miembros se seleccionan uno a
/// uno. Esc o un clic fuera del grupo salen de él.
/// </para>
/// </remarks>
public sealed partial class DocumentViewModel
{
    /// <summary>Texto de un nodo de texto recién insertado.</summary>
    public const string NewTextNodeText = "Texto";

    private readonly HashSet<Guid> _groupSelection = [];
    private Guid? _enteredGroupId;
    private IReadOnlyList<Option<string>> _groupTypeChoices = [];

    /// <summary>Agrupa la selección (Ctrl+G). Los grupos seleccionados o tocados se funden en el nuevo.</summary>
    public RelayCommand GroupCommand { get; }

    /// <summary>Deshace los grupos seleccionados, o aquel en el que se ha entrado (Ctrl+Mayús+G).</summary>
    public RelayCommand UngroupCommand { get; }

    /// <summary>Quita del grupo los nodos seleccionados.</summary>
    public RelayCommand RemoveFromGroupCommand { get; }

    /// <summary>Desenlaza los nodos seleccionados: pasan a estar libres en el lienzo.</summary>
    public RelayCommand DetachCommand { get; }

    /// <summary>Inserta un nodo de texto libre (Insertar &gt; Texto) y empieza a editarlo.</summary>
    public RelayCommand InsertTextCommand { get; }

    /// <summary>Quita el título del grupo seleccionado.</summary>
    public RelayCommand RemoveGroupTitleCommand { get; }

    /// <summary>
    /// Centro de la zona visible del lienzo, en coordenadas del lienzo. La vista lo actualiza; sirve para
    /// colocar el texto insertado desde el menú.
    /// </summary>
    public Point2D? ViewCenter { get; set; }

    /// <summary>Grupos seleccionados.</summary>
    public IReadOnlyCollection<Guid> SelectedGroupIds => _groupSelection;

    /// <summary>Indica si hay grupos seleccionados.</summary>
    public bool HasGroupSelection => _groupSelection.Count > 0;

    /// <summary>Grupo en el que se ha entrado con doble clic; <see langword="null"/> si no hay ninguno.</summary>
    public Guid? EnteredGroupId => _enteredGroupId;

    /// <summary>Grupo seleccionado si hay exactamente uno; <see langword="null"/> si no.</summary>
    public Group? SelectedGroup => _groupSelection.Count == 1 && Map.ContainsGroup(_groupSelection.First())
        ? Map.GetGroup(_groupSelection.First())
        : null;

    /// <summary>Indica si hay exactamente un grupo seleccionado (para el panel lateral).</summary>
    public bool HasSingleGroup => SelectedGroup is not null;

    /// <summary>
    /// Título del grupo seleccionado. Al asignarlo se cambia (se puede deshacer); un texto vacío quita el título.
    /// </summary>
    public string GroupTitle
    {
        get => SelectedGroup?.Title ?? string.Empty;
        set
        {
            if (SelectedGroup is not { } group)
            {
                return;
            }

            var title = (value ?? string.Empty).Trim();
            if (title != group.Title)
            {
                CancelEdit();
                History.Execute(new SetGroupTitleCommand(Map, group.Id, title));
            }
        }
    }

    /// <summary>Tipos de grupo de la paleta del mapa (Id y nombre).</summary>
    public IReadOnlyList<Option<string>> GroupTypeChoices
    {
        get => _groupTypeChoices;
        private set => SetProperty(ref _groupTypeChoices, value);
    }

    /// <summary>
    /// Tipo de los grupos seleccionados; <see langword="null"/> si no hay ninguno o tienen tipos distintos.
    /// Al asignarlo se cambia el tipo de todos (se puede deshacer).
    /// </summary>
    public string? SelectedGroupTypeId
    {
        get
        {
            var types = _groupSelection.Where(Map.ContainsGroup).Select(id => Map.GetGroup(id).GroupTypeId).Distinct().ToList();
            return types.Count == 1 ? types[0] : null;
        }

        set
        {
            // La lista desplegable escribe null al cambiar sus opciones: no es una petición del usuario.
            if (value is null || Map.Palette.FindGroupType(value) is null)
            {
                return;
            }

            var ids = _groupSelection.Where(id => Map.ContainsGroup(id) && Map.GetGroup(id).GroupTypeId != value).ToList();
            if (ids.Count > 0)
            {
                CancelEdit();
                History.Execute(new SetGroupTypeCommand(Map, ids, value));
            }
        }
    }

    /// <summary>Texto del panel lateral sobre los grupos.</summary>
    public string GroupHint => _groupSelection.Count switch
    {
        0 when _enteredGroupId is not null => "Está dentro de un grupo: los nodos se seleccionan uno a uno. Esc para salir.",
        0 => "Seleccione varios nodos y pulse Ctrl+G para agruparlos.",
        1 => "Doble clic en un miembro para editar el grupo por dentro. Ctrl+Mayús+G lo desagrupa.",
        var n => $"{n} grupos seleccionados.",
    };

    /// <summary>Indica si el grupo está seleccionado.</summary>
    /// <param name="groupId">Id del grupo.</param>
    public bool IsGroupSelected(Guid groupId) => _groupSelection.Contains(groupId);

    /// <summary>Selecciona solo el grupo indicado (y sus miembros).</summary>
    /// <param name="groupId">Id del grupo.</param>
    public void SelectGroupOnly(Guid groupId) => SelectGroupOnly(groupId, primaryId: null);

    /// <summary>Añade el grupo a la selección o lo quita si ya estaba (Ctrl+clic).</summary>
    /// <param name="groupId">Id del grupo.</param>
    public void ToggleGroupSelection(Guid groupId)
    {
        if (!Map.ContainsGroup(groupId))
        {
            return;
        }

        var group = Map.GetGroup(groupId);
        if (_enteredGroupId is not null && _enteredGroupId != groupId)
        {
            SetEnteredGroup(null);
        }

        _connectorSelection.Clear();
        if (_groupSelection.Remove(groupId))
        {
            _selection.ExceptWith(group.MemberIds);
            if (_primaryId is Guid p && !_selection.Contains(p))
            {
                _primaryId = _selection.Count > 0 ? _selection.Last() : null;
            }
        }
        else
        {
            _groupSelection.Add(groupId);
            _selection.UnionWith(group.MemberIds);
            _primaryId = group.MemberIds.Count > 0 ? group.MemberIds[0] : _primaryId;
        }

        OnSelectionChanged();
    }

    /// <summary>
    /// Entra en el grupo (doble clic) para editar sus miembros uno a uno, y selecciona el nodo indicado.
    /// </summary>
    /// <param name="groupId">Id del grupo.</param>
    /// <param name="nodeId">Miembro que queda seleccionado; <see langword="null"/> para no seleccionar ninguno.</param>
    public void EnterGroup(Guid groupId, Guid? nodeId = null)
    {
        if (!Map.ContainsGroup(groupId))
        {
            return;
        }

        CancelEdit();
        SetEnteredGroup(groupId);
        _groupSelection.Clear();
        _connectorSelection.Clear();
        _selection.Clear();
        _primaryId = null;
        if (nodeId is Guid id && Map.GetGroup(groupId).MemberIds.Contains(id))
        {
            _selection.Add(id);
            _primaryId = id;
        }

        OnSelectionChanged();
    }

    /// <summary>Sale del grupo en el que se había entrado y lo deja seleccionado (Esc).</summary>
    /// <returns><see langword="true"/> si se había entrado en un grupo.</returns>
    public bool ExitGroup()
    {
        if (_enteredGroupId is not Guid groupId)
        {
            return false;
        }

        SetEnteredGroup(null);
        if (Map.ContainsGroup(groupId))
        {
            SelectGroupOnly(groupId, primaryId: null);
        }
        else
        {
            OnSelectionChanged();
        }

        return true;
    }

    /// <summary>
    /// Inserta un nodo de texto libre centrado en el punto indicado y empieza a editarlo (doble clic en
    /// una zona vacía del lienzo).
    /// </summary>
    /// <param name="center">Centro del texto, en coordenadas del lienzo.</param>
    public void InsertTextAt(Point2D center)
    {
        CancelEdit();
        CancelReparentPick();
        SetEnteredGroup(null);
        var size = _measurer.SizeOfNewNode(Map, NewTextNodeText, MindMap.GetDefaultFloatingNodeTypeId(NodeKind.PlainText));
        var position = new Point2D(center.X - (size.Width / 2), center.Y - (size.Height / 2));
        var command = new AddFloatingNodeCommand(Map, NewTextNodeText, position);
        History.Execute(command);
        BeginEdit(command.CreatedNode!.Id);
        BringIntoViewRequested?.Invoke(this, command.CreatedNode.Id);
    }

    /// <summary>
    /// Abre el editor de tipos de grupo y aplica los cambios aceptados como un único paso de deshacer.
    /// </summary>
    /// <param name="options">Fuentes disponibles.</param>
    public void EditGroupTypes(StyleOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        CancelEdit();
        CancelReparentPick();
        var editor = new GroupTypesViewModel(Map, options, _dialogs, SelectedGroupTypeId);
        if (_dialogs.ShowGroupTypes(editor) && editor.BuildCommand() is { } command)
        {
            History.Execute(command);
        }
    }

    private Group? EnteredGroup => _enteredGroupId is Guid id && Map.ContainsGroup(id) ? Map.GetGroup(id) : null;

    /// <summary>Grupo que se selecciona entero al hacer clic en el nodo: el suyo, salvo que se haya entrado en él.</summary>
    private Group? UnitGroupOf(Guid nodeId) =>
        Map.GetGroupOf(nodeId) is { } group && group.Id != _enteredGroupId ? group : null;

    private void LeaveEnteredGroupUnlessMember(Guid nodeId)
    {
        if (EnteredGroup is { } entered && !entered.MemberIds.Contains(nodeId))
        {
            SetEnteredGroup(null);
        }
    }

    /// <returns><see langword="true"/> si ha cambiado.</returns>
    private bool SetEnteredGroup(Guid? groupId)
    {
        if (_enteredGroupId == groupId)
        {
            return false;
        }

        _enteredGroupId = groupId;
        OnPropertyChanged(nameof(EnteredGroupId));
        return true;
    }

    private void SelectGroupOnly(Guid groupId, Guid? primaryId)
    {
        if (!Map.ContainsGroup(groupId))
        {
            return;
        }

        var group = Map.GetGroup(groupId);
        if (_enteredGroupId is not null && _enteredGroupId != groupId)
        {
            SetEnteredGroup(null);
        }

        if (_groupSelection.Count == 1 && _groupSelection.Contains(groupId) && _connectorSelection.Count == 0
            && _selection.SetEquals(group.MemberIds) && (primaryId is null || primaryId == _primaryId))
        {
            return;
        }

        _connectorSelection.Clear();
        _groupSelection.Clear();
        _groupSelection.Add(groupId);
        _selection.Clear();
        _selection.UnionWith(group.MemberIds);
        _primaryId = primaryId is Guid p && _selection.Contains(p) ? p : group.MemberIds.FirstOrDefault();
        if (_selection.Count == 0)
        {
            _primaryId = null;
        }

        OnSelectionChanged();
    }

    /// <summary>
    /// Tras un cambio del mapa: quita los grupos que ya no existen y sincroniza los miembros de los que siguen.
    /// </summary>
    /// <returns>Número de cambios en la selección.</returns>
    private int PruneGroupSelection()
    {
        var changes = 0;
        if (_enteredGroupId is Guid entered && !Map.ContainsGroup(entered))
        {
            SetEnteredGroup(null);
            changes++;
        }

        changes += _groupSelection.RemoveWhere(id => !Map.ContainsGroup(id));
        foreach (var groupId in _groupSelection)
        {
            foreach (var member in Map.GetGroup(groupId).MemberIds)
            {
                if (!Map.IsHidden(member) && _selection.Add(member))
                {
                    changes++;
                }
            }
        }

        return changes;
    }

    private void OnGroupSelectionChanged()
    {
        OnPropertyChanged(nameof(HasGroupSelection));
        OnPropertyChanged(nameof(HasSingleGroup));
        OnPropertyChanged(nameof(GroupTitle));
        OnPropertyChanged(nameof(SelectedGroupTypeId));
        OnPropertyChanged(nameof(GroupHint));
    }

    private void RefreshGroupTypeChoices()
    {
        var choices = Map.Palette.GroupTypes.Select(t => new Option<string>(t.Id, t.Name)).ToList();
        if (!choices.SequenceEqual(GroupTypeChoices))
        {
            GroupTypeChoices = choices;
        }
    }

    private IReadOnlyList<Guid> UngroupTargets()
    {
        var targets = _groupSelection.Where(Map.ContainsGroup).ToList();
        if (_enteredGroupId is Guid entered && Map.ContainsGroup(entered) && !targets.Contains(entered))
        {
            targets.Add(entered);
        }

        return targets;
    }

    private void GroupSelection()
    {
        var groups = _groupSelection.Where(Map.ContainsGroup).ToList();
        if (!GroupNodesCommand.CanGroup(Map, _selection, groups))
        {
            return;
        }

        CancelEdit();
        CancelReparentPick();
        var command = new GroupNodesCommand(Map, [.. _selection], groups);
        SetEnteredGroup(null);
        History.Execute(command);
        SelectGroupOnly(command.CreatedGroup!.Id, _primaryId);
    }

    private void UngroupSelection()
    {
        var targets = UngroupTargets();
        if (targets.Count == 0)
        {
            return;
        }

        CancelEdit();
        CancelReparentPick();
        var members = targets.SelectMany(id => Map.GetGroup(id).MemberIds).ToList();
        SetEnteredGroup(null);
        History.Execute(new UngroupCommand(Map, targets));

        // Los miembros quedan seleccionados como nodos sueltos.
        _groupSelection.Clear();
        _connectorSelection.Clear();
        _selection.Clear();
        _selection.UnionWith(members.Where(Map.ContainsNode));
        _primaryId = _selection.Contains(_primaryId ?? Guid.Empty) ? _primaryId : _selection.FirstOrDefault();
        if (_selection.Count == 0)
        {
            _primaryId = null;
        }

        OnSelectionChanged();
    }

    private void RemoveSelectionFromGroup()
    {
        if (!SGMM.Core.Commands.RemoveFromGroupCommand.CanRemove(Map, _selection))
        {
            return;
        }

        CancelEdit();
        CancelReparentPick();
        var ids = _selection.Where(id => Map.GetGroupOf(id) is not null).ToList();
        History.Execute(new RemoveFromGroupCommand(Map, ids));

        // Los nodos quitados quedan seleccionados solos; si el grupo desaparece, se sale de él.
        _groupSelection.Clear();
        _connectorSelection.Clear();
        _selection.Clear();
        _selection.UnionWith(ids);
        _primaryId = ids[^1];
        if (EnteredGroup is null)
        {
            SetEnteredGroup(null);
        }

        OnSelectionChanged();
    }

    private void DetachSelection()
    {
        if (!DetachNodesCommand.CanDetach(Map, _selection))
        {
            return;
        }

        CancelEdit();
        CancelReparentPick();
        History.Execute(new DetachNodesCommand(Map, [.. _selection]));
    }

    private void InsertText()
    {
        Point2D center;
        if (ViewCenter is Point2D view)
        {
            center = view;
        }
        else
        {
            var root = Map.Root;
            var size = SizeOf(root);
            center = new Point2D(root.Position.X + (size.Width / 2), root.Position.Y + size.Height + 80);
        }

        InsertTextAt(center);
    }
}
