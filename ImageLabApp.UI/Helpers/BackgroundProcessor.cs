using System.Windows;

namespace ImageLabApp.UI.Helpers;

/// <summary>
/// Ejecuta cálculos pesados en un hilo de fondo con política "gana el último":
/// si llega un nuevo trabajo (p. ej. el usuario sigue moviendo un slider),
/// el resultado del trabajo anterior se descarta y no toca la UI.
/// </summary>
public sealed class BackgroundProcessor
{
    private CancellationTokenSource? _cts;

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
}
