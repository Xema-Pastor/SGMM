using SGMM.Core.Model;
using SGMM.Core.Templates;

namespace SGMM.Core.Commands;

/// <summary>
/// Quita una plantilla de nodo del mapa. Los nodos que ya se insertaron con ella no cambian.
/// </summary>
public sealed class RemoveNodeTemplateCommand : IUndoableCommand
{
    private readonly MindMap _map;
    private int _index;
    private bool _applied;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="templateId">Id de la plantilla.</param>
    /// <exception cref="KeyNotFoundException">Si el mapa no tiene esa plantilla.</exception>
    public RemoveNodeTemplateCommand(MindMap map, string templateId)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(templateId);
        _map = map;
        Template = map.FindNodeTemplate(templateId)
            ?? throw new KeyNotFoundException($"El mapa no tiene la plantilla «{templateId}».");
    }

    /// <inheritdoc />
    public string Description => $"Eliminar la plantilla «{Template.Name}»";

    /// <summary>Plantilla que se quita.</summary>
    public NodeTemplate Template { get; }

    /// <inheritdoc />
    public void Execute()
    {
        if (_applied)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        if (!ReferenceEquals(_map.FindNodeTemplate(Template.Id), Template))
        {
            throw new InvalidOperationException("La plantilla ha cambiado; deshaga antes los cambios posteriores.");
        }

        (_, _index) = _map.RemoveNodeTemplate(Template.Id);
        _applied = true;
    }

    /// <inheritdoc />
    public void Undo()
    {
        if (!_applied)
        {
            throw new InvalidOperationException("El comando no está aplicado.");
        }

        _map.InsertNodeTemplate(_index, Template);
        _applied = false;
    }
}
