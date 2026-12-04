<h1 align="center">BlackSharp.Hardware.PSU</h1>

<p align="center">
    <img src="https://raw.githubusercontent.com/Blacktempel/BlackSharp.Hardware/HEAD/Assets/BlackSharpHardwareLogoFull.png" width="192" height="192" alt="BlackSharp.Hardware.PSU logo"/>
</p>

[![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware.PSU?label=NuGet)](https://www.nuget.org/packages/BlackSharp.Hardware.PSU/)
[![NuGet downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware.PSU?label=Downloads)](https://www.nuget.org/packages/BlackSharp.Hardware.PSU/)

`BlackSharp.Hardware.PSU` discovers supported digital power supplies and exposes
their telemetry and controls.

## Features

- USB HID and USBXpress discovery
- Input and output power
- Rail voltage and current
- Efficiency and load estimates
- Temperature readings
- Fan-speed readings
- Supported fan controls
- Device-specific protocol decoding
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
dotnet add package BlackSharp.Hardware.PSU
```

## Supported platforms

| Operating system | Support | Implementation |
| --- | --- | --- |
| Windows | ✅ | USB HID and USBXpress device access |
| Linux | ✅ | `hidraw`, USB and USBXpress-compatible access |
| Other | ❌ | Discovery returns an empty collection |

The connected PSU and its firmware determine which rails, sensors and controls
are available.

## Usage

`PSUHardwareProvider` discovers all supported digital power supplies.

```csharp
using System;
using BlackSharp.Hardware.PSU.Provider;

using var provider = new PSUHardwareProvider();

foreach (var powerSupply in provider.DiscoverPSUHardware())
{
    powerSupply.Refresh();
    Console.WriteLine($"{powerSupply.Name}: {powerSupply.Sensors.Count} sensors");
}
```

Dispose the provider when monitoring stops so open device transports are released.
