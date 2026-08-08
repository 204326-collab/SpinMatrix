using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ImageLabApp.Capture;
using ImageLabApp.Core;
using ImageLabApp.Mqtt;
using ImageLabApp.UI.Helpers;
using ImageLabApp.UI.Services;
using Microsoft.Win32;

namespace ImageLabApp.UI.ViewModels;

public sealed class VideoSourceOption
{
    #region Propiedades
    //******************************************************************
    //************************** begin region **************************
    //************************** Propiedades ***************************
    //******************************************************************

    public string Display { get; }

    public bool IsMqtt { get; }

    public CameraDevice? Camera { get; }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion

    #region Constructores
    //******************************************************************
    //************************** begin region **************************
    //************************* Constructores **************************
    //******************************************************************

    private VideoSourceOption(string display, bool isMqtt, CameraDevice? camera)
    {
        Display = display;
        IsMqtt = isMqtt;
        Camera = camera;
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

    public static VideoSourceOption Mqtt() => new("ESP32-S3-CAM  ·  MQTT", true, null);

    public static VideoSourceOption FromCamera(CameraDevice d) => new(d.Display, false, d);

    public override string ToString() => Display;

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}

public partial class MainViewModel : ObservableObject
{
    #region Atributos
    //******************************************************************
    //************************** begin region **************************
    //*************************** Atributos ****************************
    //******************************************************************

    private readonly MqttImageClient _mqtt;

    private readonly AppSettings _settings;

    private readonly CaptureService _capture;

    private readonly CameraFrameSource _camera = new();

    [ObservableProperty] private BitmapSource? _liveImage;
    [ObservableProperty] private string _connectionStatus = "Sin conectar";
    [ObservableProperty] private string _statusMessage = "";

    [ObservableProperty] private bool _isMqttConnected;

    [ObservableProperty] private bool _isSourceLive;

    [ObservableProperty] private string _sourceStatusLabel = "Sin fuente";

    private ColorImage? _lastFrame;

    public ObservableCollection<VideoSourceOption> Sources { get; } = new();

    [ObservableProperty] private VideoSourceOption? _selectedSource;

    public IReadOnlyList<CaptureResolution> Resolutions => CaptureResolution.Common;

    [ObservableProperty] private CaptureResolution _selectedResolution = CaptureResolution.Common[0];
    [ObservableProperty] private int _targetFps = 15;
    [ObservableProperty] private bool _isCameraSource;

    public string BrokerInfo => $"{_settings.BrokerIp}:{_settings.BrokerPort} — topic: {_settings.Topic}";

    public Unit1ViewModel Unit1 { get; }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion

    #region Propiedades
    //******************************************************************
    //************************** begin region **************************
    //************************** Propiedades ***************************
    //******************************************************************

    public Unit2ViewModel Unit2 { get; }

    public Unit3ViewModel Unit3 { get; }

    public Unit4ViewModel Unit4 { get; }

    public InferenceViewModel Inference { get; }

    public ResultsViewModel Results { get; }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion

    #region Constructores
    //******************************************************************
    //************************** begin region **************************
    //************************* Constructores **************************
    //******************************************************************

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

        _mqtt.FrameReceived += OnMqttFrame;
        _mqtt.ConnectionChanged += (ok, detail) =>
            Application.Current?.Dispatcher.BeginInvoke(() =>
            {
                IsMqttConnected = ok;

                if (SelectedSource?.IsMqtt != false)
                {
                    ConnectionStatus = detail;
                    UpdateSourceIndicator();
                }
            });

