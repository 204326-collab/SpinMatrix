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
    private ServiceProvider? _services;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // El splash se muestra mientras se inicializa el motor de procesamiento.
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

        // Precarga de OpenCV en segundo plano: evita el tirón al abrir la pestaña de Fourier.
        var warmup = Task.Run(WarmUpImagingEngine);

        // Esperar a que termine la animación del splash (no un retardo fijo: el tiempo
        // de arranque varía) y a que el motor esté precargado. El timeout evita que la
        // app quede atrapada en el splash si algo se cuelga.
        var ready = Task.WhenAll(warmup, splash.AnimationCompleted);
        await Task.WhenAny(ready, Task.Delay(TimeSpan.FromSeconds(15)));

        var main = _services.GetRequiredService<MainWindow>();
        MainWindow = main;
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        main.Show();

        await splash.FadeOutAndCloseAsync();
    }

    /// <summary>
    /// Fuerza la carga del runtime nativo de OpenCV con una operación trivial,
    /// para que el primer filtro real no pague el costo de inicialización.
    /// </summary>
    private static void WarmUpImagingEngine()
    {
        try
        {
            var probe = new Core.GrayImage(8, 8);
            _ = CvOps.Fourier.SpectrumOnly(probe);
        }
        catch
        {
            // Si falla, la app sigue: el error real se mostrará al usar la pestaña.
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        base.OnExit(e);
    }
}
