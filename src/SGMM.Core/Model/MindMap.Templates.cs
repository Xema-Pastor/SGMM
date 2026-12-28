using SGMM.Core.Templates;

namespace SGMM.Core.Model;

/// <summary>Plantillas de nodo que se guardan con el mapa.</summary>
public sealed partial class MindMap
{
    private readonly List<NodeTemplate> _templates = [];

    /// <summary>Plantillas de nodo del mapa, en orden.</summary>
    public IReadOnlyList<NodeTemplate> NodeTemplates => _templates;

    /// <summary>Busca una plantilla por su Id.</summary>
    /// <param name="templateId">Id de la plantilla.</param>
    /// <returns>La plantilla, o <see langword="null"/> si no está.</returns>
    public NodeTemplate? FindNodeTemplate(string templateId) => _templates.Find(t => t.Id == templateId);

    /// <summary>Añade una plantilla en una posición.</summary>
    /// <exception cref="ArgumentException">Si no es válida o su Id ya existe.</exception>
    internal void InsertNodeTemplate(int index, NodeTemplate template)
    {
        ArgumentNullException.ThrowIfNull(template);
        if (template.Validate() is [var problem, ..])
        {
            throw new ArgumentException(problem, nameof(template));
        }

        if (FindNodeTemplate(template.Id) is not null)
        {
            throw new ArgumentException($"El mapa ya tiene una plantilla con el Id «{template.Id}».", nameof(template));
        }

        _templates.Insert(ResolveInsertIndex(index, _templates.Count), template);
    }

    /// <summary>Quita una plantilla.</summary>
    /// <returns>La plantilla y la posición que ocupaba.</returns>
    /// <exception cref="KeyNotFoundException">Si no está.</exception>
    internal (NodeTemplate Template, int Index) RemoveNodeTemplate(string templateId)
    {
        var index = _templates.FindIndex(t => t.Id == templateId);
        if (index < 0)
        {
            throw new KeyNotFoundException($"El mapa no tiene la plantilla «{templateId}».");
        }

        var template = _templates[index];
        _templates.RemoveAt(index);
        return (template, index);
    }

    /// <summary>Restaura las plantillas de una descripción, descartando las no válidas y las repetidas.</summary>
    private void RestoreNodeTemplates(IEnumerable<NodeTemplate>? templates, Action<string> problem)
    {
        foreach (var template in templates ?? [])
        {
            if (template is null)
            {
                continue;
            }

            if (template.Validate() is [var invalid, ..])
            {
                problem($"{invalid} Se descarta.");
                continue;
            }

            if (FindNodeTemplate(template.Id) is not null)
            {
                problem($"La plantilla «{template.Id}» está repetida; se conserva la primera.");
                continue;
            }

            _templates.Add(template);
        }
    }
}
