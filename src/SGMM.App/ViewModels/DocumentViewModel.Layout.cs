using System.Diagnostics.CodeAnalysis;
using SGMM.App.Mvvm;
using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Layout;

namespace SGMM.App.ViewModels;

/// <summary>
/// Disposición automática del documento (menú Disposición).
/// </summary>
/// <remarks>
/// <para>
/// Si el mapa o alguna de sus ramas tiene una disposición automática, después de cada cambio se
/// recolocan los nodos (<see cref="MapLayout.Arrange"/>) en el mismo paso de deshacer que el cambio:
/// deshacer devuelve el texto y las posiciones de antes a la vez.
/// </para>
/// <para>
/// Arrastrar un nodo en una disposición automática no lo fija donde se suelta: lo cambia de lugar
/// entre sus hermanos (<see cref="MapLayout.SiblingIndexForDrop"/>) y el mapa se recoloca. En el mapa
/// mental, soltar una rama principal al otro lado del nodo central la cambia de lado. En la disposición
/// libre, o en las ramas libres, el nodo se queda donde se suelta.
/// </para>
/// </remarks>
public sealed partial class DocumentViewModel
{
    // Diferencias de posición menores no cuentan como cambio (errores de redondeo).
    private const double PositionTolerance = 1e-6;

    /// <summary>Disposición del mapa, para el menú (con la actual marcada).</summary>
    public IReadOnlyList<LayoutChoice> LayoutChoices { get; private set; }

    /// <summary>
    /// Disposición de las ramas seleccionadas, para el menú: «Como el mapa» y las siete disposiciones.
    /// Está marcada la que tienen todas las ramas seleccionadas.
    /// </summary>
    public IReadOnlyList<LayoutChoice> BranchLayoutChoices { get; private set; }

    /// <summary>Cambia la disposición del mapa y lo reorganiza (parámetro: una de <see cref="LayoutChoices"/>).</summary>
    public RelayCommand<LayoutChoice> SetLayoutCommand { get; private set; }

    /// <summary>Cambia la disposición de las ramas seleccionadas (parámetro: una de <see cref="BranchLayoutChoices"/>).</summary>
    public RelayCommand<LayoutChoice> SetBranchLayoutCommand { get; private set; }

    /// <summary>Reorganiza el mapa ahora, equilibrando los lados del mapa mental.</summary>
    public RelayCommand ArrangeNowCommand { get; private set; }

    /// <summary>Abre el diálogo de la separación entre nodos.</summary>
    public RelayCommand LayoutSpacingCommand { get; private set; }

    /// <summary>Disposición del mapa.</summary>
    public LayoutKind LayoutKind => Map.Layout.Kind;

    /// <summary>Indica si mover un nodo a mano lo cambia de lugar entre sus hermanos en vez de dejarlo donde se suelta.</summary>
    public bool HasAutomaticLayout => MapLayout.HasAutomaticLayout(Map);

    /// <summary>Cambia la disposición del mapa y lo reorganiza en un único paso de deshacer.</summary>
    /// <param name="kind">Disposición.</param>
    /// <returns><see langword="true"/> si ha cambiado.</returns>
    public bool SetLayout(LayoutKind kind)
    {
        if (Map.Layout.Kind == kind || !Enum.IsDefined(kind))
        {
            return false;
        }

        CancelEdit();
        CancelReparentPick();
        var command = new SetLayoutSettingsCommand(Map, Map.Layout with { Kind = kind });
        using var transaction = History.BeginTransaction(command.Description);
        History.Execute(command);
        Relayout(balance: true);
        transaction.Commit();
        return true;
    }

    /// <summary>
    /// Cambia la disposición de las ramas seleccionadas (el nodo central no tiene rama propia) y
    /// recoloca el mapa, en un único paso de deshacer.
    /// </summary>
    /// <param name="kind">Disposición; <see langword="null"/> para que sigan la del mapa.</param>
    /// <returns><see langword="true"/> si ha cambiado alguna.</returns>
    public bool SetBranchLayout(LayoutKind? kind)
    {
        var targets = BranchLayoutTargets();
        if (!SGMM.Core.Commands.SetBranchLayoutCommand.WouldChange(Map, targets, kind))
        {
            return false;
        }

        CancelEdit();
        CancelReparentPick();
        var command = new SGMM.Core.Commands.SetBranchLayoutCommand(Map, targets, kind);
        using var transaction = History.BeginTransaction(command.Description);
        History.Execute(command);
        Relayout(balance: false);
        transaction.Commit();
        return true;
    }

