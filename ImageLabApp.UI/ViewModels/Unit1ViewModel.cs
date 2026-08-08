using System.Collections.ObjectModel;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ImageLabApp.Core;
using ImageLabApp.UI.Helpers;
using ImageLabApp.UI.Services;

namespace ImageLabApp.UI.ViewModels;

public partial class CellViewModel : ObservableObject
{
    #region Propiedades
    //******************************************************************
    //************************** begin region **************************
    //************************** Propiedades ***************************
    //******************************************************************

    public int X { get; }

    public int Y { get; }

    public int Value { get; }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion

    #region Metodos
    //******************************************************************
    //************************** begin region **************************
    //**************************** Metodos *****************************
    //******************************************************************

    [ObservableProperty] private bool _isA;
    [ObservableProperty] private bool _isB;
    [ObservableProperty] private bool _isN4;
    [ObservableProperty] private bool _isNd;

    public CellViewModel(int x, int y, int value)
    {
        X = x; Y = y; Value = value;
    }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}

public partial class Unit1ViewModel : ObservableObject
{
    #region Atributos
    //******************************************************************
    //************************** begin region **************************
    //*************************** Atributos ****************************
    //******************************************************************

    private readonly CaptureService _capture;

    private readonly BackgroundProcessor _subProc = new();

    private readonly BackgroundProcessor _quantProc = new();

    [ObservableProperty] private BitmapSource? _original;
    [ObservableProperty] private BitmapSource? _grayPreview;
    [ObservableProperty] private BitmapSource? _subsampled;
    [ObservableProperty] private BitmapSource? _quantized;
    [ObservableProperty] private string _infoText = "Captura una imagen para inspeccionarla.";
    [ObservableProperty] private string _errorText = "";

    [ObservableProperty] private int _subsampleN = 4;

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion

    #region Propiedades
    //******************************************************************
    //************************** begin region **************************
    //************************** Propiedades ***************************
    //******************************************************************

    [ObservableProperty] private int _quantBits = 4;

    public ObservableCollection<CellViewModel> Cells { get; } = new();
    public const int GridSize = 8;
    [ObservableProperty] private string _distanceText = "Haz clic en un píxel para elegir A, luego otro para B.";
    private CellViewModel? _cellA;
    private CellViewModel? _cellB;

    private GrayImage? _gray;

    public Unit1ViewModel(CaptureService capture)
    {
        _capture = capture;
        _capture.CaptureChanged += OnCaptureChanged;

        var rng = new Random(7);
        for (int y = 0; y < GridSize; y++)
            for (int x = 0; x < GridSize; x++)
                Cells.Add(new CellViewModel(x, y, rng.Next(0, 256)));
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
        _gray = _capture.CapturedGray!;
        Original = BitmapConvert.FromColor(color);
        GrayPreview = BitmapConvert.FromGray(_gray);
        InfoText = $"Tamaño: {color.Width} × {color.Height}  |  Canales: 3 (BGR) → gris manual: 1  |  " +
                   $"Tipo: byte (uint8, 0–255)  |  Píxeles: {color.Width * color.Height:N0}";
        RecomputeSubsample();
        RecomputeQuantize();
    }

    partial void OnSubsampleNChanged(int value) => RecomputeSubsample();

    partial void OnQuantBitsChanged(int value) => RecomputeQuantize();

    private void RecomputeSubsample()
    {
        if (_gray is null) return;
        var src = _gray;
        int n = SubsampleN;
        _subProc.Run(
            () => BitmapConvert.FromGray(Sampling.Downsample(src, n)),
            bmp => Subsampled = bmp,
            ex => ErrorText = ex.Message);
    }

    private void RecomputeQuantize()
    {
        if (_gray is null) return;
        var src = _gray;
        int bits = QuantBits;
        _quantProc.Run(
            () => BitmapConvert.FromGray(Sampling.Quantize(src, bits)),
            bmp => Quantized = bmp,
            ex => ErrorText = ex.Message);
    }

    [RelayCommand]
    private void CellClick(CellViewModel cell)
    {
        if (_cellA is null || _cellB is not null)
        {

            foreach (var c in Cells) { c.IsA = false; c.IsB = false; c.IsN4 = false; c.IsNd = false; }
            _cellA = cell;
            _cellB = null;
            cell.IsA = true;
            MarkNeighbors(cell);
            DistanceText = $"A = ({cell.X}, {cell.Y}), valor {cell.Value}. Ahora haz clic en el píxel B.";
        }
        else if (!ReferenceEquals(cell, _cellA))
        {
            _cellB = cell;
            cell.IsB = true;
            double de = Neighborhood.Euclidean(_cellA.X, _cellA.Y, cell.X, cell.Y);
            int d4 = Neighborhood.D4(_cellA.X, _cellA.Y, cell.X, cell.Y);
            int d8 = Neighborhood.D8(_cellA.X, _cellA.Y, cell.X, cell.Y);
            DistanceText = $"A=({_cellA.X},{_cellA.Y})  B=({cell.X},{cell.Y})   →   " +
                           $"dE = {de:F3}   |   d4 (city-block) = {d4}   |   d8 (tablero) = {d8}";
        }
    }

    private void MarkNeighbors(CellViewModel a)
    {
        foreach (var (dx, dy) in Neighborhood.N4)
        {
            var c = CellAt(a.X + dx, a.Y + dy);
            if (c is not null) c.IsN4 = true;
        }
        foreach (var (dx, dy) in Neighborhood.Nd)
        {
            var c = CellAt(a.X + dx, a.Y + dy);
            if (c is not null) c.IsNd = true;
        }
    }

    private CellViewModel? CellAt(int x, int y)
    {
        if (x < 0 || y < 0 || x >= GridSize || y >= GridSize) return null;
        return Cells[y * GridSize + x];
    }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}
