using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace ImageLabApp.UI.Views;

public partial class SplashWindow : Window
{
    #region Atributos
    //******************************************************************
    //************************** begin region **************************
    //*************************** Atributos ****************************
    //******************************************************************

    private static readonly TimeSpan SequenceDuration = TimeSpan.FromMilliseconds(2400);

    private readonly TaskCompletionSource _animationDone = new();

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion

    #region Propiedades
    //******************************************************************
    //************************** begin region **************************
    //************************** Propiedades ***************************
    //******************************************************************

    public Task AnimationCompleted => _animationDone.Task;

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion

    #region Constructores
    //******************************************************************
    //************************** begin region **************************
    //************************* Constructores **************************
    //******************************************************************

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

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion

    #region Metodos
    //******************************************************************
    //************************** begin region **************************
    //**************************** Metodos *****************************
    //******************************************************************

    public Task FadeOutAndCloseAsync()
    {
        var tcs = new TaskCompletionSource();
        var fade = new DoubleAnimation(0, TimeSpan.FromMilliseconds(350));
        fade.Completed += (_, _) => { Close(); tcs.TrySetResult(); };
        BeginAnimation(OpacityProperty, fade);
        return tcs.Task;
    }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}
