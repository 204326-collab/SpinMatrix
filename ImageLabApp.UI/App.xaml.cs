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

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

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

        _services.GetRequiredService<MainWindow>().Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        base.OnExit(e);
    }
}
