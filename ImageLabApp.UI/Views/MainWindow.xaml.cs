using System.Windows;
using ImageLabApp.UI.ViewModels;

namespace ImageLabApp.UI.Views;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
        Loaded += async (_, _) => await vm.StartMqttAsync();
    }
}
