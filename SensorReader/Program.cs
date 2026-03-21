// Sense HAT sensor reader - Raspberry Pi 5
// On Windows: mock mode (no hardware). On Linux (RPi): real Sense HAT via I2C.
// Publishes telemetry to edge/sensehat/raspberrypi/telemetry

using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using Iot.Device.Common;
using Iot.Device.SenseHat;
using MQTTnet;
using MQTTnet.Client;
using UnitsNet;

const string Topic = "edge/sensehat/raspberrypi/telemetry";
var broker = Environment.GetEnvironmentVariable("MQTT_BROKER") ?? "localhost";

bool isLinux = RuntimeInformation.IsOSPlatform(OSPlatform.Linux);

if (isLinux)
{
    Console.WriteLine("Sense HAT mode (Raspberry Pi)");
    await RunSenseHatAsync(broker);
}
else
{
    Console.WriteLine("Mock mode (Windows - no Sense HAT hardware)");
    await RunMockAsync(broker);
}

static async Task RunSenseHatAsync(string broker)
{
    using var sh = new SenseHat();
    using var mqtt = await CreateAndConnectMqttAsync(broker);

    Console.WriteLine("Reading sensors every 2 seconds. Press Ctrl+C to stop.\n");

    while (true)
    {
        var temp = sh.Temperature;
        var temp2 = sh.Temperature2;
        var pressure = sh.Pressure;
        var humidity = sh.Humidity;
        var acc = sh.Acceleration;
        var angular = sh.AngularRate;
        var mag = sh.MagneticInduction;
        var altitude = WeatherHelper.CalculateAltitude(pressure, WeatherHelper.MeanSeaLevel, temp);
        var heatIndex = WeatherHelper.CalculateHeatIndex(temp, humidity);
        var dewPoint = WeatherHelper.CalculateDewPoint(temp, humidity);

        var ts = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
        Console.WriteLine($"[{ts}]");
        Console.WriteLine($"  Temperature (HTS221): {temp.DegreesCelsius:F1} °C");
        Console.WriteLine($"  Temperature (LPS25H): {temp2.DegreesCelsius:F1} °C");
        Console.WriteLine($"  Pressure:            {pressure.Hectopascals:F1} hPa");
        Console.WriteLine($"  Humidity:            {humidity.Percent:F1} %");
        Console.WriteLine($"  Altitude:            {altitude.Meters:F0} m");
        Console.WriteLine($"  Heat index:          {heatIndex.DegreesCelsius:F1} °C");
        Console.WriteLine($"  Dew point:           {dewPoint.DegreesCelsius:F1} °C");
        Console.WriteLine($"  Acceleration:        {acc}");
        Console.WriteLine($"  Angular rate:        {angular}");
        Console.WriteLine($"  Magnetic induction:  {mag}");
        Console.WriteLine();

        var payload = BuildTelemetry(
            ts,
            temp.DegreesCelsius, temp2.DegreesCelsius,
            pressure.Hectopascals, humidity.Percent, altitude.Meters,
            heatIndex.DegreesCelsius, dewPoint.DegreesCelsius,
            acc.X, acc.Y, acc.Z,
            angular.X, angular.Y, angular.Z,
            mag.X, mag.Y, mag.Z);
        await PublishAsync(mqtt, payload);

        await Task.Delay(2000);
    }
}

