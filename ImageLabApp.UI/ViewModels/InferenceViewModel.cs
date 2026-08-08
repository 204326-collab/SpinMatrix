using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ImageLabApp.CvOps;
using ImageLabApp.Inference;
using ImageLabApp.UI.Helpers;
using ImageLabApp.UI.Services;
using Microsoft.Win32;

namespace ImageLabApp.UI.ViewModels;

public partial class InferenceViewModel : ObservableObject
{
    #region Atributos
    //******************************************************************
    //************************** begin region **************************
    //*************************** Atributos ****************************
    //******************************************************************

    private readonly CaptureService _capture;

    private readonly ResultsStore _results;

    private readonly InferenceClient _client;

    [ObservableProperty] private BitmapSource? _preprocessedImage;
    [ObservableProperty] private BitmapSource? _resultImage;
    [ObservableProperty] private string _resultText = "";
    [ObservableProperty] private string _statusText = "Estado del microservicio desconocido. Pulsa «Consultar estado».";
    [ObservableProperty] private string _errorText = "";
    [ObservableProperty] private bool _isBusy;

    [ObservableProperty] private bool _canClassify;

    [ObservableProperty] private bool _canDetect;
    [ObservableProperty] private bool _canSegment;

    [ObservableProperty] private bool _modeClassify;

    [ObservableProperty] private bool _modeDetect = true;
    [ObservableProperty] private bool _modeSegment;

    private byte[]? _preprocessedJpeg;

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion

    #region Constructores
    //******************************************************************
    //************************** begin region **************************
    //************************* Constructores **************************
    //******************************************************************

