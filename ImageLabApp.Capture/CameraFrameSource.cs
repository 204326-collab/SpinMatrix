using ImageLabApp.Core;
using ImageLabApp.CvOps;
using OpenCvSharp;

namespace ImageLabApp.Capture;

public sealed record CaptureResolution(int Width, int Height)
{
    #region Metodos
    //******************************************************************
    //************************** begin region **************************
    //**************************** Metodos *****************************
    //******************************************************************

    public override string ToString() => $"{Width} × {Height}";

    public static IReadOnlyList<CaptureResolution> Common { get; } = new[]
    {
        new CaptureResolution(640, 480),
        new CaptureResolution(800, 600),
        new CaptureResolution(1280, 720),
        new CaptureResolution(1920, 1080),
    };

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}

public sealed class CameraFrameSource : IDisposable
{
    #region Atributos
    //******************************************************************
    //************************** begin region **************************
    //*************************** Atributos ****************************
    //******************************************************************

    private readonly object _gate = new();

    private CancellationTokenSource? _cts;

    private Task? _loop;

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion

    #region Eventos
    //******************************************************************
    //************************** begin region **************************
    //**************************** Eventos *****************************
    //******************************************************************

    public event Action<ColorImage>? FrameReceived;

    public event Action<string>? Failed;

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion

    #region Propiedades
    //******************************************************************
    //************************** begin region **************************
    //************************** Propiedades ***************************
    //******************************************************************

    public bool IsRunning { get; private set; }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion

    #region Metodos
    //******************************************************************
    //************************** begin region **************************
    //**************************** Metodos *****************************
    //******************************************************************

    public void Start(int index, CaptureResolution resolution, int targetFps)
    {
        Stop();
        lock (_gate)
        {
            var cts = new CancellationTokenSource();
            _cts = cts;
            IsRunning = true;
            _loop = Task.Run(() => CaptureLoop(index, resolution, targetFps, cts.Token), cts.Token);
        }
    }

    public void Stop()
    {
        Task? loop;
        lock (_gate)
        {
            if (_cts is null) return;
            _cts.Cancel();
            loop = _loop;
            _cts = null;
            _loop = null;
        }

        try { loop?.Wait(TimeSpan.FromSeconds(3)); } catch {  }
        IsRunning = false;
    }

    private void CaptureLoop(int index, CaptureResolution res, int targetFps, CancellationToken ct)
    {
        VideoCapture? cap = null;
        try
        {

            cap = new VideoCapture(index, VideoCaptureAPIs.DSHOW);
            if (!cap.IsOpened())
            {
                Failed?.Invoke($"No se pudo abrir la cámara (índice {index}). " +
                               "Puede estar en uso por otra aplicación o el índice no corresponde a este dispositivo.");
                return;
            }

            cap.Set(VideoCaptureProperties.FrameWidth, res.Width);
            cap.Set(VideoCaptureProperties.FrameHeight, res.Height);

            int delayMs = Math.Max(1, 1000 / Math.Max(1, targetFps));
            using var frame = new Mat();

            while (!ct.IsCancellationRequested)
            {
                if (!cap.Read(frame) || frame.Empty())
                {

                    if (ct.WaitHandle.WaitOne(delayMs)) break;
                    continue;
                }

                using var bgr = frame.Channels() == 3 ? frame.Clone() : ToBgr(frame);
                FrameReceived?.Invoke(MatConvert.ToColorImage(bgr));

                if (ct.WaitHandle.WaitOne(delayMs)) break;
            }
        }
        catch (Exception ex)
        {
            if (!ct.IsCancellationRequested)
                Failed?.Invoke("Error leyendo la cámara: " + ex.Message);
        }
        finally
        {
            cap?.Release();
            cap?.Dispose();
        }
    }

    private static Mat ToBgr(Mat src)
    {
        var dst = new Mat();
        Cv2.CvtColor(src, dst, src.Channels() == 1
            ? ColorConversionCodes.GRAY2BGR
            : ColorConversionCodes.BGRA2BGR);
        return dst;
    }

    public void Dispose() => Stop();

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}
