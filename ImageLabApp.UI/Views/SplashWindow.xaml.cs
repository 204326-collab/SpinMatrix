using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace ImageLabApp.UI.Views;

public partial class SplashWindow : Window
{
    /// <summary>Duración total del storyboard definido en el XAML.</summary>
    private static readonly TimeSpan SequenceDuration = TimeSpan.FromMilliseconds(2400);

    private readonly TaskCompletionSource _animationDone = new();

    /// <summary>
    /// Se completa cuando la secuencia de entrada terminó. Se mide desde el Loaded
    /// real de la ventana, no desde el arranque del proceso, porque el tiempo de
    /// inicialización varía entre equipos y ejecuciones.
    /// </summary>
    public Task AnimationCompleted => _animationDone.Task;

    public SplashWindow()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            var timer = new DispatcherTimer { Interval = SequenceDuration };
            timer.Tick += (s, _) =>
            {
                timer.Stop();
                _animationDone.TrySetResult();
            };
            timer.Start();
        };
    }

    /// <summary>Desvanece el splash y lo cierra.</summary>
    public Task FadeOutAndCloseAsync()
    {
        var tcs = new TaskCompletionSource();
        var fade = new DoubleAnimation(0, TimeSpan.FromMilliseconds(350));
        fade.Completed += (_, _) => { Close(); tcs.TrySetResult(); };
        BeginAnimation(OpacityProperty, fade);
        return tcs.Task;
    }
}