    /// <summary>
    /// Reorganiza el mapa con su disposición, equilibrando los lados del mapa mental, en un único paso
    /// de deshacer. No hace nada si ya está colocado.
    /// </summary>
    /// <returns><see langword="true"/> si se ha movido algún nodo.</returns>
    public bool ArrangeNow()
    {
        if (!HasAutomaticLayout)
        {
            return false;
        }

        CancelEdit();
        CancelReparentPick();
        using var transaction = History.BeginTransaction("Reorganizar el mapa");
        var moved = Relayout(balance: true);
        transaction.Commit();
        return moved;
    }

    /// <summary>Abre el diálogo de la separación entre nodos y aplica la aceptada (se puede deshacer).</summary>
    public void EditLayoutSpacing()
    {
        CancelEdit();
        CancelReparentPick();
        var editor = new LayoutSpacingViewModel(Map.Layout);
        if (!_dialogs.ShowLayoutSpacing(editor) || editor.ToSettings() is not { } settings || settings == Map.Layout)
        {
            return;
        }

        var command = new SetLayoutSettingsCommand(Map, settings);
        using var transaction = History.BeginTransaction("Cambiar la separación entre nodos");
        History.Execute(command);
        Relayout(balance: false);
        transaction.Commit();
    }

    [MemberNotNull(nameof(LayoutChoices), nameof(BranchLayoutChoices), nameof(SetLayoutCommand),
        nameof(SetBranchLayoutCommand), nameof(ArrangeNowCommand), nameof(LayoutSpacingCommand))]
    private void InitializeLayout()
    {
        LayoutChoices = [.. LayoutChoice.Names.Select(n => new LayoutChoice(n.Kind, n.Name))];
        BranchLayoutChoices =
        [
            new LayoutChoice(null, "_Como el mapa"),
            .. LayoutChoice.Names.Select(n => new LayoutChoice(n.Kind, n.Name)),
        ];
        SetLayoutCommand = new RelayCommand<LayoutChoice>(
            choice => { if (choice?.Kind is { } kind) { SetLayout(kind); } },
            choice => choice?.Kind is not null);
        SetBranchLayoutCommand = new RelayCommand<LayoutChoice>(
            choice => { if (choice is not null) { SetBranchLayout(choice.Kind); } },
            choice => choice is not null && BranchLayoutTargets().Count > 0);
        ArrangeNowCommand = new RelayCommand(() => ArrangeNow(), () => HasAutomaticLayout);
        LayoutSpacingCommand = new RelayCommand(EditLayoutSpacing);
        RefreshLayoutChoices();
    }

    private void RefreshLayoutChoices()
    {
        foreach (var choice in LayoutChoices)
        {
            choice.IsChecked = choice.Kind == Map.Layout.Kind;
        }

        var targets = BranchLayoutTargets().Select(Map.GetNode).ToList();
        foreach (var choice in BranchLayoutChoices)
        {
            choice.IsChecked = targets.Count > 0 && targets.All(n => n.BranchLayout == choice.Kind);
        }

        OnPropertyChanged(nameof(LayoutKind));
        OnPropertyChanged(nameof(HasAutomaticLayout));
    }

    private List<Guid> BranchLayoutTargets() =>
        [.. _selection.Where(id => Map.TryGetNode(id, out var node) && !node.IsRoot)];

    /// <summary>
    /// Ejecuta un cambio del mapa. Si el mapa tiene alguna disposición automática, recoloca los nodos
    /// en el mismo paso de deshacer. Dentro de una transacción abierta solo ejecuta el comando: quien
    /// la abrió recoloca antes de confirmarla.
    /// </summary>
    private void Execute(IUndoableCommand command)
    {
        if (History.IsInTransaction || !HasAutomaticLayout)
        {
            History.Execute(command);
            return;
        }

        using var transaction = History.BeginTransaction(command.Description);
        History.Execute(command);
        Relayout(balance: false);
        transaction.Commit();
    }