        _camera.FrameReceived += OnCameraFrame;
        _camera.Failed += msg => Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            ConnectionStatus = msg;
            IsSourceLive = false;
            SourceStatusLabel = "Cámara no disponible";
        });

        RefreshCameras();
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

    public async Task StartMqttAsync()
    {
        try
        {
            ConnectionStatus = $"Conectando a {_settings.BrokerIp}:{_settings.BrokerPort}…";
            await _mqtt.StartAsync(_settings.BrokerIp, _settings.BrokerPort, _settings.Topic);
        }
        catch (Exception ex)
        {
            IsMqttConnected = false;
            ConnectionStatus = "Error MQTT: " + ex.Message;
            UpdateSourceIndicator();
        }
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

    [RelayCommand]
    private void RefreshCameras()
    {
        var previous = SelectedSource;
        Sources.Clear();
        Sources.Add(VideoSourceOption.Mqtt());
        foreach (var cam in CameraEnumerator.List())
            Sources.Add(VideoSourceOption.FromCamera(cam));

        SelectedSource = Sources.FirstOrDefault(s => s.Display == previous?.Display) ?? Sources[0];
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

    partial void OnSelectedSourceChanged(VideoSourceOption? value)
    {
        _camera.Stop();
        IsCameraSource = value is { IsMqtt: false };

        if (value is null) return;

        if (value.IsMqtt)
        {
            ConnectionStatus = IsMqttConnected ? "Conectado al broker" : "Esperando al broker MQTT…";
            UpdateSourceIndicator();
            return;
        }

        StartCamera(value);
    }

    private void UpdateSourceIndicator()
    {
        if (SelectedSource is null)
        {
            IsSourceLive = false;
            SourceStatusLabel = "Sin fuente";
            return;
        }

        if (SelectedSource.IsMqtt)
        {
            IsSourceLive = IsMqttConnected;
            SourceStatusLabel = IsMqttConnected ? "MQTT conectado" : "MQTT desconectado";
        }
        else
        {

            SourceStatusLabel = IsSourceLive
                ? $"Cámara activa · {SelectedSource.Camera!.Name}"
                : $"Abriendo {SelectedSource.Camera!.Name}…";
        }
    }

    partial void OnSelectedResolutionChanged(CaptureResolution value) => RestartCameraIfActive();

    partial void OnTargetFpsChanged(int value) => RestartCameraIfActive();

    private void RestartCameraIfActive()
    {
        if (SelectedSource is { IsMqtt: false } src)
            StartCamera(src);
    }

    private void StartCamera(VideoSourceOption source)
    {
        var cam = source.Camera!;
        ConnectionStatus = $"Abriendo «{cam.Name}» a {SelectedResolution} / {TargetFps} fps…";
        IsSourceLive = false;
        UpdateSourceIndicator();
        _camera.Start(cam.Index, SelectedResolution, TargetFps);
    }

    private void OnMqttFrame(byte[] jpeg)
    {

        if (SelectedSource?.IsMqtt == false) return;

        try
        {
            var bmp = BitmapConvert.FromJpeg(jpeg);
            var color = BitmapConvert.ToColorImage(bmp);
            Application.Current?.Dispatcher.BeginInvoke(() =>
            {
                _lastFrame = color;
                LiveImage = bmp;
            });
        }
        catch (Exception ex)
        {
            Application.Current?.Dispatcher.BeginInvoke(() =>
                StatusMessage = "Error al decodificar JPEG recibido: " + ex.Message);
        }
    }

    private void OnCameraFrame(ColorImage frame)
    {
        var bmp = BitmapConvert.FromColor(frame);
        Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            if (SelectedSource?.IsMqtt != false) return;
            _lastFrame = frame;
            LiveImage = bmp;
            IsSourceLive = true;
            ConnectionStatus = $"Capturando de «{SelectedSource!.Camera!.Name}» · {frame.Width}×{frame.Height}";
            UpdateSourceIndicator();
        });
    }

    [RelayCommand]
    private void Capture()
    {
        if (_lastFrame is null)
        {
            StatusMessage = "Aún no hay ningún frame. Elige una fuente de video o carga una imagen de archivo.";
            return;
        }
        _capture.SetCapture(_lastFrame);
        StatusMessage = $"Frame capturado ({_lastFrame.Width}×{_lastFrame.Height}). Trabaja en las pestañas.";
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
            var bmp = BitmapConvert.FromJpeg(bytes);
            var color = BitmapConvert.ToColorImage(bmp);
            LiveImage = bmp;
            _lastFrame = color;
            _capture.SetCapture(color);
            StatusMessage = $"Imagen cargada de archivo ({bmp.PixelWidth}×{bmp.PixelHeight}).";
        }
        catch (Exception ex)
        {
            StatusMessage = "Error al cargar imagen: " + ex.Message;
        }
    }

    public void Shutdown() => _camera.Dispose();

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}
