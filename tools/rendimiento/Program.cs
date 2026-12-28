// Mide los tiempos de SGMM con un mapa grande (por defecto, 2.000 nodos): guardar y abrir el .tmm,
// la disposición automática y las operaciones habituales en el lienzo (primer dibujo, seleccionar,
// añadir un hijo, deshacer, mover y plegar una rama, seleccionar todo). Cada operación se repite y
// se da la mediana. Los tiempos del lienzo incluyen el trabajo del hilo de la interfaz hasta que WPF
// termina de colocar y dibujar (prioridad Render), no el de la tarjeta gráfica.

using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using SGMM.App.Services;
using SGMM.App.ViewModels;
using SGMM.App.Views;
using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Styles;
using SGMM.Layout;
using SGMM.Persistence;

var nodeCount = args.Length > 0 && int.TryParse(args[0], out var n) ? n : 2000;
const int Repeats = 7;

var thread = new Thread(() => Run(nodeCount));
thread.SetApartmentState(ApartmentState.STA);
thread.Start();
thread.Join();

static void Run(int nodeCount)
{
    var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
    var results = new List<(string Name, double Ms)>();
    var measurer = new NodeMeasurer();
    var dialogs = new SilentDialogs();

    var map = BuildMap(nodeCount);
    Console.WriteLine($"Mapa: {map.Nodes.Count} nodos, {map.Connectors.Count} conectores.");

    // Persistencia.
    var path = Path.Combine(Path.GetTempPath(), $"sgmm-rendimiento-{Guid.NewGuid():N}.tmm");
    results.Add(("Guardar .tmm", Median(() => TmmFile.Save(new TmmDocument(map, null), path))));
    Console.WriteLine($"Tamaño del archivo: {new FileInfo(path).Length / 1024.0:F0} KB");
    results.Add(("Abrir .tmm", Median(() => TmmFile.Load(path))));

    // Disposición automática (solo el cálculo, con las medidas ya en caché).
    results.Add(("Calcular disposición mapa mental", Median(() => MapLayout.Arrange(map, node => measurer.SizeOf(map, node), balance: true))));

    // Lienzo.
    var canvas = new MapCanvas();
    var window = new Window { Width = 1600, Height = 1000, Content = canvas, ShowActivated = false, WindowStartupLocation = WindowStartupLocation.Manual, Left = -20000 };
    window.Show();
    Flush();

    DocumentViewModel? document = null;
    results.Add(("Abrir en el lienzo (primer dibujo)", Median(
        () =>
        {
            var loaded = TmmFile.Load(path);
            document = new DocumentViewModel(loaded.Document.Map, path, loaded.Document.Assets, measurer, dialogs);
            canvas.Document = document;
        },
        after: Flush,
        before: () => { canvas.Document = null; Flush(); })));

    var doc = document!;
    var docMap = doc.Map;
    var mainBranch = docMap.GetChildren(docMap.Root.Id)[0];
    var leaves = docMap.Nodes.Where(x => docMap.GetChildren(x.Id).Count == 0).ToList();
    var turn = 0;

    results.Add(("Seleccionar un nodo", Median(() => doc.SelectOnly(leaves[turn++ % leaves.Count].Id), after: Flush)));
    results.Add(("  Seleccionar un nodo (sin esperar a WPF)", Median(() => doc.SelectOnly(leaves[turn++ % leaves.Count].Id), before: Flush)));
    results.Add(("  Solo esperar a WPF tras seleccionar", Median(Flush, before: () => doc.SelectOnly(leaves[turn++ % leaves.Count].Id))));
    results.Add(("Seleccionar todo", Median(() => doc.SelectAllCommand.Execute(null), after: Flush, before: () => { doc.ClearSelection(); Flush(); })));
    results.Add(("Mover una rama principal (libre)", Median(() => doc.MoveNodes([mainBranch.Id], 10, 0), after: Flush, before: () => { doc.SelectOnly(mainBranch.Id); Flush(); })));
    results.Add(("  Añadir un hijo (sin esperar a WPF)", Median(() => doc.AddChildCommand.Execute(null), before: () => { doc.SelectOnly(leaves[turn++ % leaves.Count].Id); Flush(); })));
    results.Add(("  Solo esperar a WPF tras añadir", Median(Flush, before: () => { doc.SelectOnly(leaves[turn++ % leaves.Count].Id); Flush(); doc.AddChildCommand.Execute(null); })));
    results.Add(("Añadir un hijo (libre)", Median(() => doc.AddChildCommand.Execute(null), after: Flush, before: () => { doc.SelectOnly(leaves[turn++ % leaves.Count].Id); Flush(); })));
    results.Add(("Deshacer (libre)", Median(() => doc.UndoCommand.Execute(null), after: Flush)));
    results.Add(("Plegar y desplegar una rama principal", Median(() => { doc.ToggleFold(mainBranch.Id); Flush(); doc.ToggleFold(mainBranch.Id); }, after: Flush)));

    results.Add(("Cambiar a mapa mental (con recolocación)", Median(
        () => doc.SetLayout(LayoutKind.MindMap),
        after: Flush,
        before: () => { doc.SetLayout(LayoutKind.Free); Flush(); })));
    results.Add(("Añadir un hijo (mapa mental)", Median(() => doc.AddChildCommand.Execute(null), after: Flush, before: () => { doc.SelectOnly(leaves[turn++ % leaves.Count].Id); Flush(); })));
    results.Add(("Deshacer (mapa mental)", Median(() => doc.UndoCommand.Execute(null), after: Flush)));
    results.Add(("Editar texto (mapa mental)", Median(
        () => { doc.BeginEdit(leaves[turn % leaves.Count].Id); doc.CommitEdit($"Texto cambiado {turn++}"); },
        after: Flush)));
    results.Add(("Ajustar a la ventana", Median(canvas.FitToWindow, after: Flush)));
    window.Close();
    File.Delete(path);

    Console.WriteLine();
    Console.WriteLine($"{"Operación",-45} {"Mediana (ms)",12}");
    foreach (var (name, ms) in results)
    {
        Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{name,-45} {ms,12:F1}"));
    }

    app.Shutdown();
}