    /// <summary>
    /// Mueve a la posición que da la disposición automática los nodos que no están en ella, con un
    /// único <see cref="MoveNodesCommand"/>. No hace nada si el mapa es libre.
    /// </summary>
    /// <param name="balance">Si se reparten de nuevo las ramas principales del mapa mental entre los dos lados.</param>
    /// <returns><see langword="true"/> si se ha movido algún nodo.</returns>
    private bool Relayout(bool balance)
    {
        if (!HasAutomaticLayout)
        {
            return false;
        }

        var changes = new Dictionary<Guid, Point2D>();
        foreach (var (id, position) in MapLayout.Arrange(Map, SizeOf, balance))
        {
            if (Map.TryGetNode(id, out var node)
                && (Math.Abs(node.Position.X - position.X) > PositionTolerance || Math.Abs(node.Position.Y - position.Y) > PositionTolerance))
            {
                changes[id] = position;
            }
        }

        if (changes.Count == 0)
        {
            return false;
        }

        History.Execute(new MoveNodesCommand(Map, changes));
        return true;
    }

    /// <summary>
    /// Mueve los nodos en una disposición automática: los que tienen padre con una disposición
    /// automática cambian de lugar entre sus hermanos según dónde se sueltan, y el mapa se recoloca.
    /// Si al final nada cambia (se soltaron en su sitio), no se añade ningún paso de deshacer.
    /// </summary>
    private void MoveNodesWithAutomaticLayout(IReadOnlyList<Guid> ids, IUndoableCommand move)
    {
        var positionsBefore = Map.Nodes.ToDictionary(n => n.Id, n => n.Position);
        var topLevel = DeleteNodesCommand.TopLevel(Map, ids);
        var parents = topLevel.Select(id => Map.GetNode(id).ParentId).OfType<Guid>().Distinct().ToList();
        var orderBefore = parents.ToDictionary(p => p, p => Map.GetChildren(p).Select(c => c.Id).ToList());

        using var transaction = History.BeginTransaction(move.Description);
        History.Execute(move);
        foreach (var id in topLevel)
        {
            var node = Map.GetNode(id);
            var center = new Rect2D(node.Position, SizeOf(node)).Center;
            if (node.ParentId is Guid parentId && MapLayout.SiblingIndexForDrop(Map, id, center, SizeOf) is int index)
            {
                History.Execute(new ReparentNodeCommand(Map, id, parentId, index));
            }
        }

        Relayout(balance: false);

        var unchanged = Map.Nodes.All(n => positionsBefore.TryGetValue(n.Id, out var before) && before == n.Position)
            && orderBefore.All(p => Map.GetChildren(p.Key).Select(c => c.Id).SequenceEqual(p.Value));
        if (unchanged)
        {
            // Al liberar la transacción sin confirmarla se deshacen sus comandos: el mapa queda como estaba.
            return;
        }

        transaction.Commit();
    }

    /// <summary>
    /// Lado del nodo central en el que se coloca un hijo nuevo: el del hermano junto al que se crea o,
    /// en el mapa mental, el lado con menos ramas; <see langword="null"/> si da igual (lo decide <see cref="NewNodePlacement"/>).
    /// </summary>
    private bool? NewChildSide(Guid parentId, Guid? besideId)
    {
        if (!Map.GetNode(parentId).IsRoot)
        {
            return null;
        }

        if (besideId is Guid sibling && Map.TryGetNode(sibling, out var node))
        {
            var rootCenterX = new Rect2D(Map.Root.Position, SizeOf(Map.Root)).Center.X;
            return new Rect2D(node.Position, SizeOf(node)).Center.X >= rootCenterX;
        }

        return MapLayout.PreferredSideForNewChild(Map, parentId, SizeOf) is { } side ? side != LayoutDirection.Left : null;
    }
}
