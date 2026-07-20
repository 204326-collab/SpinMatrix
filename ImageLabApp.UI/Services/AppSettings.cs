using Microsoft.Extensions.Configuration;

namespace ImageLabApp.UI.Services;

/// <summary>Configuración centralizada leída de appsettings.json.</summary>
public sealed class AppSettings
{
    public string BrokerIp { get; }
    public int BrokerPort { get; }
    public string Topic { get; }
    public string InferenceBaseUrl { get; }
    public int InferenceTimeoutSeconds { get; }

    public AppSettings(IConfiguration config)
    {
        BrokerIp = config["Mqtt:BrokerIp"] ?? "127.0.0.1";
        BrokerPort = int.TryParse(config["Mqtt:Port"], out int p) ? p : 1883;
        Topic = config["Mqtt:Topic"] ?? "escuela/esp32cam/img";
        InferenceBaseUrl = config["Inference:BaseUrl"] ?? "http://localhost:8000";
        InferenceTimeoutSeconds = int.TryParse(config["Inference:TimeoutSeconds"], out int t) ? t : 30;
    }
}
