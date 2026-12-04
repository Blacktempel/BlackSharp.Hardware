<h1 align="center">BlackSharp.Hardware.PowerMonitor</h1>

<p align="center">
    <img src="https://raw.githubusercontent.com/Blacktempel/BlackSharp.Hardware/HEAD/Assets/BlackSharpHardwareLogoFull.png" width="192" height="192" alt="BlackSharp.Hardware.PowerMonitor logo"/>
</p>

[![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware.PowerMonitor?label=NuGet)](https://www.nuget.org/packages/BlackSharp.Hardware.PowerMonitor/)
[![NuGet downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware.PowerMonitor?label=Downloads)](https://www.nuget.org/packages/BlackSharp.Hardware.PowerMonitor/)

`BlackSharp.Hardware.PowerMonitor` discovers supported external power-monitoring
devices. It exposes their electrical and thermal telemetry.

## Features

- USB HID and serial-device discovery
- Voltage readings
- Current readings
- Power readings
- Energy counters
- Temperature readings
- Device-specific sensor names
- Supported fan controls
- Refresh and hardware-change notifications

## Supported .NET versions

| .NET version | Support |
| --- | --- |
| .NET Framework 4.7.2 | ✅ |
| .NET Framework 4.8.1 | ✅ |
| .NET Standard 2.0 | ✅ |
| .NET 8 | ✅ |
| .NET 9 | ✅ |
| .NET 10 | ✅ |
| .NET 11 | ✅ |

## NuGet

```shell
dotnet add package BlackSharp.Hardware.PowerMonitor
```

## Supported platforms

| Operating system | Support | Implementation |
| --- | --- | --- |
| Windows | ✅ | USB HID and serial-device backends |
| Linux | ✅ | `hidraw` and serial-device backends |
| Other | ❌ | Discovery returns an empty collection |

Available measurements and controls depend on the connected power-monitor model.

## Usage

`PowerMonitorHardwareProvider` discovers all supported power-monitoring devices.

```csharp
using System;
using BlackSharp.Hardware.PowerMonitor.Provider;

using var provider = new PowerMonitorHardwareProvider();

foreach (var monitor in provider.DiscoverPowerMonitorHardware())
{
    monitor.Refresh();
    Console.WriteLine($"{monitor.Name}: {monitor.Sensors.Count} sensors");
}
```

Dispose the provider when monitoring stops so open device transports are released.