    public InferenceViewModel(CaptureService capture, ResultsStore results, InferenceClient client)
    {
        _capture = capture;
        _results = results;
        _client = client;
        _capture.CaptureChanged += OnCaptureChanged;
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

    private void OnCaptureChanged()
    {
        var color = _capture.Captured!;
        Task.Run(() =>
        {
            try
            {

                var preview = InferencePreprocess.Preview(color);
                var jpeg = InferencePreprocess.RunToJpeg(color);
                var bmp = BitmapConvert.FromColor(preview);
                Application.Current?.Dispatcher.BeginInvoke(() =>
                {
                    _preprocessedJpeg = jpeg;
                    PreprocessedImage = bmp;
                    ResultImage = null;
                    ResultText = "";
                });
            }
            catch (Exception ex)
            {
                Application.Current?.Dispatcher.BeginInvoke(() =>
                    ErrorText = "Error en preprocesamiento: " + ex.Message);
            }
        });
    }

    [RelayCommand]
    private async Task RefreshStatusAsync()
    {
        try
        {
            var status = await _client.GetStatusAsync();
            CanClassify = status.Models.GetValueOrDefault("classify");
            CanDetect = status.Models.GetValueOrDefault("detect");
            CanSegment = status.Models.GetValueOrDefault("segment");
            StatusText = "Microservicio en línea. Modelos: " +
                         $"clasificación {(CanClassify ? "✔" : "✘")}, " +
                         $"detección {(CanDetect ? "✔" : "✘")}, " +
                         $"segmentación {(CanSegment ? "✔" : "✘")}";
            ErrorText = "";
        }
        catch (Exception ex)
        {
            CanClassify = CanDetect = CanSegment = false;
            StatusText = "Microservicio no disponible.";
            ErrorText = "No se pudo consultar /status: " + ex.Message;
        }
    }

    [RelayCommand]
    private async Task SendAsync()
    {
        if (_preprocessedJpeg is null)
        {
            ErrorText = "Primero captura una imagen (o cárgala de archivo).";
            return;
        }
        IsBusy = true;
        ErrorText = "";
        try
        {
            if (ModeClassify) await RunClassifyAsync();
            else if (ModeDetect) await RunDetectAsync();
            else await RunSegmentAsync();
        }
        catch (ModelUnavailableException ex)
        {
            ErrorText = ex.Message;
        }
        catch (TaskCanceledException)
        {
            ErrorText = "Timeout: el microservicio no respondió a tiempo.";
        }
        catch (Exception ex)
        {
            ErrorText = "Error al llamar al microservicio: " + ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task RunClassifyAsync()
    {
        var r = await _client.ClassifyAsync(_preprocessedJpeg!);
        ResultText = $"Clasificación: {r.Label} (confianza {r.Confidence:P1})";
        ResultImage = PreprocessedImage;
        _results.Add(new ResultRow
        {
            Operation = "Inferencia",
            Parameters = "pipeline fija (gris→CLAHE→640×640)",
            Mode = "Clasificación",
            Prediction = r.Label,
            Confidence = r.Confidence
        });
    }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion

    #region Atributos
    //******************************************************************
    //************************** begin region **************************
    //*************************** Atributos ****************************
    //******************************************************************

    private async Task RunDetectAsync()
    {
        var r = await _client.DetectAsync(_preprocessedJpeg!);
        ResultText = $"Detección: {r.Boxes.Count} objeto(s).";
        ResultImage = RenderOverlay(dc =>
        {
            var pen = new Pen(Brushes.Red, 2);
            foreach (var b in r.Boxes)
            {
                var rect = new Rect(b.X1, b.Y1, Math.Max(1, b.X2 - b.X1), Math.Max(1, b.Y2 - b.Y1));
                dc.DrawRectangle(null, pen, rect);
                DrawLabel(dc, $"{b.Label} {b.Confidence:P0}", b.X1, Math.Max(0, b.Y1 - 16));
            }
        });
        foreach (var b in r.Boxes)
        {
            _results.Add(new ResultRow
            {
                Operation = "Inferencia",
                Parameters = $"caja ({b.X1:F0},{b.Y1:F0})–({b.X2:F0},{b.Y2:F0})",
                Mode = "Detección",
                Prediction = b.Label,
                Confidence = b.Confidence
            });
        }
    }

    private async Task RunSegmentAsync()
    {
        var r = await _client.SegmentAsync(_preprocessedJpeg!);
        ResultText = $"Segmentación: {r.Masks.Count} máscara(s).";
        ResultImage = RenderOverlay(dc =>
        {
            var pen = new Pen(Brushes.Lime, 2);
            var fill = new SolidColorBrush(Color.FromArgb(60, 0, 255, 0));
            foreach (var m in r.Masks)
            {
                if (m.Polygon.Count < 3) continue;
                var geo = new StreamGeometry();
                using (var ctx = geo.Open())
                {
                    ctx.BeginFigure(new System.Windows.Point(m.Polygon[0][0], m.Polygon[0][1]), isFilled: true, isClosed: true);
                    for (int i = 1; i < m.Polygon.Count; i++)
                        ctx.LineTo(new System.Windows.Point(m.Polygon[i][0], m.Polygon[i][1]), true, false);
                }
                geo.Freeze();
                dc.DrawGeometry(fill, pen, geo);
                DrawLabel(dc, $"{m.Label} {m.Confidence:P0}", m.Polygon[0][0], m.Polygon[0][1]);
            }
        });
        foreach (var m in r.Masks)
        {
            _results.Add(new ResultRow
            {
                Operation = "Inferencia",
                Parameters = $"polígono de {m.Polygon.Count} puntos",
                Mode = "Segmentación",
                Prediction = m.Label,
                Confidence = m.Confidence
            });
        }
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

    private BitmapSource? RenderOverlay(Action<DrawingContext> draw)
    {
        if (PreprocessedImage is null) return null;
        int size = InferencePreprocess.TargetSize;
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawImage(PreprocessedImage, new Rect(0, 0, size, size));
            draw(dc);
        }
        var rtb = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(visual);
        rtb.Freeze();
        return rtb;
    }

    private static void DrawLabel(DrawingContext dc, string text, double x, double y)
    {
        var ft = new FormattedText(
            text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface("Segoe UI"), 14, Brushes.White, 1.0);
        dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(180, 0, 0, 0)), null,
            new Rect(x, y, ft.Width + 6, ft.Height + 2));
        dc.DrawText(ft, new System.Windows.Point(x + 3, y + 1));
    }

    [RelayCommand]
    private void SaveImage(BitmapSource? image)
    {
        if (image is null) return;
        var dlg = new SaveFileDialog { Filter = "PNG|*.png|JPEG|*.jpg", FileName = "inferencia.png" };
        if (dlg.ShowDialog() != true) return;
        try { BitmapConvert.Save(image, dlg.FileName); }
        catch (Exception ex) { ErrorText = "Error al guardar: " + ex.Message; }
    }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}
