using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SGMM.App.ViewModels;

namespace SGMM.App.Views;

/// <summary>
/// Ventana Formato &gt; Estilos. El code-behind solo cierra la ventana cuando el ViewModel lo pide y
/// aplica la biblioteca con un doble clic en la lista.
/// </summary>
public partial class StyleLibrariesWindow : Window
{
    private readonly StyleLibrariesViewModel _viewModel;

    /// <summary>Crea la ventana.</summary>
    /// <param name="viewModel">ViewModel.</param>
    public StyleLibrariesWindow(StyleLibrariesViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
        viewModel.CloseRequested += OnCloseRequested;
        LibraryList.MouseDoubleClick += OnLibraryDoubleClick;
        Loaded += (_, _) => LibraryList.Focus();
        Closed += (_, _) => viewModel.CloseRequested -= OnCloseRequested;
    }

    private void OnCloseRequested(object? sender, bool accepted) => DialogResult = accepted;

    private void OnLibraryDoubleClick(object sender, MouseButtonEventArgs e)
    {
        // Solo sobre una biblioteca: no al hacer doble clic en la barra de desplazamiento o en el hueco de la lista.
        var item = e.OriginalSource is DependencyObject source ? ItemsControl.ContainerFromElement(LibraryList, source) : null;
        if (item is ListBoxItem && e.ChangedButton == MouseButton.Left && _viewModel.ApplyCommand.CanExecute(null))
        {
            _viewModel.ApplyCommand.Execute(null);
        }
    }
}