static async Task RunMockAsync(string broker)
{
    var random = new Random();
    using var mqtt = await CreateAndConnectMqttAsync(broker);

    Console.WriteLine("Simulating Sense HAT sensors. Press Ctrl+C to stop.\n");

    while (true)
    {
        var temp = 20 + random.NextDouble() * 10;
        var temp2 = temp + random.NextDouble() * 2;
        var pressure = 1010 + random.NextDouble() * 20;
        var humidity = 40 + random.NextDouble() * 40;
        var pressureUnit = Pressure.FromHectopascals(pressure);
        var tempUnit = Temperature.FromDegreesCelsius(temp);
        var humidityUnit = RelativeHumidity.FromPercent(humidity);
        var altitude = WeatherHelper.CalculateAltitude(pressureUnit, WeatherHelper.MeanSeaLevel, tempUnit);
        var heatIndex = WeatherHelper.CalculateHeatIndex(tempUnit, humidityUnit);
        var dewPoint = WeatherHelper.CalculateDewPoint(tempUnit, humidityUnit);

        var ts = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
        Console.WriteLine($"[{ts}]");
        Console.WriteLine($"  Temperature (HTS221): {temp:F1} °C");
        Console.WriteLine($"  Temperature (LPS25H): {temp2:F1} °C");
        Console.WriteLine($"  Pressure:            {pressure:F1} hPa");
        Console.WriteLine($"  Humidity:            {humidity:F1} %");
        Console.WriteLine($"  Altitude:            {altitude.Meters:F0} m");
        Console.WriteLine($"  Heat index:          {heatIndex.DegreesCelsius:F1} °C");
        Console.WriteLine($"  Dew point:           {dewPoint.DegreesCelsius:F1} °C");
        Console.WriteLine($"  (mock data - run on Raspberry Pi for real Sense HAT)");
        Console.WriteLine();

        var accX = (random.NextDouble() - 0.5) * 2;
        var accY = (random.NextDouble() - 0.5) * 2;
        var accZ = 0.8 + random.NextDouble() * 0.4;
        var angX = (random.NextDouble() - 0.5) * 8;
        var angY = (random.NextDouble() - 0.5) * 8;
        var angZ = (random.NextDouble() - 0.5) * 8;
        var magX = (random.NextDouble() - 0.5) * 2;
        var magY = (random.NextDouble() - 0.5) * 2;
        var magZ = (random.NextDouble() - 0.5) * 2;

        var payload = BuildTelemetry(
            ts, temp, temp2, pressure, humidity, altitude.Meters,
            heatIndex.DegreesCelsius, dewPoint.DegreesCelsius,
            accX, accY, accZ, angX, angY, angZ, magX, magY, magZ);
        await PublishAsync(mqtt, payload);

        await Task.Delay(2000);
    }
}

static object BuildTelemetry(
    string ts,
    double tempHts221, double tempLps25h, double pressure, double humidity, double altitude,
    double heatIndex, double dewPoint,
    double accX, double accY, double accZ,
    double angX, double angY, double angZ,
    double magX, double magY, double magZ) => new
{
    isMQTTX = false,
    ts,
    temperature_hts221 = Math.Round(tempHts221, 2),
    temperature_lps25h = Math.Round(tempLps25h, 2),
    pressure = Math.Round(pressure, 2),
    humidity = Math.Round(humidity, 2),
    altitude = (int)Math.Round(altitude),
    heat_index = Math.Round(heatIndex, 2),
    dew_point = Math.Round(dewPoint, 2),
    acceleration = new { x = Math.Round(accX, 2), y = Math.Round(accY, 2), z = Math.Round(accZ, 2) },
    angular_rate = new { x = Math.Round(angX, 2), y = Math.Round(angY, 2), z = Math.Round(angZ, 2) },
    magnetic = new { x = Math.Round(magX, 2), y = Math.Round(magY, 2), z = Math.Round(magZ, 2) }
};

static async Task<IMqttClient?> CreateAndConnectMqttAsync(string broker)
{
    var factory = new MqttFactory();
    var client = factory.CreateMqttClient();
    var options = new MqttClientOptionsBuilder()
        .WithTcpServer(broker, 1883)
        .WithClientId("sensehat-raspberrypi")
        .Build();
    try
    {
        var result = await client.ConnectAsync(options);
        if (result.ResultCode == MqttClientConnectResultCode.Success)
            Console.WriteLine($"MQTT connected to {broker}:1883");
        else
            Console.WriteLine($"MQTT connect failed: {result.ResultCode} (will retry on first publish)");
        return client;
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine();
        Console.Error.WriteLine("MQTT connection failed. If running on Raspberry Pi, set MQTT_BROKER to your dev machine's IP:");
        Console.Error.WriteLine("  export MQTT_BROKER=192.168.1.113   # replace IP with your Mosquitto host IP");
        Console.Error.WriteLine("  ./SensorReader");
        Console.Error.WriteLine();
        throw;
    }
}

static async Task PublishAsync(IMqttClient? client, object payload)
{
    if (client?.IsConnected != true) return;
    var json = JsonSerializer.Serialize(payload);
    var message = new MqttApplicationMessageBuilder()
        .WithTopic(Topic)
        .WithPayload(json)
        .WithRetainFlag(true)
        .Build();
    await client.PublishAsync(message);
}
