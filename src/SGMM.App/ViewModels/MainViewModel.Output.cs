using System.IO;
using System.Runtime.InteropServices;
using SGMM.App.Export;

namespace SGMM.App.ViewModels;

/// <summary>Archivo &gt; Imprimir y Archivo &gt; Exportar.</summary>
public sealed partial class MainViewModel
{
    private ExportOptions? _lastExport;
    private PageSetup? _lastPageSetup;

    /// <summary>Dibujo del mapa (o de la selección) para imprimirlo o exportarlo.</summary>
    /// <param name="selectionOnly">Si se dibuja solo la selección.</param>
    /// <returns>La escena; <see langword="null"/> si no hay nada que dibujar.</returns>
    private MapScene? BuildScene(bool selectionOnly)
    {
        var document = Document;
        var media = new DocumentMediaSource(
            name => document.TryGetAsset(name, out var content) ? content.ToArray() : null,
            document.ResolveIcon);
        return MapSceneBuilder.Build(document.Map, media, document.FilePath, selectionOnly ? document.SelectedIds : null);
    }

    private void Print()
    {
        Document.CancelEdit();
        if (BuildScene(selectionOnly: false) is not { } scene)
        {
            return;
        }

        var preview = new PrintPreviewViewModel(scene, _printer, _lastPageSetup, DateTime.Now);
        _dialogs.ShowPrintPreview(preview);
        _lastPageSetup = preview.ToSetup();
    }

    private void Export()
    {
        Document.CancelEdit();
        if (BuildScene(selectionOnly: false) is not { } map)
        {
            return;
        }

        var selection = Document.HasSelection ? BuildScene(selectionOnly: true) : null;
        var dialog = new ExportDialogViewModel(map.Bounds.Size, selection?.Bounds.Size, _lastExport);
        if (!_dialogs.ShowExport(dialog))
        {
            return;
        }

        var options = dialog.ToOptions();
        _lastExport = options;
        var path = _dialogs.AskExportPath(options.Format, SuggestedExportName(), Document.FilePath is { } file ? Path.GetDirectoryName(file) : null);
        if (path is null)
        {
            return;
        }

        try
        {
            MapExporter.ExportToFile(options.SelectionOnly && selection is not null ? selection : map, options, path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException
            or NotSupportedException or ExternalException or OutOfMemoryException)
        {
            _dialogs.ShowError($"No se ha podido exportar el mapa a «{Path.GetFileName(path)}».\n\n{e.Message}");
        }
    }

    /// <summary>Nombre propuesto para el archivo exportado: el del mapa o, si no se ha guardado, su título.</summary>
    private string SuggestedExportName()
    {
        var name = Document.FilePath is { } file ? Path.GetFileNameWithoutExtension(file) : Document.Map.Title;
        var invalid = Path.GetInvalidFileNameChars();
        var clean = new string([.. name.Select(c => invalid.Contains(c) ? '_' : c)]).Trim();
        return clean.Length > 0 ? clean : "Mapa";
    }
}
