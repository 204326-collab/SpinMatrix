using System.Collections.ObjectModel;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ImageLabApp.Core;
using ImageLabApp.CvOps;
using ImageLabApp.UI.Helpers;
using ImageLabApp.UI.Services;
using Microsoft.Win32;

namespace ImageLabApp.UI.ViewModels;

public partial class Unit4ViewModel : ObservableObject
{
    #region Atributos
    //******************************************************************
    //************************** begin region **************************
    //*************************** Atributos ****************************
    //******************************************************************

    private readonly CaptureService _capture;

    private readonly ResultsStore _results;

    private readonly BackgroundProcessor _binProc = new();

    private readonly BackgroundProcessor _measureProc = new();

    private GrayImage? _gray;

    private GrayImage? _binary;

    public IReadOnlyList<ThresholdMethod> Methods { get; } =
        (ThresholdMethod[])Enum.GetValues(typeof(ThresholdMethod));
    public IReadOnlyList<MorphOperation> MorphOps { get; } =
        (MorphOperation[])Enum.GetValues(typeof(MorphOperation));
    public IReadOnlyList<StructShape> Shapes { get; } =
        (StructShape[])Enum.GetValues(typeof(StructShape));

    [ObservableProperty] private BitmapSource? _original;
    [ObservableProperty] private BitmapSource? _binaryImage;
    [ObservableProperty] private BitmapSource? _overlayImage;
    [ObservableProperty] private BitmapSource? _watershedImage;
    [ObservableProperty] private string _otsuText = "";
    [ObservableProperty] private string _watershedText = "";
    [ObservableProperty] private string _errorText = "";

    [ObservableProperty] private ThresholdMethod _selectedMethod = ThresholdMethod.Otsu;
    [ObservableProperty] private bool _invertBinary;
    [ObservableProperty] private int _adaptiveBlockSize = 21;
    [ObservableProperty] private double _adaptiveC = 5;

    [ObservableProperty] private MorphOperation _selectedMorphOp = MorphOperation.Ninguna;
    [ObservableProperty] private StructShape _selectedShape = StructShape.Elipse;
    [ObservableProperty] private int _morphSize = 3;

    [ObservableProperty] private bool _fillHoles;
    [ObservableProperty] private int _minArea;
    [ObservableProperty] private bool _useConnectivity8 = true;

    public bool IsAdaptive => SelectedMethod == ThresholdMethod.Adaptativo;

    public ObservableCollection<ObjectMeasurement> Objects { get; } = new();

    public Unit4ViewModel(CaptureService capture, ResultsStore results)
    {
        _capture = capture;
        _results = results;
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
        _gray = _capture.CapturedGray!;
        Original = BitmapConvert.FromGray(_gray);
        Objects.Clear();
        OverlayImage = null;
        WatershedImage = null;
        RecomputeBinary();
    }

    partial void OnSelectedMethodChanged(ThresholdMethod value)
    {
        OnPropertyChanged(nameof(IsAdaptive));
        RecomputeBinary();
    }

    partial void OnInvertBinaryChanged(bool value) => RecomputeBinary();

    partial void OnAdaptiveBlockSizeChanged(int value) => RecomputeBinary();

    partial void OnAdaptiveCChanged(double value) => RecomputeBinary();

    partial void OnSelectedMorphOpChanged(MorphOperation value) => RecomputeBinary();

    partial void OnSelectedShapeChanged(StructShape value) => RecomputeBinary();

    partial void OnMorphSizeChanged(int value) => RecomputeBinary();

    partial void OnFillHolesChanged(bool value) => RecomputeBinary();

    partial void OnMinAreaChanged(int value) => RecomputeBinary();

