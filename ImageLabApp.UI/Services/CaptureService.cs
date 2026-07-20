using ImageLabApp.Core;

namespace ImageLabApp.UI.Services;

/// <summary>
/// "Mesa de laboratorio": guarda el frame capturado (congelado) que comparten
/// todas las pestañas, independiente del stream en vivo.
/// </summary>
public sealed class CaptureService
{
    public ColorImage? Captured { get; private set; }
    public GrayImage? CapturedGray { get; private set; }

    /// <summary>Se dispara en el hilo de UI cuando hay una nueva captura.</summary>
    public event Action? CaptureChanged;

    public void SetCapture(ColorImage image)
    {
        Captured = image;
        CapturedGray = Grayscale.ToGray(image);
        CaptureChanged?.Invoke();
    }
}
