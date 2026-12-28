using SGMM.Core.Model;
using SGMM.Core.Templates;

namespace SGMM.Core.Commands;

/// <summary>Añade una plantilla de nodo al final de las del mapa.</summary>
public sealed class AddNodeTemplateCommand : IUndoableCommand
{
    private readonly MindMap _map;
    private bool _applied;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="template">Plantilla; su Id no puede estar ya en el mapa.</param>
    /// <exception cref="ArgumentException">Si la plantilla no es válida o su Id ya existe.</exception>
    public AddNodeTemplateCommand(MindMap map, NodeTemplate template)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(template);
        if (template.Validate() is [var problem, ..])
        {
            throw new ArgumentException(problem, nameof(template));
        }

        if (map.FindNodeTemplate(template.Id) is not null)
        {
            throw new ArgumentException($"El mapa ya tiene una plantilla con el Id «{template.Id}».", nameof(template));
        }

        _map = map;
        Template = template;
    }

    /// <inheritdoc />
    public string Description => $"Crear la plantilla «{Template.Name}»";

    /// <summary>Plantilla que se añade.</summary>
    public NodeTemplate Template { get; }

    /// <inheritdoc />
    public void Execute()
    {
        if (_applied)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        _map.InsertNodeTemplate(_map.NodeTemplates.Count, Template);
        _applied = true;
    }

    /// <inheritdoc />
    public void Undo()
    {
        if (!_applied)
        {
            throw new InvalidOperationException("El comando no está aplicado.");
        }

        _map.RemoveNodeTemplate(Template.Id);
        _applied = false;
    }
}
