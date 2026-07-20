using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Extensions.ManagedClient;
using MQTTnet.Packets;
using MQTTnet.Protocol;

namespace ImageLabApp.Mqtt;

/// <summary>
/// Cliente MQTT para recibir frames JPEG del ESP32-S3-CAM.
/// Usa el cliente administrado de MQTTnet, que reintenta la conexión
/// automáticamente (reconexión con espera configurada) si el broker se cae.
/// </summary>
public sealed class MqttImageClient : IAsyncDisposable
{
    private readonly IManagedMqttClient _client;
    private string _topic = string.Empty;

    /// <summary>Se dispara en un hilo de fondo con el JPEG binario completo recibido.</summary>
    public event Action<byte[]>? FrameReceived;

    /// <summary>(conectado, detalle) — para el indicador de estado de la UI.</summary>
    public event Action<bool, string>? ConnectionChanged;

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
}
