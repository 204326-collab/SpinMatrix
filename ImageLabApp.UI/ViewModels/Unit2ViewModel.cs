using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ImageLabApp.Core;
using ImageLabApp.UI.Helpers;
using ImageLabApp.UI.Services;
using Microsoft.Win32;

namespace ImageLabApp.UI.ViewModels;

public partial class Unit2ViewModel : ObservableObject
{
    #region Atributos
    //******************************************************************
    //************************** begin region **************************
    //*************************** Atributos ****************************
    //******************************************************************

    private readonly CaptureService _capture;

    private readonly ResultsStore _results;

    private readonly BackgroundProcessor _intensityProc = new();

    private readonly BackgroundProcessor _linearProc = new();

    private readonly BackgroundProcessor _nonLinearProc = new();

    private readonly BackgroundProcessor _demoProc = new();

    private GrayImage? _base;

    private GrayImage? _capturedGray;

    [ObservableProperty] private BitmapSource? _original;
    [ObservableProperty] private BitmapSource? _processed;
    [ObservableProperty] private BitmapSource? _histogramOriginal;
    [ObservableProperty] private BitmapSource? _histogramProcessed;
    [ObservableProperty] private string _statsText = "Captura una imagen para empezar.";
    [ObservableProperty] private string _errorText = "";

    [ObservableProperty] private bool _isAutoMode;

    [ObservableProperty] private string _diagnosisText = "";
    private AutoAdjustResult? _autoResult;

    [ObservableProperty] private double _beta;
    [ObservableProperty] private double _alpha = 1;
    [ObservableProperty] private double _gammaValue = 1;

    [ObservableProperty] private BitmapSource? _correlationImage;

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion

    #region Propiedades
    //******************************************************************
    //************************** begin region **************************
    //************************** Propiedades ***************************
    //******************************************************************

    [ObservableProperty] private BitmapSource? _convolutionImage;

    public IReadOnlyList<string> LinearFilters { get; } = new[]
        { "Promedio", "Gaussiano", "Realce (sharpen)", "Sobel (magnitud)", "Prewitt (magnitud)", "Laplaciano" };

    [ObservableProperty] private string _selectedLinearFilter = "Promedio";
    [ObservableProperty] private int _kernelSize = 3;
    [ObservableProperty] private double _gaussSigma = 1.0;
    [ObservableProperty] private BitmapSource? _linearOutput;

    public IReadOnlyList<string> NonLinearFilters { get; } = new[]
        { "Mediana", "Máximo", "Mínimo", "Rango", "Bilateral" };

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion

    #region Metodos
    //******************************************************************
    //************************** begin region **************************
    //**************************** Metodos *****************************
    //******************************************************************

    [ObservableProperty] private string _selectedNonLinearFilter = "Mediana";
    [ObservableProperty] private int _windowSize = 3;
    [ObservableProperty] private double _bilateralSigmaS = 2.0;
    [ObservableProperty] private double _bilateralSigmaR = 30.0;
    [ObservableProperty] private BitmapSource? _nonLinearOutput;

    public Unit2ViewModel(CaptureService capture, ResultsStore results)
    {
        _capture = capture;
        _results = results;
        _capture.CaptureChanged += OnCaptureChanged;
    }

    private void OnCaptureChanged()
    {
        _capturedGray = _capture.CapturedGray!;
        _base = _capturedGray;
        Original = BitmapConvert.FromGray(_capturedGray);
        Beta = 0; Alpha = 1; GammaValue = 1;
        _autoResult = null;
        DiagnosisText = "";
        UpdateOriginalHistogram();
        RecomputeIntensity();
        RecomputeLinear();
        RecomputeNonLinear();
        if (IsAutoMode) RunDiagnosis();
    }

    private void UpdateOriginalHistogram()
    {
        if (_capturedGray is null) return;
        var hist = Histogram.Compute(_capturedGray);
        var stats = Histogram.ComputeStats(hist, _capturedGray.Pixels.Length);
        HistogramOriginal = BitmapConvert.RenderHistogram(hist);
        StatsText = $"media = {stats.Mean:F1}   σ = {stats.StdDev:F1}   P5 = {stats.P5:F0}   P95 = {stats.P95:F0}   " +
                    $"saturación: {stats.SaturatedLowPct:F1}% en 0, {stats.SaturatedHighPct:F1}% en 255";
    }

    partial void OnBetaChanged(double value) => RecomputeIntensity();

    partial void OnAlphaChanged(double value) => RecomputeIntensity();

    partial void OnGammaValueChanged(double value) => RecomputeIntensity();

    partial void OnIsAutoModeChanged(bool value)
    {

        if (value) RunDiagnosis();
    }

    private void RunDiagnosis()
    {
        if (_base is null) return;
        _autoResult = AutoAdjust.Run(_base);
        DiagnosisText = _autoResult.Description + "\nAjuste sugerido: " + _autoResult.AppliedAdjustment;
    }

    [RelayCommand]
    private void ApplyAuto()
    {
        if (_base is null) return;
        RunDiagnosis();
        if (_autoResult?.Output is not null)
        {
            _base = _autoResult.Output;
            Beta = 0; Alpha = 1; GammaValue = 1;
            RecomputeIntensity();
        }
        _results.Add(new ResultRow
        {
            Operation = "U2 · Ajuste automático",
            Parameters = $"diagnóstico: {_autoResult!.Diagnosis} — {_autoResult.AppliedAdjustment}",
            Mode = "Automático"
        });
    }

    [RelayCommand]
    private void ApplyStretch() => ApplyToBase(IntensityTransforms.StretchMinMax, "estiramiento min-max (imadjust)");

