using NeoEyesMqttSubscriber;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureServices(services => services.AddHostedService<MqttSubscriberService>())
    .Build();

host.Run();
