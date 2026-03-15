using System.Text;
using MQTTnet;
using MQTTnet.Client;

namespace NeoEyesMqttSubscriber;

/// <summary>
/// Subscribes to Mosquitto broker and processes MQTT messages directly.
/// Pipeline: MQTTX -> Mosquitto -> NeoEyesMqttSubscriber (this service)
/// </summary>
public class MqttSubscriberService : BackgroundService
{
    private readonly ILogger<MqttSubscriberService> _logger;
    private readonly IConfiguration _configuration;
    private IMqttClient? _mqttClient;

    public MqttSubscriberService(ILogger<MqttSubscriberService> logger, IConfiguration configuration)
    {
        _logger = logger;
        _configuration = configuration;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var broker = _configuration["MQTT_BROKER"] ?? "localhost";
        var topic = _configuration["MQTT_TOPIC"] ?? "devices/#";

        var factory = new MqttFactory();
        _mqttClient = factory.CreateMqttClient();

        _mqttClient.ApplicationMessageReceivedAsync += OnMessageReceived;

        var clientId = _configuration["MQTT_CLIENT_ID"] ?? "neoeyes-mqtt-subscriber";
        var options = new MqttClientOptionsBuilder()
            .WithTcpServer(broker, 1883)
            .WithClientId(clientId)
            .WithCleanSession(false)  // Persistent session: broker queues QoS 1/2 messages while offline
            .Build();

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var result = await _mqttClient.ConnectAsync(options, stoppingToken);
                if (result.ResultCode == MqttClientConnectResultCode.Success)
                {
                    _logger.LogInformation("Connected to MQTT broker at {Broker}", broker);

                    // QoS 1 required for message queuing when subscriber is offline
                    var subscribeOptions = factory.CreateSubscribeOptionsBuilder()
                        .WithTopicFilter(f => f.WithTopic(topic).WithQualityOfServiceLevel(MQTTnet.Protocol.MqttQualityOfServiceLevel.AtLeastOnce))
                        .Build();
                    await _mqttClient.SubscribeAsync(subscribeOptions, stoppingToken);
                    _logger.LogInformation("Subscribed to {Topic}", topic);

                    // Keep running until disconnect or shutdown
                    while (_mqttClient.IsConnected && !stoppingToken.IsCancellationRequested)
                    {
                        await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                    }
                }
                else
                {
                    _logger.LogWarning("MQTT connect failed: {Reason}", result.ResultCode);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "MQTT connection error, retrying in 5s");
            }

            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }

    private Task OnMessageReceived(MqttApplicationMessageReceivedEventArgs e)
    {
        var topic = e.ApplicationMessage.Topic;
        var payload = e.ApplicationMessage.PayloadSegment.Count > 0
            ? Encoding.UTF8.GetString(e.ApplicationMessage.PayloadSegment)
            : string.Empty;

        _logger.LogInformation(
            "MQTT message received: Topic={Topic}, Payload={Payload}",
            topic, payload);

        // TODO: Add your processing logic (e.g. persist to Cosmos DB, call APIs, notify LLM)
        return Task.CompletedTask;
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_mqttClient?.IsConnected == true)
        {
            await _mqttClient.DisconnectAsync();
        }
        await base.StopAsync(cancellationToken);
    }
}