    [RelayCommand]
    private void ApplyEqualize() => ApplyToBase(IntensityTransforms.Equalize, "ecualización (histeq)");

    [RelayCommand]
    private void ResetIntensity()
    {
        if (_capturedGray is null) return;
        _base = _capturedGray;
        Beta = 0; Alpha = 1; GammaValue = 1;
        RecomputeIntensity();
    }

    private void ApplyToBase(Func<GrayImage, GrayImage> op, string name)
    {
        if (_base is null) return;

        var current = CurrentProcessed();
        _base = op(current);
        Beta = 0; Alpha = 1; GammaValue = 1;
        RecomputeIntensity();
        _results.Add(new ResultRow
        {
            Operation = "U2 · Transformación",
            Parameters = name,
            Mode = IsAutoMode ? "Automático" : "Manual"
        });
    }

    private GrayImage CurrentProcessed()
    {
        var lut = IntensityTransforms.ComposeLuts(
            IntensityTransforms.BrightnessLut(Beta),
            IntensityTransforms.ContrastLut(Alpha),
            IntensityTransforms.GammaLut(GammaValue));
        return IntensityTransforms.ApplyLut(_base!, lut);
    }

    private void RecomputeIntensity()
    {
        if (_base is null) return;
        var src = _base;
        double beta = Beta, alpha = Alpha, gamma = GammaValue;
        _intensityProc.Run(
            () =>
            {
                var lut = IntensityTransforms.ComposeLuts(
                    IntensityTransforms.BrightnessLut(beta),
                    IntensityTransforms.ContrastLut(alpha),
                    IntensityTransforms.GammaLut(gamma));
                var outImg = IntensityTransforms.ApplyLut(src, lut);
                var hist = Histogram.Compute(outImg);
                return (Img: BitmapConvert.FromGray(outImg), Hist: BitmapConvert.RenderHistogram(hist));
            },
            r => { Processed = r.Img; HistogramProcessed = r.Hist; },
            ex => ErrorText = ex.Message);
    }

    [RelayCommand]
    private void RunConvCorrDemo()
    {
        if (_capturedGray is null) return;
        var src = _capturedGray;
        _demoProc.Run(
            () =>
            {
                var k = Kernels.AsymmetricDemo;

                var corr = Convolution.Correlate(src, k, offset: 128);
                var conv = Convolution.Convolve(src, k, offset: 128);
                return (Corr: BitmapConvert.FromGray(corr), Conv: BitmapConvert.FromGray(conv));
            },
            r => { CorrelationImage = r.Corr; ConvolutionImage = r.Conv; },
            ex => ErrorText = ex.Message);
    }

    partial void OnSelectedLinearFilterChanged(string value) => RecomputeLinear();

    partial void OnKernelSizeChanged(int value) => RecomputeLinear();

    partial void OnGaussSigmaChanged(double value) => RecomputeLinear();

    private void RecomputeLinear()
    {
        if (_capturedGray is null) return;
        var src = _capturedGray;
        string filter = SelectedLinearFilter;
        int size = KernelSize % 2 == 0 ? KernelSize + 1 : KernelSize;
        double sigma = GaussSigma;
        _linearProc.Run(
            () =>
            {
                GrayImage outImg = filter switch
                {
                    "Promedio" => Convolution.Convolve(src, Kernels.Average(size)),
                    "Gaussiano" => Convolution.Convolve(src, Kernels.Gaussian(size, sigma)),
                    "Realce (sharpen)" => Convolution.Convolve(src, Kernels.Sharpen),
                    "Sobel (magnitud)" => Convolution.GradientMagnitude(src, Kernels.SobelX, Kernels.SobelY),
                    "Prewitt (magnitud)" => Convolution.GradientMagnitude(src, Kernels.PrewittX, Kernels.PrewittY),
                    _ => Convolution.Convolve(src, Kernels.Laplacian, offset: 128),
                };
                return BitmapConvert.FromGray(outImg);
            },
            bmp => LinearOutput = bmp,
            ex => ErrorText = ex.Message);
    }

    partial void OnSelectedNonLinearFilterChanged(string value) => RecomputeNonLinear();

    partial void OnWindowSizeChanged(int value) => RecomputeNonLinear();

    partial void OnBilateralSigmaSChanged(double value) => RecomputeNonLinear();

    partial void OnBilateralSigmaRChanged(double value) => RecomputeNonLinear();

    private void RecomputeNonLinear()
    {
        if (_capturedGray is null) return;
        var src = _capturedGray;
        string filter = SelectedNonLinearFilter;
        int win = WindowSize % 2 == 0 ? WindowSize + 1 : WindowSize;
        double ss = BilateralSigmaS, sr = BilateralSigmaR;
        _nonLinearProc.Run(
            () =>
            {
                GrayImage outImg = filter switch
                {
                    "Mediana" => Core.NonLinearFilters.Median(src, win),
                    "Máximo" => Core.NonLinearFilters.Max(src, win),
                    "Mínimo" => Core.NonLinearFilters.Min(src, win),
                    "Rango" => Core.NonLinearFilters.Range(src, win),
                    _ => Core.NonLinearFilters.Bilateral(src, win, ss, sr),
                };
                return BitmapConvert.FromGray(outImg);
            },
            bmp => NonLinearOutput = bmp,
            ex => ErrorText = ex.Message);
    }

    [RelayCommand]
    private void SaveImage(BitmapSource? image)
    {
        if (image is null) return;
        var dlg = new SaveFileDialog { Filter = "PNG|*.png|JPEG|*.jpg", FileName = "procesada.png" };
        if (dlg.ShowDialog() != true) return;
        try { BitmapConvert.Save(image, dlg.FileName); }
        catch (Exception ex) { ErrorText = "Error al guardar: " + ex.Message; }
    }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}
