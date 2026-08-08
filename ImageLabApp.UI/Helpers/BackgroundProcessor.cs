using System.Windows;

namespace ImageLabApp.UI.Helpers;

public sealed class BackgroundProcessor
{
    #region Atributos
    //******************************************************************
    //************************** begin region **************************
    //*************************** Atributos ****************************
    //******************************************************************

    private CancellationTokenSource? _cts;

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion

    #region Metodos
    //******************************************************************
    //************************** begin region **************************
    //**************************** Metodos *****************************
    //******************************************************************

    public void Run<T>(Func<T> compute, Action<T> applyOnUi, Action<Exception>? onError = null)
    {
        _cts?.Cancel();
        var cts = _cts = new CancellationTokenSource();
        Task.Run(() =>
        {
            try
            {
                T result = compute();
                if (cts.IsCancellationRequested) return;
                Application.Current?.Dispatcher.BeginInvoke(() =>
                {
                    if (!cts.IsCancellationRequested)
                        applyOnUi(result);
                });
            }
            catch (Exception ex)
            {
                if (!cts.IsCancellationRequested)
                    Application.Current?.Dispatcher.BeginInvoke(() => onError?.Invoke(ex));
            }
        });
    }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}
