using System.Windows;
using ImageLabApp.Inference;
using ImageLabApp.Mqtt;
using ImageLabApp.UI.Services;
using ImageLabApp.UI.ViewModels;
using ImageLabApp.UI.Views;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ImageLabApp.UI;

public partial class App : Application
{
    #region Atributos
    //******************************************************************
    //************************** begin region **************************
    //*************************** Atributos ****************************
    //******************************************************************

    private ServiceProvider? _services;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var splash = new SplashWindow();
        splash.Show();

        var config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false)
            .Build();

        var sc = new ServiceCollection();
        sc.AddSingleton<IConfiguration>(config);
        sc.AddSingleton<AppSettings>();
        sc.AddSingleton<ResultsStore>();
        sc.AddSingleton<CaptureService>();
        sc.AddSingleton<MqttImageClient>();
        sc.AddSingleton(sp =>
        {
            var s = sp.GetRequiredService<AppSettings>();
            return new InferenceClient(s.InferenceBaseUrl, TimeSpan.FromSeconds(s.InferenceTimeoutSeconds));
        });

        sc.AddSingleton<Unit1ViewModel>();
        sc.AddSingleton<Unit2ViewModel>();
        sc.AddSingleton<Unit3ViewModel>();
        sc.AddSingleton<Unit4ViewModel>();
        sc.AddSingleton<InferenceViewModel>();
        sc.AddSingleton<ResultsViewModel>();
        sc.AddSingleton<MainViewModel>();
        sc.AddSingleton<MainWindow>();

        _services = sc.BuildServiceProvider();

        DispatcherUnhandledException += (_, args) =>
        {
            MessageBox.Show("Error no controlado: " + args.Exception.Message,
                "ImageLab", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };

        var warmup = Task.Run(WarmUpImagingEngine);

        var ready = Task.WhenAll(warmup, splash.AnimationCompleted);
        await Task.WhenAny(ready, Task.Delay(TimeSpan.FromSeconds(15)));

        var main = _services.GetRequiredService<MainWindow>();
        MainWindow = main;
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        main.Show();

        await splash.FadeOutAndCloseAsync();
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

    private static void WarmUpImagingEngine()
    {
        try
        {
            var probe = new Core.GrayImage(8, 8);
            _ = CvOps.Fourier.SpectrumOnly(probe);
        }
        catch
        {

        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        base.OnExit(e);
    }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}
