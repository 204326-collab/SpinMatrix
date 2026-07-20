using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ImageLabApp.Mqtt;
using ImageLabApp.UI.Helpers;
using ImageLabApp.UI.Services;
using Microsoft.Win32;

namespace ImageLabApp.UI.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly MqttImageClient _mqtt;
    private readonly AppSettings _settings;
    private readonly CaptureService _capture;

    [ObservableProperty] private BitmapSource? _liveImage;
    [ObservableProperty] private bool _isConnected;
    [ObservableProperty] private string _connectionStatus = "Sin conectar";
    [ObservableProperty] private string _statusMessage = "";

    private byte[]? _lastJpeg;

    public string BrokerInfo => $"{_settings.BrokerIp}:{_settings.BrokerPort} — topic: {_settings.Topic}";

    public Unit1ViewModel Unit1 { get; }
    public Unit2ViewModel Unit2 { get; }
    public Unit3ViewModel Unit3 { get; }
    public Unit4ViewModel Unit4 { get; }
    public InferenceViewModel Inference { get; }
    public ResultsViewModel Results { get; }

    public MainViewModel(
        MqttImageClient mqtt, AppSettings settings, CaptureService capture,
        Unit1ViewModel unit1, Unit2ViewModel unit2, Unit3ViewModel unit3,
        Unit4ViewModel unit4, InferenceViewModel inference, ResultsViewModel results)
    {
        _mqtt = mqtt;
        _settings = settings;
        _capture = capture;
        Unit1 = unit1; Unit2 = unit2; Unit3 = unit3; Unit4 = unit4;
        Inference = inference; Results = results;

        _mqtt.FrameReceived += OnFrameReceived;
        _mqtt.ConnectionChanged += (ok, detail) =>
            Application.Current?.Dispatcher.BeginInvoke(() =>
            {
                IsConnected = ok;
                ConnectionStatus = detail;
            });
    }

    /// <summary>Se llama una vez al cargar la ventana principal.</summary>
    public async Task StartMqttAsync()
    {
        try
        {
            ConnectionStatus = $"Conectando a {_settings.BrokerIp}:{_settings.BrokerPort}…";
            await _mqtt.StartAsync(_settings.BrokerIp, _settings.BrokerPort, _settings.Topic);
        }
        catch (Exception ex)
        {
            IsConnected = false;
            ConnectionStatus = "Error MQTT: " + ex.Message;
        }
    }

    private void OnFrameReceived(byte[] jpeg)
    {
        // Llega en un hilo de fondo: decodificar aquí y pasar a la UI ya congelado.
        try
        {
            var bmp = BitmapConvert.FromJpeg(jpeg);
            _lastJpeg = jpeg;
            Application.Current?.Dispatcher.BeginInvoke(() => LiveImage = bmp);
        }
        catch (Exception ex)
        {
            Application.Current?.Dispatcher.BeginInvoke(() =>
                StatusMessage = "Error al decodificar JPEG recibido: " + ex.Message);
        }
    }

    [RelayCommand]
    private void Capture()
    {
        if (_lastJpeg is null)
        {
            StatusMessage = "Aún no llega ningún frame por MQTT. También puedes cargar una imagen de archivo.";
            return;
        }
        try
        {
            var bmp = BitmapConvert.FromJpeg(_lastJpeg);
            _capture.SetCapture(BitmapConvert.ToColorImage(bmp));
            StatusMessage = $"Frame capturado ({bmp.PixelWidth}×{bmp.PixelHeight}). Trabaja en las pestañas.";
        }
        catch (Exception ex)
        {
            StatusMessage = "Error al capturar: " + ex.Message;
        }
    }

    [RelayCommand]
    private void LoadFromFile()
    {
        var dlg = new OpenFileDialog
        {
            Filter = "Imágenes|*.png;*.jpg;*.jpeg;*.bmp",
            Title = "Cargar imagen de prueba"
        };
        if (dlg.ShowDialog() != true) return;
        try
        {
            var bytes = File.ReadAllBytes(dlg.FileName);
            var bmp = BitmapConvert.FromJpeg(bytes); // BitmapImage decodifica png/bmp también
            LiveImage = bmp;
            _lastJpeg = bytes;
            _capture.SetCapture(BitmapConvert.ToColorImage(bmp));
            StatusMessage = $"Imagen cargada de archivo ({bmp.PixelWidth}×{bmp.PixelHeight}).";
        }
        catch (Exception ex)
        {
            StatusMessage = "Error al cargar imagen: " + ex.Message;
        }
    }
}
