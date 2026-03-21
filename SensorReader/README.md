# SensorReader

Read **Sense HAT** sensor values, display on console, and publish to MQTT broker.

**Target:** Raspberry Pi 5 + Sense HAT | **Dev:** Windows 11

[Sense HAT sensors](https://www.raspberrypi.com/documentation/accessories/sense-hat.html): Temperature (×2), Humidity, Pressure, Gyroscope, Accelerometer, Magnetometer

---

## Step 1: Develop on Windows (current)

### Run locally (mock mode – no Sense HAT)

```powershell
cd SensorReader
dotnet run
```

Output (every 2 seconds):
```
[2026-03-21 10:00:00]
  Temperature (HTS221): 24.3 °C
  Temperature (LPS25H): 25.1 °C
  Pressure:            1015.2 hPa
  Humidity:            62.1 %
  (mock data - run on Raspberry Pi for real Sense HAT)
```

Press `Ctrl+C` to stop. On Windows, mock data is shown; on Raspberry Pi, real Sense HAT sensors are used.

---

## Step 2: Build artefact for Raspberry Pi 5

From Windows, publish a **self-contained** build for `linux-arm64`:

```powershell
cd SensorReader
dotnet publish -c Release -r linux-arm64 --self-contained
```

Output goes to:

```
bin\Release\net9.0\linux-arm64\publish\
```

This folder contains the executable and .NET runtime (no need to install .NET on the Pi).

---

## Step 3: Deploy to Raspberry Pi via SSH

### A. Copy to Pi

From Windows PowerShell:

```powershell
scp -r bin\Release\net9.0\linux-arm64\publish\* admin@raspberrypi.local:~/sensorreader/
```

Use your Pi user and host (e.g. `admin@raspberrypi.local` or `admin@192.168.1.50`). The path `~/sensorreader/` resolves to `/home/admin/sensorreader/` when connected as `admin`. If your Pi uses the `pi` user, use `pi@<PI_IP>:/home/pi/sensorreader/` instead.

### B. Set executable permission

SSH into the Pi:

```bash
ssh admin@raspberrypi.local
chmod +x ~/sensorreader/SensorReader
```

### C. Enable I2C (required for Sense HAT)

```bash
sudo raspi-config
# Interface Options → I2C → Enable
sudo reboot
```

### D. Run on Pi

```bash
cd ~/sensorreader
./SensorReader
```

Or run in background:

```bash
nohup ./SensorReader > sensorreader.log 2>&1 &
```

---

## Sense HAT sensors read

| Sensor | Property |
|--------|----------|
| Temperature (HTS221) | From humidity/temp chip |
| Temperature (LPS25H) | From pressure chip |
| Pressure | Barometric |
| Humidity | Relative % |
| Acceleration | 3-axis g |
| Angular rate | Gyroscope |
| Magnetic induction | Magnetometer |

## MQTT publish

Publishes to `edge/sensehat/raspberrypi/telemetry` every 2 seconds.

### Architecture

- **Mosquitto**: Runs in Docker on your development machine (port 1883)
- **SensorReader**: Runs on Raspberry Pi on the same LAN
- **Pi must connect to the dev machine’s IP** to reach Mosquitto (not `localhost`)

### On Raspberry Pi

Set `MQTT_BROKER` to your **development machine’s LAN IP**:

```bash
# Replace with your dev machine's IP (e.g. from ipconfig on Windows)
export MQTT_BROKER=192.168.1.100
./SensorReader
```

### On Windows (local dev / mock)

`localhost` works when Mosquitto runs on the same machine:

```powershell
dotnet run   # uses MQTT_BROKER=localhost by default
```

### JSON payload

Includes `isMQTTX: false` plus sensor values (ts, temperature_hts221, temperature_lps25h, pressure, humidity, altitude, heat_index, dew_point, acceleration, angular_rate, magnetic).

## Next steps (planned)

- Run as a service on boot (systemd)
