using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Extensions.ManagedClient;
using MQTTnet.Packets;
using MQTTnet.Protocol;

namespace ImageLabApp.Mqtt;

public sealed class MqttImageClient : IAsyncDisposable
{
    #region Atributos
    //******************************************************************
    //************************** begin region **************************
    //*************************** Atributos ****************************
    //******************************************************************

    private readonly IManagedMqttClient _client;

    private string _topic = string.Empty;

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion

    #region Eventos
    //******************************************************************
    //************************** begin region **************************
    //**************************** Eventos *****************************
    //******************************************************************

    public event Action<byte[]>? FrameReceived;

    public event Action<bool, string>? ConnectionChanged;

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion

    #region Constructores
    //******************************************************************
    //************************** begin region **************************
    //************************* Constructores **************************
    //******************************************************************

    public MqttImageClient()
    {
        _client = new MqttFactory().CreateManagedMqttClient();

        _client.ApplicationMessageReceivedAsync += e =>
        {
            var payload = e.ApplicationMessage.PayloadSegment;
            if (payload.Array is not null && payload.Count > 0)
                FrameReceived?.Invoke(payload.ToArray());
            return Task.CompletedTask;
        };

        _client.ConnectedAsync += _ =>
        {
            ConnectionChanged?.Invoke(true, $"Conectado (topic: {_topic})");
            return Task.CompletedTask;
        };

        _client.DisconnectedAsync += e =>
        {
            ConnectionChanged?.Invoke(false, $"Desconectado: {e.Reason}. Reintentando…");
            return Task.CompletedTask;
        };

        _client.ConnectingFailedAsync += e =>
        {
            ConnectionChanged?.Invoke(false, $"Fallo de conexión: {e.Exception?.Message ?? "desconocido"}. Reintentando…");
            return Task.CompletedTask;
        };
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

    public async Task StartAsync(string brokerIp, int port, string topic)
    {
        _topic = topic;

        var options = new ManagedMqttClientOptionsBuilder()
            .WithAutoReconnectDelay(TimeSpan.FromSeconds(3))
            .WithClientOptions(new MqttClientOptionsBuilder()
                .WithTcpServer(brokerIp, port)
                .WithClientId("ImageLabApp-" + Guid.NewGuid().ToString("N")[..8])
                .WithCleanSession()
                .Build())
            .Build();

        await _client.SubscribeAsync(new List<MqttTopicFilter>
        {
            new MqttTopicFilterBuilder()
                .WithTopic(topic)
                .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
                .Build()
        });

        await _client.StartAsync(options);
    }

    public async ValueTask DisposeAsync()
    {
        await _client.StopAsync();
        _client.Dispose();
    }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}
