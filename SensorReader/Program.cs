// Sense HAT sensor reader - Raspberry Pi 5
// On Windows: mock mode (no hardware). On Linux (RPi): real Sense HAT via I2C.

using System.Runtime.InteropServices;
using Iot.Device.Common;
using Iot.Device.SenseHat;
using UnitsNet;

bool isLinux = RuntimeInformation.IsOSPlatform(OSPlatform.Linux);

if (isLinux)
{
    Console.WriteLine("Sense HAT mode (Raspberry Pi)");
    await RunSenseHatAsync();
}
else
{
    Console.WriteLine("Mock mode (Windows - no Sense HAT hardware)");
    await RunMockAsync();
}

static async Task RunSenseHatAsync()
{
    using var sh = new SenseHat();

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

        var ts = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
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

        await Task.Delay(2000);
    }
}

static async Task RunMockAsync()
{
    var random = new Random();
    Console.WriteLine("Simulating Sense HAT sensors. Press Ctrl+C to stop.\n");

    while (true)
    {
        var temp = 20 + random.NextDouble() * 10;
        var pressure = 1010 + random.NextDouble() * 20;
        var humidity = 40 + random.NextDouble() * 40;

        var ts = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        Console.WriteLine($"[{ts}]");
        Console.WriteLine($"  Temperature (HTS221): {temp:F1} °C");
        Console.WriteLine($"  Temperature (LPS25H): {temp + random.NextDouble() * 2:F1} °C");
        Console.WriteLine($"  Pressure:            {pressure:F1} hPa");
        Console.WriteLine($"  Humidity:            {humidity:F1} %");
        Console.WriteLine($"  (mock data - run on Raspberry Pi for real Sense HAT)");
        Console.WriteLine();

        await Task.Delay(2000);
    }
}
