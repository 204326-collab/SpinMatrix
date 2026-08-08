using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ImageLabApp.Core;
using ImageLabApp.CvOps;
using ImageLabApp.UI.Helpers;
using ImageLabApp.UI.Services;
using Microsoft.Win32;

namespace ImageLabApp.UI.ViewModels;

public partial class Unit3ViewModel : ObservableObject
{
    #region Atributos
    //******************************************************************
    //************************** begin region **************************
    //*************************** Atributos ****************************
    //******************************************************************

    private readonly CaptureService _capture;

    private readonly BackgroundProcessor _proc = new();

    private GrayImage? _gray;

    public IReadOnlyList<FreqFilterFamily> Families { get; } =
        (FreqFilterFamily[])Enum.GetValues(typeof(FreqFilterFamily));

    [ObservableProperty] private BitmapSource? _original;
    [ObservableProperty] private BitmapSource? _spectrumImage;
    [ObservableProperty] private BitmapSource? _maskImage;
    [ObservableProperty] private BitmapSource? _filteredImage;
    [ObservableProperty] private string _errorText = "";

    [ObservableProperty] private FreqFilterFamily _selectedFamily = FreqFilterFamily.Gaussiano;
    [ObservableProperty] private bool _isHighPass;
    [ObservableProperty] private double _d0 = 40;
    [ObservableProperty] private int _order = 2;

    public bool IsButterworth => SelectedFamily == FreqFilterFamily.Butterworth;

    public Unit3ViewModel(CaptureService capture)
    {
        _capture = capture;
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
        Recompute();
    }

    partial void OnSelectedFamilyChanged(FreqFilterFamily value)
    {
        OnPropertyChanged(nameof(IsButterworth));
        Recompute();
    }

    partial void OnIsHighPassChanged(bool value) => Recompute();

    partial void OnD0Changed(double value) => Recompute();

    partial void OnOrderChanged(int value) => Recompute();

    private void Recompute()
    {
        if (_gray is null) return;
        var src = _gray;
        var family = SelectedFamily;
        bool hp = IsHighPass;
        double d0 = D0;
        int order = Order;
        _proc.Run(
            () =>
            {
                var r = Fourier.Apply(src, family, hp, d0, order);
                return (Spec: BitmapConvert.FromGray(r.Spectrum),
                        Mask: BitmapConvert.FromGray(r.Mask),
                        Filt: BitmapConvert.FromGray(r.Filtered));
            },
            r =>
            {
                SpectrumImage = r.Spec;
                MaskImage = r.Mask;
                FilteredImage = r.Filt;
                ErrorText = "";
            },
            ex => ErrorText = "Error en DFT: " + ex.Message);
    }

    [RelayCommand]
    private void SaveImage(BitmapSource? image)
    {
        if (image is null) return;
        var dlg = new SaveFileDialog { Filter = "PNG|*.png|JPEG|*.jpg", FileName = "fourier.png" };
        if (dlg.ShowDialog() != true) return;
        try { BitmapConvert.Save(image, dlg.FileName); }
        catch (Exception ex) { ErrorText = "Error al guardar: " + ex.Message; }
    }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}
