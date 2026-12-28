using System.Windows;
using SGMM.App.ViewModels;

namespace SGMM.App.Views;

/// <summary>
/// Ventana Ayuda &gt; Acerca de. El code-behind solo pone el foco en el texto de la licencia, para que
/// se pueda leer con el teclado nada más abrirla.
/// </summary>
public partial class AboutWindow : Window
{
    /// <summary>Crea la ventana.</summary>
    /// <param name="viewModel">ViewModel.</param>
    public AboutWindow(AboutViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        DataContext = viewModel;
        InitializeComponent();
        Loaded += (_, _) => LicenseBox.Focus();
    }
}
