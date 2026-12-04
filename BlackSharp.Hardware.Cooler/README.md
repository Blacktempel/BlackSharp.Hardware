<h1 align="center">BlackSharp.Hardware.Cooler</h1>

<p align="center">
    <img src="https://raw.githubusercontent.com/Blacktempel/BlackSharp.Hardware/HEAD/Assets/BlackSharpHardwareLogoFull.png" width="192" height="192" alt="BlackSharp.Hardware.Cooler logo"/>
</p>

[![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware.Cooler?label=NuGet)](https://www.nuget.org/packages/BlackSharp.Hardware.Cooler/)
[![NuGet downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware.Cooler?label=Downloads)](https://www.nuget.org/packages/BlackSharp.Hardware.Cooler/)

`BlackSharp.Hardware.Cooler` discovers supported liquid coolers and fan
controllers. Their telemetry and controls are exposed through an interface.

## Features

- USB HID and serial-device discovery
- Liquid-temperature readings
- Pump and fan-speed readings
- Fan and pump controls
- Device-specific protocol decoding
- Stable hardware and sensor identifiers
- Refresh and rediscovery
- Hardware-change notifications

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
dotnet add package BlackSharp.Hardware.Cooler
```

## Supported platforms

| Operating system | Support | Implementation |
| --- | --- | --- |
| Windows | ✅ | USB HID and serial-device backends |
| Linux | ✅ | `hidraw` and serial-device backends |
| Other | ❌ | Discovery returns an empty collection |

Supported values and controls depend on the connected cooler or controller.

## Usage

`CoolerHardwareProvider` discovers all supported cooler devices.

```csharp
using System;
using BlackSharp.Hardware.Cooler.Provider;

using var provider = new CoolerHardwareProvider();

foreach (var cooler in provider.DiscoverCoolerHardware())
{
    cooler.Refresh();
    Console.WriteLine($"{cooler.Name}: {cooler.Sensors.Count} sensors");
}
```

Dispose the provider when monitoring stops so open device transports are released.
