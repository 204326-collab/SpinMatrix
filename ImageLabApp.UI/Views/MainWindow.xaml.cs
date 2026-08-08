using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using ImageLabApp.UI.ViewModels;

namespace ImageLabApp.UI.Views;

public partial class MainWindow : Window
{
    #region Atributos
    //******************************************************************
    //************************** begin region **************************
    //*************************** Atributos ****************************
    //******************************************************************

    private const int DwmwaUseImmersiveDarkMode = 20;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion

    #region Constructores
    //******************************************************************
    //************************** begin region **************************
    //************************* Constructores **************************
    //******************************************************************

    public MainWindow(MainViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
        SourceInitialized += (_, _) => ApplyDarkTitleBar();
        Loaded += async (_, _) => await vm.StartMqttAsync();
        Closed += (_, _) => vm.Shutdown();
    }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion

    #region Metodos
    //******************************************************************
    //************************** begin region **************************
    //**************************** Metodos *****************************
    //******************************************************************

    private void ApplyDarkTitleBar()
    {
        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        int enabled = 1;
        DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode, ref enabled, sizeof(int));
    }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}