static double Median(Action action, Action? after = null, Action? before = null)
{
    var times = new List<double>();
    for (var i = 0; i < Repeats; i++)
    {
        before?.Invoke();
        var watch = Stopwatch.StartNew();
        action();
        after?.Invoke();
        watch.Stop();
        times.Add(watch.Elapsed.TotalMilliseconds);
    }

    times.Sort();
    return times[times.Count / 2];
}

// Espera a que el hilo de la interfaz termine de colocar y dibujar lo pendiente.
static void Flush() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.Background);

// Árbol equilibrado: 8 ramas principales y hasta 5 hijos por nodo, con textos de longitud variable.
static MindMap BuildMap(int nodeCount)
{
    var map = MindMap.Create("Mapa de prueba de rendimiento", "SGMM");
    var queue = new Queue<(Guid Id, int Depth, int Index)>();
    queue.Enqueue((map.Root.Id, 0, 0));
    var random = new Random(16);
    var words = new[] { "proyecto", "análisis", "diseño", "estructura", "carretera", "puente", "presupuesto", "plazo", "riesgo", "calidad", "entrega", "revisión" };
    var created = 1;
    while (created < nodeCount && queue.TryDequeue(out var parent))
    {
        var children = parent.Depth == 0 ? 8 : 5;
        for (var i = 0; i < children && created < nodeCount; i++)
        {
            var text = string.Join(' ', Enumerable.Range(0, 1 + random.Next(4)).Select(_ => words[random.Next(words.Length)]));
            var position = new Point2D((parent.Depth + 1) * 220, created * 40);
            var command = new AddChildNodeCommand(map, parent.Id, $"{created}. {text}", position);
            command.Execute();
            queue.Enqueue((command.CreatedNode!.Id, parent.Depth + 1, i));
            created++;
        }
    }

    return map;
}

/// <summary>Diálogos que no muestran nada (las operaciones medidas no los necesitan).</summary>
internal sealed class SilentDialogs : IDialogService
{
    public string? AskOpenPath() => null;
    public string? AskSavePath(string suggestedFileName, string? initialDirectory) => null;
    public SaveChangesAnswer AskSaveChanges(string documentName) => SaveChangesAnswer.Discard;
    public RecoveryAnswer AskRecover(RecoverableMap map) => RecoveryAnswer.Later;
    public bool Confirm(string message) => true;
    public void ShowError(string message) => Console.WriteLine($"Error: {message}");
    public void ShowInfo(string title, string message) => Console.WriteLine($"{title}: {message}");
    public void ShowAbout(AboutViewModel viewModel) { }
    public void ShowKeyboardShortcuts(ShortcutsViewModel viewModel) { }
    public bool ShowNodeTypes(NodeTypesViewModel viewModel) => false;
    public bool ShowConnectorTypes(ConnectorTypesViewModel viewModel) => false;
    public bool ShowGroupTypes(GroupTypesViewModel viewModel) => false;
    public bool ShowGeneralSettings(GeneralSettingsViewModel viewModel) => false;
    public bool ShowStyleLibraries(StyleLibrariesViewModel viewModel) => false;
    public bool ShowStyleLibraryProperties(StyleLibraryPropertiesViewModel viewModel) => false;
    public bool ShowLayoutSpacing(LayoutSpacingViewModel viewModel) => false;
    public string? AskOpenStyleLibraryPath() => null;
    public string? AskSaveStyleLibraryPath(string suggestedFileName) => null;
    public string? AskFolder(string title, string? initialFolder) => null;
    public ColorRgba? PickColor(ColorRgba initial) => null;
    public string? AskImagePath() => null;
    public bool ShowOptions(OptionsViewModel viewModel) => false;
    public bool ShowLink(LinkDialogViewModel viewModel) => false;
    public string? AskLinkFilePath(string? initialDirectory) => null;
    public bool ShowExport(ExportDialogViewModel viewModel) => false;
    public string? AskExportPath(SGMM.App.Export.ExportFormat format, string suggestedFileName, string? initialDirectory) => null;
    public bool ShowPrintPreview(PrintPreviewViewModel viewModel) => false;
}
