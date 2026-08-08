using Microsoft.Extensions.Configuration;

namespace ImageLabApp.UI.Services;

public sealed class AppSettings
{
    #region Propiedades
    //******************************************************************
    //************************** begin region **************************
    //************************** Propiedades ***************************
    //******************************************************************

    public string BrokerIp { get; }

    public int BrokerPort { get; }

    public string Topic { get; }

    public string InferenceBaseUrl { get; }

    public int InferenceTimeoutSeconds { get; }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion

    #region Constructores
    //******************************************************************
    //************************** begin region **************************
    //************************* Constructores **************************
    //******************************************************************

    public AppSettings(IConfiguration config)
    {
        BrokerIp = config["Mqtt:BrokerIp"] ?? "127.0.0.1";
        BrokerPort = int.TryParse(config["Mqtt:Port"], out int p) ? p : 1883;
        Topic = config["Mqtt:Topic"] ?? "escuela/esp32cam/img";
        InferenceBaseUrl = config["Inference:BaseUrl"] ?? "http://localhost:8000";
        InferenceTimeoutSeconds = int.TryParse(config["Inference:TimeoutSeconds"], out int t) ? t : 30;
    }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}
