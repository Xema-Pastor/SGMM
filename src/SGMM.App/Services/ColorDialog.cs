using System.Runtime.InteropServices;
using SGMM.Core.Styles;

namespace SGMM.App.Services;

/// <summary>
/// Selector de colores estándar de Windows (<c>ChooseColor</c> de comdlg32). WPF no tiene uno propio
/// y así no hace falta ninguna dependencia externa. Los colores personalizados se recuerdan mientras
/// la aplicación está abierta.
/// </summary>
internal static class ColorDialog
{
    private const int CcRgbInit = 0x1;
    private const int CcFullOpen = 0x2;
    private const int CustomColorCount = 16;

    private static readonly int[] CustomColors = new int[CustomColorCount];

    /// <summary>Muestra el selector.</summary>
    /// <param name="owner">Ventana propietaria (puede ser cero).</param>
    /// <param name="initial">Color inicial.</param>
    /// <returns>El color elegido (opaco), o <see langword="null"/> si se cancela.</returns>
    public static ColorRgba? Show(IntPtr owner, ColorRgba initial)
    {
        // El búfer de colores personalizados debe estar en memoria no administrada mientras dura el diálogo.
        var buffer = Marshal.AllocHGlobal(CustomColorCount * sizeof(int));
        try
        {
            Marshal.Copy(CustomColors, 0, buffer, CustomColorCount);
            var options = new ChooseColorOptions
            {
                StructSize = Marshal.SizeOf<ChooseColorOptions>(),
                Owner = owner,
                Result = initial.R | (initial.G << 8) | (initial.B << 16),
                CustomColors = buffer,
                Flags = CcRgbInit | CcFullOpen,
            };
            if (!NativeMethods.ChooseColor(ref options))
            {
                return null;
            }

            Marshal.Copy(buffer, CustomColors, 0, CustomColorCount);
            var rgb = options.Result;
            return new ColorRgba((byte)(rgb & 0xFF), (byte)((rgb >> 8) & 0xFF), (byte)((rgb >> 16) & 0xFF));
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ChooseColorOptions
    {
        public int StructSize;
        public IntPtr Owner;
        public IntPtr Instance;
        public int Result;
        public IntPtr CustomColors;
        public int Flags;
        public IntPtr CustomData;
        public IntPtr Hook;
        public IntPtr TemplateName;
    }

    private static class NativeMethods
    {
        [DllImport("comdlg32.dll", EntryPoint = "ChooseColorW", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool ChooseColor(ref ChooseColorOptions options);
    }
}