    private void RecomputeBinary()
    {
        if (_gray is null) return;
        var src = _gray;
        var method = SelectedMethod;
        bool invert = InvertBinary;
        int block = AdaptiveBlockSize;
        double c = AdaptiveC;
        var morphOp = SelectedMorphOp;
        var shape = SelectedShape;
        int morphSize = MorphSize;
        bool fill = FillHoles;
        int minArea = MinArea;
        int conn = UseConnectivity8 ? 8 : 4;

        _binProc.Run(
            () =>
            {
                var (bin, otsu) = Segmentation.Threshold(src, method, block, c, invert);
                bin = Segmentation.Morphology(bin, morphOp, shape, morphSize);
                if (fill) bin = Segmentation.FillHoles(bin);
                if (minArea > 0) bin = Segmentation.RemoveSmall(bin, minArea, conn);
                return (Bin: bin, Otsu: otsu, Bmp: BitmapConvert.FromGray(bin));
            },
            r =>
            {
                _binary = r.Bin;
                BinaryImage = r.Bmp;
                OtsuText = r.Otsu >= 0 ? $"Umbral de Otsu: {r.Otsu:F0}" : "Umbral adaptativo (por bloque)";
                ErrorText = "";
            },
            ex => ErrorText = "Error en umbralización: " + ex.Message);
    }

    [RelayCommand]
    private void Measure()
    {
        if (_binary is null || _gray is null) return;
        var bin = _binary;
        int conn = UseConnectivity8 ? 8 : 4;
        string paramSummary = BuildParamSummary();

        _measureProc.Run(
            () =>
            {
                var r = Segmentation.Measure(bin, conn);
                return (Result: r, Bmp: BitmapConvert.FromColor(r.Overlay));
            },
            r =>
            {
                OverlayImage = r.Bmp;
                Objects.Clear();
                foreach (var o in r.Result.Objects)
                    Objects.Add(o);
                foreach (var o in r.Result.Objects)
                {
                    _results.Add(new ResultRow
                    {
                        Operation = $"U4 · Objeto {o.Label}",
                        Parameters = paramSummary,
                        Area = o.Area,
                        Perimeter = o.Perimeter,
                        Centroid = $"({o.CentroidX:F1}, {o.CentroidY:F1})",
                        Circularity = o.Circularity
                    });
                }
                ErrorText = r.Result.Objects.Count == 0 ? "No se detectaron objetos con los parámetros actuales." : "";
            },
            ex => ErrorText = "Error al medir: " + ex.Message);
    }

    [RelayCommand]
    private void RunWatershed()
    {
        if (_binary is null || _gray is null) return;
        var bin = _binary;
        var gray = _gray;
        _measureProc.Run(
            () =>
            {
                var (overlay, regions) = Segmentation.Watershed(gray, bin);
                return (Bmp: BitmapConvert.FromColor(overlay), Regions: regions);
            },
            r =>
            {
                WatershedImage = r.Bmp;
                WatershedText = $"Watershed: {r.Regions} regiones (fronteras en rojo).";
            },
            ex => ErrorText = "Error en watershed: " + ex.Message);
    }

    private string BuildParamSummary()
    {
        string t = SelectedMethod == ThresholdMethod.Otsu
            ? "Otsu"
            : $"Adaptativo(block={AdaptiveBlockSize}, C={AdaptiveC:F0})";
        string m = SelectedMorphOp == MorphOperation.Ninguna
            ? ""
            : $" + {SelectedMorphOp}({SelectedShape}, {MorphSize})";
        string extra = (FillHoles ? " + relleno" : "") + (MinArea > 0 ? $" + áreaMin={MinArea}" : "");
        return $"{t}{m}{extra}, conectividad {(UseConnectivity8 ? 8 : 4)}" + (InvertBinary ? ", invertido" : "");
    }

    [RelayCommand]
    private void SaveImage(BitmapSource? image)
    {
        if (image is null) return;
        var dlg = new SaveFileDialog { Filter = "PNG|*.png|JPEG|*.jpg", FileName = "segmentacion.png" };
        if (dlg.ShowDialog() != true) return;
        try { BitmapConvert.Save(image, dlg.FileName); }
        catch (Exception ex) { ErrorText = "Error al guardar: " + ex.Message; }
    }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}
